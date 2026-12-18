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
        public Dimm Module;
        public DateTime? Occurred;
        public bool IsWhea => Origin!=null && Origin.StartsWith("WHEA ",StringComparison.Ordinal);
        // Render descriptions on demand so changing languages never re-reads a report or event log.
        public string Origin, When, FileName;
        public int ErrorNumber;
        public bool ImportedList;
        public Func<string> Description;
        public string Source => Origin??T.Input;
        public string Stamp => (FileName==null?"":FileName+" • ")+
            (When??(ErrorNumber>0?T.ErrorNumber+ErrorNumber:ImportedList?T.List:T.Manual));
        public string Line {
            get { return string.Join("  |  ", new[]{Stamp, Source, Address.HasValue ? Num.Hex(Address.Value) : "—",
                Pfn.HasValue ? Num.Hex(Pfn.Value) : "—", (Fatal ? T.CriticalPrefix : "")+Description()+(Module==null?"":"  •  "+Module.Name)}); }
        }
    }
    sealed class Page {
        public ulong Id;
        public Finding[] Items;
        public bool InRam;
        public string Status {
            get {
                if(!InRam) return T.OutsideMap;
                if(Items.Any(x=>x.Fatal)) return T.Critical;
                if(Items.Any(x=>x.Imprecise)) return T.CheckRange;
                if(Items.All(x=>x.Listing)) return Items.Any(x=>x.Address.HasValue)?T.ManualEntry:T.PageList;
                return Items.Count(x=>!x.Listing)>1 ? T.Repeated : T.CheckAgain;
            }
        }
        public string Sources { get { return string.Join(", ",Items.Select(i=>i.Source).Distinct()); } }
        public string Sample { get {
            var first=Items.FirstOrDefault(x=>x.Address.HasValue);
            return first==null ? T.PfnOnly : Num.Hex(first.Address.Value);
        } }
        public int Count { get { return Items.Count(i=>!i.Listing); } }
    }
    sealed class Scan {
        public PhysicalMap Map;
        public List<Dimm> Modules=new List<Dimm>();
        public TimingSet Timings=new TimingSet();
        public Func<string> HardwareText=()=>"", PfaText=()=>"", DiagnosticText=()=>T.NoTest;
        public int Days;
        public bool Limited;
        public string LogError;
        public string Hardware => HardwareText();
        public string Error => Limited?T.LogLimit:LogError;
        public string Window => Days==0?T.FullLog:Days+T.DayUnit;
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
            if (Error!=null) return T.IncompleteLog+Error;
            if (fatal>0) return T.CriticalCount+fatal+T.ProtectFiles;
            if (Map.Fault!=null) return T.ExclusionUnavailable+Map.Fault;
            if (BadCount>0) return T.WindowsBad+BadCount+T.WindowsDetails;
            if (Skipped>0) return T.ParseCount+Skipped+T.Incomplete;
            if (Filtered>0 && Results.Count==0) return T.FilteredRecords;
            if (Results.Count==0) return T.NoErrors;
            if (uncertain>0) return T.NoPageCount+uncertain+T.DetailsHint;
            if (Group().Length>8) return T.ManyPages;
            return T.Retest;
        }
        public string Report() {
            var s=new StringBuilder();
            s.AppendLine(T.ReportHeading).AppendLine(At.ToString("dd.MM.yyyy HH:mm:ss")+"    "+Hardware);
            s.AppendLine(T.Period+Window).AppendLine(Summary()).AppendLine();
            s.AppendLine(T.Total+Events+T.Others+Other+T.NoSection+Unknown+T.ParsingErrors+Skipped);
            if(Filtered>0) s.AppendLine(T.ExcludedCount+Filtered);
            if(EventTypes.Count>0) s.AppendLine(T.EventIds+string.Join("    ",EventTypes.Select(t=>"№ "+t.Key+" × "+t.Value)));
            s.AppendLine(T.EventTypes);
            s.AppendLine(T.EvidenceHint);
            s.AppendLine().AppendLine(T.LastTest).AppendLine(DiagnosticText());
            s.AppendLine(T.CountHint).AppendLine();
            if (Map.Fault!=null) s.AppendLine(T.NoMap+Map.Fault);
            s.AppendLine(PfaText()).AppendLine(T.RamMap+Map.Runs.Count+T.MapRangeHint);
            if (Imported.Length>0) s.AppendLine(Imported);
            s.AppendLine().AppendLine(TimingSet.Inventory(this));
            s.AppendLine().AppendLine(T.PagesHeading);
            if(!Results.Any(x=>x.Pfn.HasValue)) s.AppendLine(T.NoPfns);
            else s.AppendLine(T.PageColumns);
            foreach(var p in Group()) s.AppendLine(Num.Hex(p.Id)+"  |  "+Num.Hex(p.Id<<12)+" – "+Num.Hex((p.Id<<12)+4095)+"  |  "+p.Count+"  |  "+p.Sources+"  |  "+p.Status);
            s.AppendLine().AppendLine(T.RecordColumns);
            if(Results.Count==0) s.AppendLine(T.NoRecords);
            foreach(var r in Results) s.AppendLine(r.Line);
            return s.AppendLine().AppendLine(T.MappingHint).ToString();
        }
    }
    static class Whea {
        const string Provider="Microsoft-Windows-WHEA-Logger";
        public static Scan Read(int days,bool firmware=true) {
            var s=new Scan{Map=PhysicalMap.Read(),PfaText=PhysicalMap.Pfa(),HardwareText=PhysicalMap.Hardware(),Days=days};
            s.Modules=Dimm.Read(s.Timings);
            if(firmware) s.Timings.ReadFirmware();
            string filter="*[System[Provider[@Name='"+Provider+"']"+
                (days==0?"":" and TimeCreated[timediff(@SystemTime) <= "+(days*86400000L).ToString(CultureInfo.InvariantCulture)+"]")+"]]";
            try {
                using (var reader=new EventLogReader(new EventLogQuery("System",PathType.LogName,filter){ReverseDirection=true})) {
                    for (;;) {
                        using (var ev=reader.ReadEvent()) {
                            if (ev==null) break;
                            if (s.Events>=50000) { s.Limited=true; break; }
                            s.Events++;
                            try {
                                if(ev.ProviderName!=Provider) { s.Other++; continue; }
                                int id=ev.Id;
                                if(!s.EventTypes.ContainsKey(id)) s.EventTypes[id]=0;
                                s.EventTypes[id]++;
                                if(id!=22 && id!=23 && (id<46 || id>49) && id!=1 && id!=2 && id!=3) { s.Other++; continue; }
                                var date=ev.TimeCreated;
                                var ts=(date?.ToString("dd.MM.yyyy HH:mm:ss")??"—")+"  #"+ev.RecordId;
                                int index=s.Results.Count;
                                Parse(s,id,ts,ev.ToXml());
                                for(;index<s.Results.Count;index++) s.Results[index].Occurred=date?.ToLocalTime();
                            } catch(Exception) { s.Skipped++; }
                        }
                    }
                }
            } catch(Exception ex) { s.LogError=ex.Message; }
            ReadDiagnostic(s);
            return s;
        }
        static void ReadDiagnostic(Scan s) {
            const string q="*[System[Provider[@Name='Microsoft-Windows-MemoryDiagnostics-Results'] and (EventID=1101 or EventID=1102 or EventID=1103 or EventID=1104)]]";
            try {
                using(var reader=new EventLogReader(new EventLogQuery("System",PathType.LogName,q){ReverseDirection=true}))
                using(var record=reader.ReadEvent()) {
                    if(record==null) return;
                    DiagnosticResult(s,record.ToXml(),record.TimeCreated.ToString());
                }
            } catch (Exception e) { string detail=e.Message; s.DiagnosticText=()=>T.TestUnavailable+detail; }
        }
        public static void DiagnosticResult(Scan s,string xml,string date) {
            var doc=XElement.Parse(xml);
            Func<string,string> field=name=>doc.Descendants()
                .Where(x=>x.Name.LocalName==name || (string)x.Attribute("Name")==name)
                .Select(x=>x.Value).FirstOrDefault()??"—";
            ulong total;
            string n=field("NumBadPages");
            if(Num.Try(n,out total)) s.BadCount=total;
            string completion=field("CompletionType"), tested=field("NumPagesTested");
            s.DiagnosticText=()=>date+T.Completion+completion+T.PagesTested+tested+T.BadPages+n;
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
                AddMemory(s,label,stamp,id==22 || id==46,bits,addr,mask,type,Number(fields,"ModuleHandle"));
                // Some event templates omit ModuleHandle while the original memory section carries it.
                var found=s.Results.Last();
                if(record!=null && !fields.ContainsKey("ModuleHandle") && found.Pfn.HasValue && s.Modules.Count>0) {
                    var detail=new Scan{Map=s.Map,Modules=s.Modules};
                    Decode(detail,label,stamp,record,found.Fatal);
                    var matches=detail.Results.Where(x=>x.Address==addr && x.Pfn==found.Pfn).ToArray();
                    if(matches.Length==1) found.Module=matches[0].Module;
                }
                return;
            }
            if (id!=1 && id!=2 && id!=3 && id!=48 && id!=49) { s.Other++; return; }
            if (record!=null && Decode(s,label,stamp,record,id==1 || id==48)) return;
            if (id==48 || id==49) {
                var mci=Number(fields,"MciAddr");
                s.Results.Add(new Finding{Origin=label,When=stamp,Fatal=id==48,
                    Description=()=>"MciAddr "+(mci.HasValue?Num.Hex(mci.Value):"—")+T.NoCper});
            } else s.Unknown++;
        }
        static ulong? Number(Dictionary<string,string> d,string name) {
            string t; ulong n;
            return d.TryGetValue(name,out t)&&Num.Try(t,out n)?(ulong?)n:null;
        }
        static void AddMemory(Scan s,string name,string stamp,bool fatal,ulong? flags,ulong? addr,ulong? mask,ulong? type,ulong? handle) {
            ulong f=flags??0;
            var r=new Finding{Origin=name,When=stamp,Fatal=fatal,Address=addr,Module=Dimm.Resolve(s.Modules,flags,handle)};
            Func<string> reason;
            if ((f&2)==0 || !addr.HasValue) reason=()=>T.InvalidBits;
            else if (addr.Value<0x100000 || (addr.Value>>12)>Num.MaxPfn) reason=()=>T.AddressBounds;
            else if ((f&4)!=0 && (!mask.HasValue || (mask.Value&s.Map.RequiredMask)!=s.Map.RequiredMask))
                reason=()=>T.UnclearMask;
            else if ((f&0x4000)!=0 && (!type.HasValue || type==1 || type>=7))
                reason=()=>T.UnknownErrorType;
            else {
                r.Pfn=addr.Value>>12;
                reason=()=>(fatal?T.FatalError:T.MemoryRecord)+" • "+((f&4)==0?T.NoMask:T.Mask+Num.Hex(mask.Value));
            }
            string suffix=" • ValidBits "+(flags.HasValue?Num.Hex(f):"—");
            if ((f&0x4000)!=0 && type.HasValue) suffix+=" • ErrorType "+type.Value;
            r.Description=()=>reason()+suffix;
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
                    BitConverter.ToUInt64(b,start+16),BitConverter.ToUInt64(b,start+24),b[start+72],
                    BitConverter.ToInt32(b,i+4)>=80?(ulong?)BitConverter.ToUInt16(b,start+78):null);
            }
            return sections.Count!=0;
        }
    }
}
