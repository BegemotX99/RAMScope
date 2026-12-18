using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace RamScope {
    sealed class Finding {
        public ulong? Address;
        public ulong? Pfn;
        public bool Fatal, Listing, Imprecise;
        public string Origin, Note, When;
        public string Line {
            get { return string.Join("  |  ", new[]{When, Origin, Address.HasValue ? Num.Hex(Address.Value) : "—",
                Pfn.HasValue ? Num.Hex(Pfn.Value) : "—", Fatal ? "КРИТИЧНО  "+Note : Note}); }
        }
    }
    sealed class Page {
        public ulong Id;
        public Finding[] Items;
        public bool InRam;
        public string Status {
            get {
                if(!InRam) return "Вне карты ОЗУ";
                if(Items.Any(x=>x.Fatal)) return "Критическая";
                if(Items.Any(x=>x.Imprecise)) return "Проверить диапазон";
                if(Items.All(x=>x.Listing)) return Items.Any(x=>x.Address.HasValue)?"Введено вручную":"Список PFN";
                return Items.Count(x=>!x.Listing)>1 ? "Есть повторы" : "Перепроверить";
            }
        }
        public string Sources { get { return string.Join(", ",Items.Select(i=>i.Origin).Distinct()); } }
        public string Sample { get {
            var first=Items.FirstOrDefault(x=>x.Address.HasValue);
            return first==null ? "только PFN" : Num.Hex(first.Address.Value);
        } }
        public int Count { get { return Items.Count(i=>!i.Listing); } }
    }
    sealed class Scan {
        public PhysicalMap Map;
        public string Hardware, Pfa, Window, Error, Diagnostic;
        public ulong BadCount;
        public int Events, Other, Unknown, Skipped, Filtered;
        public readonly SortedDictionary<int,int> EventTypes=new SortedDictionary<int,int>();
        public List<Finding> Results=new List<Finding>();
        public string Imported="";
        public DateTime At = DateTime.Now;
        public Page[] Group() {
            return Results.Where(x=>x.Pfn.HasValue).GroupBy(x=>x.Pfn.Value).Select(g=>
                new Page{Id=g.Key,Items=g.ToArray(),InRam=Map.Contains(g.Key)})
                .OrderByDescending(p=>p.Items.Any(i=>i.Fatal)).ThenByDescending(p=>p.Count).ThenBy(p=>p.Id).ToArray();
        }
        public string Summary() {
            int fatal=Results.Count(f=>f.Fatal);
            int uncertain=Results.Count(f=>!f.Pfn.HasValue);
            if (Error!=null) return "Журнал WHEA прочитан не полностью. "+Error;
            if (fatal>0) return "Критических записей памяти — "+fatal+". Сохраните данные и проверьте оборудование.";
            if (Map.Fault!=null) return "Блокировка недоступна. "+Map.Fault;
            if (BadCount>0) return "Последняя диагностика Windows обнаружила проблемные страницы ("+BadCount+"). Подробности есть в отчёте.";
            if (Skipped>0) return "Не удалось разобрать часть событий ("+Skipped+"). Результат неполный.";
            if (Filtered>0 && Results.Count==0) return "Записи WHEA с недостоверными или тестовыми данными исключены. Подробности в отчёте.";
            if (Results.Count==0) return "Адреса ошибок ОЗУ не найдены. Это не гарантирует исправность памяти.";
            if (uncertain>0) return "Записей без точной страницы — "+uncertain+". Подробности есть в отчёте.";
            if (Group().Length>8) return "Ошибки на многих страницах. Проверьте модули и настройки памяти до изменения BCD.";
            return "Сверьте адреса с повторным тестом. Блокировка страницы не устраняет неисправность.";
        }
        public string Report() {
            var s=new StringBuilder();
            s.AppendLine("RamScope    /    Диагностика оперативной памяти").AppendLine(At.ToString("dd.MM.yyyy HH:mm:ss")+"    "+Hardware);
            s.AppendLine("Период WHEA    "+Window).AppendLine(Summary()).AppendLine();
            s.AppendLine("Всего WHEA    "+Events+"    Прочие    "+Other+"    Без распознанной секции памяти    "+Unknown+"    Ошибки разбора    "+Skipped);
            if(Filtered>0) s.AppendLine("Тестовых, информационных или неполных записей CPER исключено    "+Filtered);
            if(EventTypes.Count>0) s.AppendLine("Коды WHEA    "+string.Join("    ",EventTypes.Select(t=>"№ "+t.Key+" × "+t.Value)));
            s.AppendLine("Типы 23 и 47 — исправленные ошибки памяти. 22 и 46 — фатальные. 48 и 49 проверяются по секции CPER.");
            s.AppendLine("Записи без подтверждённого физического адреса не участвуют в выборе. Повтор не доказывает дефект модуля.");
            s.AppendLine().AppendLine("Последний подробный тест Windows за всё время журнала").AppendLine(Diagnostic);
            s.AppendLine("Счётчик ошибок теста не содержит адресов. Используйте для уточнения загрузочный тест.").AppendLine();
            if (Map.Fault!=null) s.AppendLine("Карта ОЗУ недоступна. "+Map.Fault);
            s.AppendLine(Pfa).AppendLine("Текущая карта ОЗУ    "+Map.Runs.Count+" диапазонов. Первые 1 МиБ исключены из выбора.");
            if (Imported.Length>0) s.AppendLine(Imported);
            s.AppendLine().AppendLine("СТРАНИЦЫ    /    4096 байт");
            if(!Results.Any(x=>x.Pfn.HasValue)) s.AppendLine("Нет подтверждённых номеров страниц.");
            else s.AppendLine("PFN  |  Диапазон  |  Записи без строк списка PFN  |  Источники  |  Статус");
            foreach(var p in Group()) s.AppendLine(Num.Hex(p.Id)+"  |  "+Num.Hex(p.Id<<12)+" – "+Num.Hex((p.Id<<12)+4095)+"  |  "+p.Count+"  |  "+p.Sources+"  |  "+p.Status);
            s.AppendLine().AppendLine("ЗАПИСИ ПАМЯТИ    /    Время или номер строки  |  Источник  |  Адрес  |  PFN  |  Причина");
            if(Results.Count==0) s.AppendLine("Нет записей с результатами проверки памяти.");
            foreach(var r in Results) s.AppendLine(r.Line);
            return s.AppendLine().AppendLine("Адреса после замены или перестановки модулей могли измениться. Сопоставьте их с новым тестом до записи BCD.").ToString();
        }
    }
    static class Whea {
        const string Provider="Microsoft-Windows-WHEA-Logger";
        public static Scan Read(int days) {
            var s=new Scan{Map=PhysicalMap.Read(),Pfa=PhysicalMap.Pfa(),Hardware=PhysicalMap.Hardware(),
                Window=days==0?"Весь доступный журнал":days+" дн."};
            string filter="*[System[Provider[@Name='"+Provider+"']"+
                (days==0?"":" and TimeCreated[timediff(@SystemTime) <= "+(days*86400000L).ToString(CultureInfo.InvariantCulture)+"]")+"]]";
            try {
                using (var reader=new EventLogReader(new EventLogQuery("System",PathType.LogName,filter){ReverseDirection=true})) {
                    for (;;) {
                        using (var ev=reader.ReadEvent()) {
                            if (ev==null) break;
                            if (s.Events>=50000) { s.Error="Показаны только 50 000 последних событий."; break; }
                            s.Events++;
                            try {
                                if(ev.ProviderName!=Provider) { s.Other++; continue; }
                                int id=ev.Id;
                                if(!s.EventTypes.ContainsKey(id)) s.EventTypes[id]=0;
                                s.EventTypes[id]++;
                                if(id!=22 && id!=23 && (id<46 || id>49) && id!=1 && id!=2 && id!=3) { s.Other++; continue; }
                                var ts=(ev.TimeCreated??DateTime.MinValue).ToString("dd.MM.yyyy HH:mm:ss")+"  #"+ev.RecordId;
                                Parse(s,id,ts,ev.ToXml());
                            } catch(Exception) { s.Skipped++; }
                        }
                    }
                }
            } catch(Exception ex) { s.Error=ex.Message; }
            ReadDiagnostic(s);
            return s;
        }
        static void ReadDiagnostic(Scan s) {
            const string q="*[System[Provider[@Name='Microsoft-Windows-MemoryDiagnostics-Results'] and (EventID=1101 or EventID=1102 or EventID=1103 or EventID=1104)]]";
            try {
                using(var reader=new EventLogReader(new EventLogQuery("System",PathType.LogName,q){ReverseDirection=true}))
                using(var record=reader.ReadEvent()) {
                    if(record==null) { s.Diagnostic="Подробных записей нет.";return; }
                    DiagnosticResult(s,record.ToXml(),record.TimeCreated.ToString());
                }
            } catch (Exception e) { s.Diagnostic="Результаты недоступны. "+e.Message; }
        }
        public static void DiagnosticResult(Scan s,string xml,string date) {
            var doc=XElement.Parse(xml);
            Func<string,string> field=name=>doc.Descendants()
                .Where(x=>x.Name.LocalName==name || (string)x.Attribute("Name")==name)
                .Select(x=>x.Value).FirstOrDefault()??"—";
            ulong total;
            string n=field("NumBadPages");
            if(Num.Try(n,out total)) s.BadCount=total;
            s.Diagnostic=date+"    Завершение    "+field("CompletionType")+"    Проверено страниц    "+field("NumPagesTested")+"    Проблемных    "+n;
        }
        public static void Parse(Scan s,int id,string stamp,string xml) {
            var root=XElement.Parse(xml);
            XNamespace ns=root.Name.Namespace;
            var data=root.Element(ns+"EventData");
            if (data==null) { s.Skipped++; return; }
            var fields=data.Elements(ns+"Data").Where(x=>x.Attribute("Name")!=null)
                .ToDictionary(x=>(string)x.Attribute("Name"),x=>x.Value,StringComparer.Ordinal);
            string label="WHEA "+id;
            string raw;
            byte[] record=null;
            if(id==3) { s.Filtered++; return; }
            if(fields.TryGetValue("RawData",out raw) && !string.IsNullOrWhiteSpace(raw)) {
                record=ReadRecord(raw);
                if(record==null) { s.Skipped++; return; }
                // CPER flags mark simulated or truncated records. Never offer their page addresses.
                if((BitConverter.ToUInt32(record,104)&0x44)!=0 || BitConverter.ToUInt32(record,12)>2) {
                    s.Filtered++;
                    return;
                }
            }
            if (id==22 || id==23 || id==46 || id==47) {
                var bits=Number(fields,"ValidBits");
                var addr=Number(fields,"PhysicalAddress");
                var mask=Number(fields,"PhysicalAddressMask");
                var type=Number(fields,"ErrorType");
                AddMemory(s,label,stamp,id==22 || id==46,bits,addr,mask,type);
                return;
            }
            if (id!=1 && id!=2 && id!=3 && id!=48 && id!=49) { s.Other++; return; }
            if (record!=null && Decode(s,label,stamp,record,id==1 || id==48)) return;
            if (id==48 || id==49) {
                var mci=Number(fields,"MciAddr");
                s.Results.Add(new Finding{Origin=label,When=stamp,Fatal=id==48,
                    Note="MciAddr "+(mci.HasValue?Num.Hex(mci.Value):"—")+" без физического адреса CPER. Только для диагностики."});
            } else s.Unknown++;
        }
        static ulong? Number(Dictionary<string,string> d,string name) {
            string t; ulong n;
            return d.TryGetValue(name,out t)&&Num.Try(t,out n)?(ulong?)n:null;
        }
        static void AddMemory(Scan s,string name,string stamp,bool fatal,ulong? flags,ulong? addr,ulong? mask,ulong? type) {
            ulong f=flags??0;
            var r=new Finding{Origin=name,When=stamp,Fatal=fatal,Address=addr};
            if ((f&2)==0 || !addr.HasValue) r.Note="Адрес не подтверждён ValidBits.";
            else if (addr.Value<0x100000 || (addr.Value>>12)>Num.MaxPfn) r.Note="За пределами допустимых адресов.";
            else if ((f&4)!=0 && (!mask.HasValue || (mask.Value&s.Map.RequiredMask)!=s.Map.RequiredMask))
                r.Note="Маска не определяет одну страницу.";
            else if ((f&0x4000)!=0 && (!type.HasValue || type==1 || type>=7))
                r.Note="Тип ошибки не подтверждает дефект ячейки.";
            else {
                r.Pfn=addr.Value>>12;
                r.Note=(fatal?"Фатальная ошибка":"Запись памяти")+" • "+((f&4)==0?"маска не указана":"маска "+Num.Hex(mask.Value));
            }
            r.Note+=" • ValidBits "+(flags.HasValue?Num.Hex(f):"—");
            if ((f&0x4000)!=0 && type.HasValue) r.Note+=" • ErrorType "+type.Value;
            s.Results.Add(r);
        }
        // CPER v2, 128-byte header and 72-byte section descriptors. Only platform memory sections.
        static readonly byte[] MemoryId=new Guid("a5bc1114-6f64-4ede-b863-3e83ed7c83b1").ToByteArray();
        static byte[] ReadRecord(string hex) {
            if(hex.Length<400 || hex.Length>2097152 || (hex.Length&1)!=0) return null;
            var b=new byte[hex.Length/2];
            for(int i=0;i<b.Length;i++) if(!byte.TryParse(hex.Substring(2*i,2),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out b[i])) return null;
            int n=BitConverter.ToUInt16(b,10);
            if(BitConverter.ToUInt32(b,0)!=0x52455043 || b[5]!=2 || BitConverter.ToUInt32(b,6)!=uint.MaxValue ||
                n==0 || 128+72*n>b.Length || BitConverter.ToUInt32(b,20)!=b.Length) return null;
            int end=128+72*n;
            foreach(int i in Enumerable.Range(0,n).Select(k=>128+72*k).OrderBy(p=>BitConverter.ToInt32(b,p))) {
                int offset=BitConverter.ToInt32(b,i),len=BitConverter.ToInt32(b,i+4);
                if(offset<end || len<=0 || offset>b.Length-len) return null;
                end=offset+len;
            }
            return b;
        }
        static bool Decode(Scan s,string name,string stamp,byte[] b,bool fatal) {
            int n=BitConverter.ToUInt16(b,10);
            var sections=new List<int>();
            for(int i=128;i<128+72*n;i+=72) {
                if(!MemoryId.SequenceEqual(b.Skip(i+16).Take(16))) continue;
                if(BitConverter.ToInt32(b,i+4)<73) { s.Skipped++; return true; }
                sections.Add(i);
            }
            foreach(int i in sections) {
                int start=BitConverter.ToInt32(b,i);
                uint severity=BitConverter.ToUInt32(b,i+48);
                if (severity>2) { s.Unknown++; continue; }
                AddMemory(s,name+" CPER",stamp,fatal || severity==1 || BitConverter.ToUInt32(b,12)==1,BitConverter.ToUInt64(b,start),
                    BitConverter.ToUInt64(b,start+16),BitConverter.ToUInt64(b,start+24),b[start+72]);
            }
            return sections.Count!=0;
        }
    }
}
