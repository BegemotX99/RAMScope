using System;
using System.Management;
using System.Globalization;
using System.Security;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace RamScope {
    sealed class Dimm {
        public ushort Handle;
        public string Slot, Bank, Maker, Model, Type;
        public long MiB;
        public uint Speed, Configured;
        public string Profile;
        public string Clock => Configured==0 || !Type.Contains("DDR") ? "" : T.ClockLabel+"   "+(Configured/2.0).ToString("0.#")+" MHz";
        public string Location => string.Join(" / ",new[]{Slot,Bank}.Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct());
        public string Name => (Location.Length==0?"SMBIOS":Location)+"  ["+Num.Hex(Handle)+"]";
        public string Rate => (Configured==0?"—":Configured.ToString())+" / "+(Speed==0?"—":Speed.ToString())+" MT/s";

        [DllImport("kernel32.dll")]
        static extern uint GetSystemFirmwareTable(uint provider,uint id,[Out] byte[] data,uint size);
        public static List<Dimm> Read(TimingSet timings) {
            const uint id=0x52534D42;
            uint count=GetSystemFirmwareTable(id,0,null,0);
            if(count<8 || count>1048576) return new List<Dimm>();
            var table=new byte[count];
            return GetSystemFirmwareTable(id,0,table,count)==count ? Parse(table,timings) : new List<Dimm>();
        }
        // SMBIOS type 17. Offsets refer to each structure's formatted area, never its strings.
        public static List<Dimm> Parse(byte[] raw,TimingSet timings=null) {
            var result=new List<Dimm>();
            var spd=new Dictionary<ushort,SpdBase>();
            if(raw.Length<8 || BitConverter.ToUInt32(raw,4)!=raw.Length-8) return result;
            for(int pos=8;pos+4<=raw.Length && raw[pos]!=127;) {
                int length=raw[pos+1],end=pos+length;
                if(length<4 || end>raw.Length) break;
                while(end+1<raw.Length && (raw[end]!=0 || raw[end+1]!=0)) end++;
                if(end+1>=raw.Length) break;
                // Optional OEM type 130 layout: device handle, byte offset, size, data.
                if(raw[pos]==130 && length>10) {
                    ushort handle=BitConverter.ToUInt16(raw,pos+4);
                    int offset=BitConverter.ToUInt16(raw,pos+6),size=BitConverter.ToUInt16(raw,pos+8);
                    if(offset<128 && size==length-10) {
                        SpdBase block;
                        if(!spd.TryGetValue(handle,out block)) spd[handle]=block=new SpdBase();
                        block.Add(raw,pos+10,offset,size);
                    }
                }
                if(raw[pos]==11 && length>=5 && timings!=null) {
                    foreach(string field in Encoding.ASCII.GetString(raw,pos+length,end-pos-length).Split('\0').Take(raw[pos+4]))
                        timings.Field("SMBIOS",field);
                }
                if(raw[pos]==17 && length>=21) {
                    ushort size=BitConverter.ToUInt16(raw,pos+12);
                    if(size!=0) {
                        var strings=Encoding.ASCII.GetString(raw,pos+length,end-pos-length).Split('\0');
                        Func<int,string> read=offset=>{
                            int index=offset<length?raw[pos+offset]:0;
                            return index==0 || index>strings.Length?"":new string(strings[index-1].Where(c=>!char.IsControl(c)).ToArray()).Trim();
                        };
                        Func<int,int,uint> rate=(field,extended)=>{
                            uint v=field+2<=length?BitConverter.ToUInt16(raw,pos+field):0U;
                            if(v==65535) v=extended+4<=length?BitConverter.ToUInt32(raw,pos+extended)&0x7fffffffU:0;
                            return v;
                        };
                        int kind=raw[pos+18];
                        long mib=size==65535?0:size==0x7fff ? (length>=32?BitConverter.ToUInt32(raw,pos+28)&0x7fffffffL:0)
                            :(size&32768)!=0?(size&32767)/1024:size;
                        result.Add(new Dimm{Handle=BitConverter.ToUInt16(raw,pos+2),Slot=read(16),Bank=read(17),
                            Maker=read(23),Model=read(26),MiB=mib,Configured=rate(32,88),Speed=rate(21,84),
                            Type=kind==0x1a?"DDR4":kind==0x22?"DDR5":kind==0x18?"DDR3":kind==0x1e?"LPDDR4":kind==0x23?"LPDDR5":"—"});
                    }
                }
                pos=end+2;
            }
            foreach(var pair in spd) {
                var devices=result.Where(d=>d.Handle==pair.Key).ToArray();
                if(devices.Length==1 && devices[0].Type=="DDR4") devices[0].Profile=pair.Value.Describe();
            }
            return result;
        }
        public static Dimm Resolve(IEnumerable<Dimm> modules,ulong? bits,ulong? handle) {
            if(((bits??0)&0x20000)==0 || !handle.HasValue || handle.Value>=0xfffe) return null;
            var hits=modules.Where(d=>d.Handle==handle.Value).Take(2).ToArray();
            return hits.Length==1?hits[0]:null;
        }

    }

    sealed class SpdBase {
        readonly byte[] data=new byte[128];
        readonly bool[] seen=new bool[128];
        bool conflict;
        public void Add(byte[] bytes,int start,int offset,int count) {
            for(int i=0;i<count && offset+i<data.Length;i++) {
                int j=offset+i;
                if(seen[j] && data[j]!=bytes[start+i]) conflict=true;
                data[j]=bytes[start+i];seen[j]=true;
            }
        }
        // JEDEC DDR4 SPD base block. CRC-16 covers bytes 0..125, with initial value 0.
        public static ushort Crc(byte[] bytes,int count) {
            int value=0;
            for(int i=0;i<count;i++) {
                value^=bytes[i]<<8;
                for(int bit=0;bit<8;bit++) value=((value<<1)^((value&0x8000)==0?0:0x1021))&65535;
            }
            return (ushort)value;
        }
        public string Describe() {
            if(conflict||seen.Any(s=>!s)||data[2]!=12||(data[1]>>4)!=1||data[17]!=0||(data[23]&64)!=0||
                BitConverter.ToUInt16(data,126)!=Crc(data,126)) return null;
            int first=(data[23]&128)==0?7:23;
            var cl=Enumerable.Range(0,30).Where(i=>(data[20+i/8]&(1<<(i%8)))!=0).Select(i=>first+i).ToArray();
            int aa=data[24]*125+unchecked((sbyte)data[123]);
            int rcd=data[25]*125+unchecked((sbyte)data[122]);
            int rp=data[26]*125+unchecked((sbyte)data[121]);
            int ras=(((data[27]&15)<<8)+data[28])*125;
            if(cl.Length==0||aa<=0||rcd<=0||rp<=0||ras<=0) return null;
            Func<int,string> ns=ps=>(ps/1000.0).ToString("0.###",CultureInfo.InvariantCulture);
            return "CL  "+string.Join(", ",cl)+"    tAA  "+ns(aa)+"    tRCD  "+ns(rcd)+"    tRP  "+ns(rp)+"    tRAS  "+ns(ras);
        }
    }

    // Read only explicit numeric firmware values. Never derive timings from a part number or transfer rate.
    sealed class TimingSet {
        static readonly string[] Keys={"CL","tRCD","tRCDRD","tRCDWR","tRP","tRAS","tRC","tRFC","CR"};
        readonly SortedDictionary<string,Dictionary<string,int>> sources=new SortedDictionary<string,Dictionary<string,int>>();
        static readonly Regex entry=new Regex(@"^\s*(?:(?:DRAM|memory|DDR[345]?)\s+)?(t?CL|CAS(?:#)? latency|tRCD(?:RD|WR)?|RAS to CAS delay|tRP|RAS precharge|tRAS|RAS active time|tRC|tRFC|CR|Command rate)\s*(?:\([a-z]+\))?\s*[:,=]\s*(\d{1,4})(?:\s*(?:cycles|clocks|T|N))?\s*(?:;.*)?$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(80));
        public void Field(string source,string field) {
            if(string.IsNullOrWhiteSpace(field)||field.Length>256) return;
            var m=entry.Match(field.Trim());
            if(!m.Success) return;
            string key=m.Groups[1].Value.ToUpperInvariant();
            switch(key) {
                case "CAS LATENCY": case "CAS# LATENCY": case "TCL": key="CL"; break;
                case "RAS TO CAS DELAY": key="tRCD"; break;
                case "RAS PRECHARGE": key="tRP"; break;
                case "RAS ACTIVE TIME": key="tRAS"; break;
                case "COMMAND RATE": key="CR"; break;
            }
            int n;
            if(!int.TryParse(m.Groups[2].Value,NumberStyles.None,CultureInfo.InvariantCulture,out n) ||
                n<1 || (key=="CR"?n>4:key=="TRFC"?n>4095:n>512)) return;
            Dictionary<string,int> row;
            if(!sources.TryGetValue(source,out row))
                sources[source]=row=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
            int prior;
            row[key]=row.TryGetValue(key,out prior) && prior!=n ? 0:n;
        }
        public string Display() {
            var result=new List<string>();
            foreach(var source in sources) {
                var row=source.Value;
                if(!row.Any(p=>p.Key!="CR" && p.Value>0)) continue;
                result.Add(source.Key+"    "+string.Join("    ",Keys.Where(k=>row.ContainsKey(k)||k=="CL"||k=="tRCD"||k=="tRAS"||k=="tRP")
                    .Select(k=>k+" "+(row.ContainsKey(k)&&row[k]!=0?row[k].ToString():"—"))));
            }
            return result.Count==0?T.NoTiming:string.Join("\r\n",result);
        }
        public void ReadFirmware() {
            Query(@"root\wmi","Lenovo_BiosSetting",null,"CurrentSetting");
            Query(@"root\HP\InstrumentedBIOS","HP_BIOSSetting","Name","Value");
            Query(@"root\dcim\sysman\biosattributes","IntegerAttribute","AttributeName","CurrentValue");
            Query(@"root\dcim\sysman\biosattributes","EnumerationAttribute","AttributeName","CurrentValue");
        }
        void Query(string path,string type,string key,string value) {
            try {
                using(var search=new ManagementObjectSearcher(path,"SELECT "+(key==null?"":key+",")+value+" FROM "+type)) {
                    search.Options.Timeout=TimeSpan.FromSeconds(2);
                    search.Options.ReturnImmediately=true;
                    using(var items=search.Get()) foreach(ManagementObject item in items) using(item) {
                        Field(type,(key==null?"":item[key]+"=")+item[value]);
                    }
                }
            } catch(ManagementException) {} catch(UnauthorizedAccessException) {} catch(COMException) {} catch(System.IO.IOException) {} catch(SecurityException) {} catch(TimeoutException) {} catch(InvalidOperationException) {}
        }
        public static string Inventory(Scan scan) {
            var b=new StringBuilder();
            b.AppendLine(T.ModuleTitle);
            if(scan.Modules.Count==0) b.AppendLine(T.NoModules);
            foreach(var d in scan.Modules) {
                b.AppendLine().AppendLine(d.Name+"    "+d.Type+"    "+(d.MiB>0?d.MiB+" MiB":"—")+"    "+d.Rate);
                b.AppendLine("    "+d.Maker+"  "+d.Model);
                if(d.Clock.Length>0) b.AppendLine("    "+d.Clock);
                if(d.Profile!=null) b.AppendLine("    "+T.SpdTitle).AppendLine("    "+d.Profile);
                var hits=scan.Results.Where(x=>x.Module==d).ToArray();
                b.AppendLine("    WHEA × "+hits.Length+"     "+T.Critical+" × "+hits.Count(x=>x.Fatal));
            }
            b.AppendLine().AppendLine(T.Unmatched+scan.Results.Count(r=>r.IsWhea && r.Module==null));
            b.AppendLine(T.SlotNote);
            b.AppendLine().AppendLine(T.TimingLabel);
            return b.AppendLine(scan.Timings.Display()).ToString();
        }
    }
}
