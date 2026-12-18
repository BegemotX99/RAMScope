using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Principal;
using System.Security.AccessControl;

namespace RamScope {
    sealed class State {
        public readonly ulong[] Pages;
        public readonly bool? Allow;
        public State(IEnumerable<ulong> pages,bool? access) {
            Pages=pages.OrderBy(x=>x).ToArray();
            if(Pages.Length>1024 || Pages.Any(p=>p==0 || p>Num.MaxPfn) || Pages.Distinct().Count()!=Pages.Length)
                throw new InvalidOperationException("Нестандартный или слишком большой список BCD. Изменения запрещены.");
            Allow=access;
        }
        public string Code { get { return (Allow==null?"default":Allow.Value?"yes":"no")+"|"+Num.List(Pages); } }
        public bool Same(State other) { return Allow==other.Allow && Pages.SequenceEqual(other.Pages); }
        public static State Load(string line) {
            var a=line.Split('|');
            if(a.Length!=2 || (a[0]!="default" && a[0]!="no" && a[0]!="yes")) throw new FormatException("Неизвестная запись BCD.");
            return new State(a[1].Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Select(Num.Parse),a[0]=="default"?(bool?)null:a[0]=="yes");
        }
        public string Display { get { return "badmemoryaccess = "+(Allow==null?"по умолчанию":Allow.Value?"yes":"no")+
            "\r\nbadmemorylist = "+(Pages.Length==0?"нет записей":Num.List(Pages)); } }
        public State Merge(ulong[] chosen, PhysicalMap map) {
            if(chosen.Length==0 || chosen.Length>64 || chosen.Distinct().Count()!=chosen.Length || chosen.Any(x=>!map.Contains(x)))
                throw new InvalidOperationException("Выберите от 1 до 64 страниц из текущей карты ОЗУ.");
            var next=new State(Pages.Union(chosen),false);
            if(next.Pages.Length==Pages.Length) throw new InvalidOperationException("Все выбранные страницы уже перечислены в BCD.");
            return next;
        }
    }
    interface IStore {
        State Read();
        void SetPages(ulong[] pages);
        void SetAccess(bool? allow);
    }
    sealed class BootStore:IStore {
        const string BadId="{5189b25c-5558-4bf2-bca4-289b11bd29e2}";
        public static bool Admin {
            get { using(var user=WindowsIdentity.GetCurrent()) return new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator); }
        }
        static string Run(string args) {
            if(!Admin) throw new UnauthorizedAccessException("Нужны права администратора.");
            var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"bcdedit.exe"),args) {
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory,
                RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage),
                StandardErrorEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage)
            };
            using(var p=Process.Start(start)) {
                var stdout=p.StandardOutput.ReadToEndAsync();
                var stderr=p.StandardError.ReadToEndAsync();
                p.WaitForExit();
                string output=(stdout.Result+" "+stderr.Result).Trim();
                if(p.ExitCode!=0) throw new InvalidOperationException("BCDEdit ("+p.ExitCode+"). "+output);
                return output;
            }
        }
        public State Read() {
            if (!Admin) throw new UnauthorizedAccessException("Для чтения BCD нужны права администратора.");
            var scope=new ManagementScope(@"\\.\root\WMI",new ConnectionOptions{EnablePrivileges=true,Impersonation=ImpersonationLevel.Impersonate});
            var path=new ManagementPath("BcdObject.Id=\""+BadId+"\",StoreFilePath=\"\"");
            var pages=new List<ulong>();
            bool? access=null;
            using(var bad=new ManagementObject(scope,path,null))
            using(var res=bad.InvokeMethod("EnumerateElements",null,null)) {
                if(res==null || !(res["ReturnValue"] is bool) || !(bool)res["ReturnValue"])
                    throw new InvalidOperationException("Служба WMI не вернула параметры BCD.");
                var elements=(ManagementBaseObject[])res["Elements"];
                if(elements!=null) foreach(var e in elements) {
                    if((uint)e["Type"]==0x1700000a) {
                        Array values=(Array)e["Integers"];
                        if(values==null || values.Length==0) throw new FormatException("Пустой элемент BCD.");
                        foreach(object value in values) {
                            string number=value as string;
                            pages.Add(number==null ? Convert.ToUInt64(value) : Num.Parse(number));
                        }
                    }
                    if((uint)e["Type"]==0x1600000b) access=(bool)e["Boolean"];
                }
            }
            var saved=new State(pages,access);
            VerifyText(saved,Run("/enum {badmemory}"));
            return saved;
        }
        public static void VerifyText(State saved,string output) {
            const RegexOptions rx=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
            var mismatch=new InvalidOperationException("Показания BCDEdit и WMI не совпали. Запись запрещена.");
            if(output.IndexOf("{badmemory}",StringComparison.OrdinalIgnoreCase)<0) throw mismatch;
            var ids=new List<ulong>();
            bool list=false,inList=false,access=false;
            foreach(string raw in output.Split('\n')) {
                string line=raw.Trim();
                if(line.Length==0) continue;
                var pair=Regex.Split(line,@"\s+",rx);
                if(pair[0].Equals("badmemoryaccess",StringComparison.OrdinalIgnoreCase)) {
                    if(access || !saved.Allow.HasValue || pair.Length!=2) throw mismatch;
                    access=true;
                    inList=false;
                    string literal=pair[1].ToLowerInvariant();
                    // WMI is authoritative for other OS display languages.
                    if((literal=="yes" || literal=="да" || literal=="true") && !saved.Allow.Value) throw mismatch;
                    if((literal=="no" || literal=="нет" || literal=="false") && saved.Allow.Value) throw mismatch;
                    continue;
                }
                int first=0;
                if(pair[0].Equals("badmemorylist",StringComparison.OrdinalIgnoreCase)) {
                    if(list) throw mismatch;
                    inList=list=true;
                    first=1;
                } else if(!pair[0].StartsWith("0x",StringComparison.OrdinalIgnoreCase)) {
                    inList=false;
                    continue;
                }
                if(!inList) throw mismatch;
                foreach(var token in pair.Skip(first)) {
                    if(!Regex.IsMatch(token,@"^0x[0-9a-f]{1,16}$",rx)) throw mismatch;
                    ids.Add(Num.Parse(token));
                }
            }
            if(list!=(saved.Pages.Length>0) || access!=saved.Allow.HasValue || !ids.OrderBy(x=>x).SequenceEqual(saved.Pages)) throw mismatch;
        }
        public static void CheckOverrides() {
            if (Regex.IsMatch(Run("/enum {current}"),@"\bbadmemory(?:access|list)\b",RegexOptions.IgnoreCase))
                throw new InvalidOperationException("В {current} заданы отдельные настройки памяти. Сначала проверьте их вручную.");
        }
        public void SetPages(ulong[] pages) {
            Run(pages.Length==0 ? "/deletevalue {badmemory} badmemorylist" : "/set {badmemory} badmemorylist "+Num.List(pages));
        }
        public void SetAccess(bool? allow) {
            Run(!allow.HasValue ? "/deletevalue {badmemory} badmemoryaccess" : "/set {badmemory} badmemoryaccess "+(allow.Value?"yes":"no"));
        }
        public static void Export(string path) {
            Run("/export \""+path+"\"");
            if(!File.Exists(path) || new FileInfo(path).Length<4096) throw new IOException("Резервную копию BCD проверить не удалось.");
        }
    }
    static class Change {
        // For a failed write, roll back only a known intermediate state, never an unrelated edit.
        public static void Apply(IStore b, State old, State next,Action finishJournal=null) {
            if(!old.Same(b.Read())) throw new InvalidOperationException("BCD изменён после просмотра. Обновите данные.");
            var middle=new State(next.Pages,old.Allow);
            try {
                if(!old.Pages.SequenceEqual(next.Pages)) b.SetPages(next.Pages);
                if(!b.Read().Same(middle)) throw new InvalidOperationException("Список PFN не совпал с планом.");
                if(old.Allow!=next.Allow) b.SetAccess(next.Allow);
                if(!b.Read().Same(next)) throw new InvalidOperationException("Контрольное чтение BCD не совпало с планом.");
                // Publishing the undo marker is part of the change. Roll back if the atomic rename fails.
                if(finishJournal!=null) finishJournal();
            } catch(Exception ex) {
                try {
                    var cur=b.Read();
                    if(cur.Same(next) && old.Allow!=next.Allow) { b.SetAccess(old.Allow); cur=b.Read(); }
                    if(cur.Same(middle) && !cur.Same(old)) b.SetPages(old.Pages);
                    if(!b.Read().Same(old)) throw new InvalidOperationException("Обнаружено другое состояние BCD.");
                } catch(Exception rollback) {
                    throw new InvalidOperationException(ex.Message+"\r\nОткат не подтверждён. Проверьте BCD до перезагрузки. "+rollback.Message);
                }
                throw new InvalidOperationException(ex.Message+"\r\nПроверено, исходное состояние сохранено.");
            }
        }
    }
    sealed class Record {
        public State Before,After;
        public string Folder;
        public bool Prepared;
        public string FileName { get { return Path.Combine(Folder,Prepared?"pending-add.txt":"active.txt"); } }
        public static Record Parse(string folder,string[] lines) {
            if(lines.Length!=2) throw new FormatException("Журнал изменений повреждён.");
            var r=new Record{Before=State.Load(lines[0]),After=State.Load(lines[1]),Folder=folder};
            if(r.After.Allow!=false || r.Before.Pages.Except(r.After.Pages).Any() || r.After.Pages.Except(r.Before.Pages).Any(p=>p<0x100) ||
                r.After.Pages.Length<=r.Before.Pages.Length || r.After.Pages.Length-r.Before.Pages.Length>64)
                throw new FormatException("Журнал содержит неизвестное изменение.");
            return r;
        }
    }
    static class History {
        public static string Root { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"RamScope","Backups"); } }
        static void Check(string folder) {
            if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0) throw new IOException("Каталог-ссылка недопустим для резервных копий.");
        }
        public static Record Latest(State current) {
            if(!Directory.Exists(Root)) return null;
            Check(Path.GetDirectoryName(Root)); Check(Root);
            foreach(string folder in Directory.GetDirectories(Root).OrderByDescending(s=>s,StringComparer.Ordinal)) {
                Check(folder);
                bool prepared=File.Exists(Path.Combine(folder,"pending-add.txt"));
                string path=Path.Combine(folder,prepared?"pending-add.txt":"active.txt");
                if(!File.Exists(path)) continue;
                Check(path);
                if(new FileInfo(path).Length>65536) throw new FormatException("Журнал изменений слишком велик.");
                var entry=Record.Parse(folder,File.ReadAllLines(path));
                entry.Prepared=prepared;
                if(prepared && current.Same(entry.Before)) continue;
                return entry;
            }
            return null;
        }
        public static string Commit(State old,State next,Record undo) {
            if(!BootStore.Admin) throw new UnauthorizedAccessException();
            string parent=Path.GetDirectoryName(Root);
            Directory.CreateDirectory(parent); Check(parent);
            Directory.CreateDirectory(Root); Check(Root);
            using(var gate=new FileStream(Path.Combine(Root,"lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)) {
                var store=new BootStore();
                if (!store.Read().Same(old)) throw new InvalidOperationException("Настройки изменились. Повторите проверку.");
                BootStore.CheckOverrides();
                if(undo==null) {
                    if(!old.Merge(next.Pages.Except(old.Pages).ToArray(),PhysicalMap.Read()).Same(next)) throw new Exception("Недопустимый план.");
                } else {
                    Record latest=Latest(old);
                    if(latest==null || latest.Folder!=undo.Folder || !latest.Before.Same(next) || !latest.After.Same(old))
                        throw new Exception("BCD или журнал изменился. Отмена остановлена.");
                }
                string folder=Path.Combine(Root,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
                var acl=new DirectorySecurity();
                acl.SetAccessRuleProtection(true,false);
                foreach(var sid in new[]{WellKnownSidType.BuiltinAdministratorsSid,WellKnownSidType.LocalSystemSid})
                    acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid,null),FileSystemRights.FullControl,
                        InheritanceFlags.ObjectInherit|InheritanceFlags.ContainerInherit,PropagationFlags.None,AccessControlType.Allow));
                Directory.CreateDirectory(folder,acl); Check(folder);
                string pending=Path.Combine(folder,"before-and-after.txt");
                File.WriteAllLines(pending,new[]{old.Code,next.Code},Encoding.ASCII);
                BootStore.Export(Path.Combine(folder,"backup.bcd"));
                string staging=Path.Combine(folder,"pending-add.txt");
                if(undo==null) {
                    File.Copy(pending,staging);
                    var check=Record.Parse(folder,File.ReadAllLines(staging));
                    if(!check.Before.Same(old) || !check.After.Same(next)) throw new IOException("Не удалось проверить журнал отмены.");
                }
                try {
                    Change.Apply(store,old,next,()=>{
                        if(undo==null) File.Move(staging,Path.Combine(folder,"active.txt"));
                        else File.Move(undo.FileName,Path.Combine(undo.Folder,"restored.txt"));
                    });
                } catch(Exception e) {
                    throw new InvalidOperationException("Копия BCD и план сохранены в "+folder+"\r\n"+e.Message+"\r\nЕсли запись прервалась, сверьте оба параметра с первой строкой before-and-after.txt.");
                }
                return folder;
            }
        }
    }
}
