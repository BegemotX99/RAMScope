using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Drawing.Imaging;
using System.Reflection;

namespace RamScope {
    static class Tests {
        static int count;
        static void Check(bool ok,string name) {
            if(!ok) throw new Exception("FAIL "+name);
            count++; Console.WriteLine("OK "+name);
        }
        static void Throws(Action action,string name) {
            try{action();}catch(Exception){Check(true,name);return;}
            Check(false,name);
        }
        static PhysicalMap Map() {
            var map=new PhysicalMap();
            map.Runs.Add(Tuple.Create(0UL,0xC0000000UL));
            map.Runs.Add(Tuple.Create(0x100000000UL,0x2000000000UL));
            return map;
        }
        static Scan Example() {return new Scan{Map=Map(),Days=30,HardwareText=()=>"32"+T.GiB+"    /    2 DIMM    /    ECC"+T.Smbios,At=new DateTime(2026,10,10,14,30,00)};}
        static string Xml(string a,string bits="0x2",string m="0x0",string t="0") {
            return "<Event xmlns='http://schemas.microsoft.com/win/2004/08/events/event'><EventData><Data Name='PhysicalAddress'>"+a+
                "</Data><Data Name='ValidBits'>"+bits+"</Data><Data Name='PhysicalAddressMask'>"+m+"</Data><Data Name='ErrorType'>"+t+"</Data></EventData></Event>";
        }
        static void Log(Scan s,int id,string xml) {s.Events++; Whea.Parse(s,id,"test",xml);}
        static void Logs() {
            var scan=Example();
            Log(scan,17,Xml("0x1ACDEF000")); Log(scan,19,Xml("0x1ACDEF000"));
            Check(scan.Results.Count==0 && scan.Other==2,"PCIe and CPU ignored");
            Log(scan,47,Xml("0x1ACDEF000")); Log(scan,23,Xml("0x1ACDEF480","0x6","0xFFFFFFFFFFFFFFC0"));
            Check(scan.Group().Single().Id==0x1ACDEF && scan.Group().Single().Count==2,"two offsets on one page");
            Log(scan,47,Xml("0x1ACDEF400","0x0")); Log(scan,47,Xml("0x1ACDEF400","0x6","0xffffffffffffe000"));
            Log(scan,47,Xml("0x1ACDEF400","0x6","0")); Log(scan,47,Xml("0x1ACDEF400","0x4002","0","7"));
            Log(scan,47,Xml("0x0")); Log(scan,48,Xml("0x1ACDEF400"));
            Check(scan.Results.Count==8 && scan.Group().Single().Count==2,"flags, masks, low memory, invalid type, MCI");
            Log(scan,46,Xml("0x1ACDF0800","0x4002","0","2"));
            Check(scan.Group().First().Items[0].Fatal,"severity");
            Log(scan,1,"<Event><EventData><Data Name='RawData'>43504552</Data></EventData></Event>");
            Check(scan.Skipped==1,"truncated CPER");
            byte[] b=new byte[280];
            BitConverter.GetBytes(0x52455043).CopyTo(b,0);b[5]=2;
            BitConverter.GetBytes(uint.MaxValue).CopyTo(b,6);b[10]=1;b[12]=2;
            BitConverter.GetBytes(b.Length).CopyTo(b,20);b[128]=200;b[132]=80;
            new Guid("A5BC1114-6F64-4EDE-B863-3E83ED7C83B1").ToByteArray().CopyTo(b,144);
            b[176]=2;b[200]=2;
            BitConverter.GetBytes(0x123456789UL).CopyTo(b,216);
            Func<string> raw=()=>"<Event><EventData><Data Name='RawData'>"+BitConverter.ToString(b).Replace("-","")+"</Data></EventData></Event>";
            Log(scan,2,raw());Check(scan.Results.Last().Pfn==0x123456,"CPER physical memory section");
            var dimm=new Dimm{Handle=0x42};
            scan.Modules.Add(dimm);b[202]=2;b[278]=0x42;
            Log(scan,2,raw());Check(scan.Results.Last().Module==dimm,"CPER module handle");
            Log(scan,47,raw().Replace("</EventData>","<Data Name='ValidBits'>2</Data><Data Name='PhysicalAddress'>0x123456789</Data></EventData>"));
            Check(scan.Results.Last().Module==dimm,"raw handle on compact event");
            Log(scan,47,raw().Replace("</EventData>","<Data Name='ValidBits'>2</Data><Data Name='PhysicalAddress'>0x123456790</Data></EventData>"));
            Check(scan.Results.Last().Module==null,"mismatched raw address never used for slot");
            b[202]=0;b[278]=0;
            var synthetic=Example();
            b[104]=4;Log(synthetic,2,raw()); Log(synthetic,47,raw().Replace("</EventData>","<Data Name='ValidBits'>2</Data><Data Name='PhysicalAddress'>0x10000000</Data></EventData>"));
            b[104]=0x40;Log(synthetic,2,raw());
            b[104]=0;b[12]=3;Log(synthetic,2,raw());
            b[12]=2;Log(synthetic,3,raw());
            Check(synthetic.Filtered==5 && synthetic.Results.Count==0,"simulated, informational and truncated flags");
            var single=b;
            b=new byte[352];Array.Copy(single,b,200);
            b[10]=2;BitConverter.GetBytes(b.Length).CopyTo(b,20);
            BitConverter.GetBytes(272).CopyTo(b,128);BitConverter.GetBytes(272).CopyTo(b,200);b[204]=80;
            Log(synthetic,2,raw());
            Check(synthetic.Skipped==1 && synthetic.Results.Count==0,"overlapping CPER sections");
            b=single;
            b[144]=0;Log(scan,2,raw());Check(scan.Unknown==1,"other CPER section ignored");
            b[131]=0x7f;Log(scan,1,raw());Check(scan.Skipped==2,"CPER bounds");
            Check(scan.Report().Contains("0x1ACDEFFFF"),"report range");
            var diag=Example();
            Whea.DiagnosticResult(diag,"<Event><UserData><Results><NumBadPages>9</NumBadPages></Results></UserData></Event>","test");
            Check(diag.BadCount==9 && diag.Group().Length==0,"Windows Memory Diagnostic count is not an address");
            Whea.DiagnosticResult(diag,"<Event><EventData><Data Name='NumBadPages'>12</Data></EventData></Event>","test");
            Check(diag.BadCount==12 && diag.Summary().Contains("12"),"Windows Memory Diagnostic summary");
            Check(!scan.Map.Contains(0xC0000) && scan.Map.Contains(0x100000) && !scan.Map.Contains(0xFF),"physical map holes");
            byte[] list=new byte[40]; list[0]=1;list[16]=1; list[20]=7;list[23]=2;
            BitConverter.GetBytes(0x100000000UL).CopyTo(list,24);BitConverter.GetBytes(0x01000000U).CopyTo(list,32);
            var test=PhysicalMap.Decode(list);
            Check(test.Contains(0x1FFFFF) && !test.Contains(0x200000),"large memory descriptor");
            var overlap=new byte[60]; Array.Copy(list,overlap,40);Array.Copy(list,20,overlap,40,20);overlap[16]=2;
            Throws(()=>PhysicalMap.Decode(overlap),"overlapping memory ranges");
            list[0]=0; Throws(()=>PhysicalMap.Decode(list),"reject unknown map");
        }
        static void Imports() {
            string html="<html><style>0x104</style><script>badmemorylist 0x999</script><table><tr><td>Lowest Error Address 0xBAD0000</td></tr><tr><td>"+
                "[Data Error] Test: 1, CPU: 0, Address: 3C5027FB8/B2-U1, Expected: 00000001, Actual: 00000002</td></tr></table>"+
                "<code>bcdedit /set {badmemory} badmemorylist 0x3C5020 0x3C5027</code></html>";
            var results=Import.Parse(html);
            Check(results.Count==3 && results.First().Pfn==0x3C5027 && results[1].Pfn==0x3C5020 && results[2].Listing,"PassMark HTML and PFNs");
            Check(Import.Parse(html.Replace("Test: 1,","Test: 6,")).All(x=>!x.Pfn.HasValue),"block move not localized");
            Check(Import.Parse("Bad pages (excludes tests 0, 3, 8, 11)\r\n------\r\n0x300..0x302,0x400").Count==4,"Memtest86+ Bad Pages");
            var input=Example();
            input.Results=Import.Input("0x1111000  0x1111004 0x1111000",false);
            Check(input.Results.Count==2 && input.Group().Length==1 && input.Report().Contains("0x1111004"),"preserve offsets while deduplicating identical addresses");
            Check(Import.Input("0x1111000",true).Single().Pfn==0x1111000,"PFN not shifted twice");
            var trace=Import.Parse(html.Replace("Test: 1,","Test: invalid,"));
            Check(trace.Count==2 && trace.All(f=>!f.Pfn.HasValue),"unreadable test cannot promote unconfirmed PFNs");
            Throws(()=>Import.Parse("<script>broken\nbcdedit /set {badmemory} badmemorylist 0x100\n"),"incomplete HTML");
            Throws(()=>Import.Parse("bcdedit /set \"{badmemory} badmemorylist 0x100"),"unbalanced quotes");
            Throws(()=>Import.Input("0x0",false),"zero address");
            Throws(()=>Import.Input("0x100..0x101",false),"PFN range in address mode");
            Throws(()=>Import.Input("0xFFFFFFFFFFFFFFFF",true),"excess PFN");
            Check(Import.Input("0x300 0x300..0x302",true).All(x=>x.Imprecise),"range uncertainty preserved");
            Check(Import.Parse("bcdedit /set \"{badmemory}\" badmemorylist 0x101 0x202").Count==2,"quoted PowerShell identifier");
            Throws(()=>Import.Input("0x10..0x1000000",true),"oversized range");
            Throws(()=>Import.Input("0x5..0x1",true),"reversed range");
            Throws(()=>Import.Input("123456",false),"ambiguous base rejected");
            Throws(()=>Import.Parse("Lowest Error Address 0x123000\nHighest Error Address 0x123400"),"summary is not a list");
            Throws(()=>Import.Parse("bcdedit /set {badmemory} badmemorylist 0xABCD & foo"),"unrecognized command syntax ignored");
            Throws(()=>Import.Parse("<script>\nbcdedit /set {badmemory} badmemorylist 0x555\n</script>"),"no script input");
        }
        sealed class Fake:IStore {
            public State Current;
            public bool Fail;
            public int Writes;
            public State Read(){return Current;}
            public void SetPages(ulong[] pages){Current=new State(pages,Current.Allow); Writes++;}
            public void SetAccess(bool? allow){if(Fail)throw new IOException("simulated");Current=new State(Current.Pages,allow);Writes++;}
        }
        static void Boot() {
            var old=new State(new ulong[]{0x101,0x202},null);
            var fresh=old.Merge(new ulong[]{0x202,0x303},Map());
            Check(fresh.Pages.SequenceEqual(new ulong[]{0x101,0x202,0x303}) && fresh.Allow==false,"merge preserves existing entries");
            BootStore.VerifyText(old,"идентификатор {badmemory}\nbadmemorylist 0x101\n    0x202");
            Check(State.Load(old.Code).Same(old),"snapshot roundtrip");
            Throws(()=>BootStore.VerifyText(old,"id {badmemory}\nbadmemorylist 0x101"),"inconsistent second source");
            Throws(()=>old.Merge(new ulong[]{0xC0000},Map()),"memory gap prevented");
            Throws(()=>old.Merge(new ulong[]{0x101},Map()),"already present");
            Throws(()=>old.Merge(Enumerable.Range(1000,65).Select(i=>(ulong)i).ToArray(),Map()),"batch cap");
            BootStore.VerifyText(fresh,"id {badmemory}\nbadmemoryaccess No\ncustom 0x999\nbadmemorylist 0x101 0x202 0x303");
            Throws(()=>BootStore.VerifyText(fresh,"id {badmemory}\nbadmemoryaccess Yes\nbadmemorylist 0x101 0x202 0x303"),"mismatched access value");
            Throws(()=>BootStore.VerifyText(fresh,"id {badmemory}\nbadmemoryaccess Нет\nbadmemorylist 0x101 0x202 0x303 99"),"malformed BCD list");
            Throws(()=>old.Merge(new ulong[]{0x303,0x303},Map()),"duplicate plan");
            Throws(()=>Record.Parse("",new[]{old.Code,"no|0x30 0x101 0x202"}),"invalid page in undo record");
            var fake=new Fake{Current=old};
            Throws(()=>Change.Apply(fake,old,fresh,()=>{throw new IOException("simulated disk error");}),"cannot publish undo journal");
            Check(fake.Current.Same(old),"journal failure restores both values");
            fake=new Fake{Current=fresh};
            Throws(()=>Change.Apply(fake,fresh,old,()=>{throw new IOException("simulated rename failure");}),"cannot retire journal");
            Check(fake.Current.Same(fresh),"undo failure preserves current configuration");
            fake=new Fake{Current=old};
            Change.Apply(fake,old,fresh);
            Check(fake.Current.Same(fresh) && fake.Writes==2,"simulated apply");
            Change.Apply(fake,fresh,old);
            Check(fake.Current.Same(old),"simulated restore");
            fake.Fail=true;
            Throws(()=>Change.Apply(fake,old,fresh),"simulated access write failure");
            Check(fake.Current.Same(old),"rollback preserves original");
            int writes=fake.Writes;
            Throws(()=>Change.Apply(fake,fresh,old),"concurrent change");
            Check(writes==fake.Writes,"no stale writes");
            var r=Record.Parse("",new[]{old.Code,fresh.Code});
            Check(r.After.Same(fresh),"history parse");
            Throws(()=>Record.Parse("",new[]{fresh.Code,old.Code}),"corrupt history");
            foreach(bool? allowed in new bool?[]{null,true,false}) {
                var start=new State(new ulong[0],allowed);
                var next=start.Merge(new ulong[]{0x104},Map());
                var mem=new Fake{Current=start};
                Change.Apply(mem,start,next);Change.Apply(mem,next,start);
                Check(mem.Current.Same(start),"restore access "+(allowed.HasValue?allowed.Value.ToString():"unset"));
            }
        }
        static void ModulesAndTiming() {
            var names=System.Text.Encoding.ASCII.GetBytes("DIMM A1\0Bank 0\0ModuleCo\0DDR4-test\0\0");
            var raw=new byte[8+34+names.Length];
            BitConverter.GetBytes(raw.Length-8).CopyTo(raw,4);
            raw[8]=17;raw[9]=34;raw[10]=32;
            BitConverter.GetBytes((ushort)16384).CopyTo(raw,20);
            raw[24]=1;raw[25]=2;raw[26]=26;raw[31]=3;raw[34]=4;
            BitConverter.GetBytes((ushort)3200).CopyTo(raw,29);
            BitConverter.GetBytes((ushort)2400).CopyTo(raw,40);
            names.CopyTo(raw,42);
            var s=Example();
            s.Modules=Dimm.Parse(raw);
            var d=s.Modules.Single();
            Check(d.Handle==32 && d.Slot=="DIMM A1" && d.Bank=="Bank 0" && d.MiB==16384 && d.Type=="DDR4","SMBIOS type 17 locator and capacity");
            Check(d.Rate=="2400 / 3200 MT/s" && d.Maker=="ModuleCo" && d.Model=="DDR4-test","manufacturer and configured speed");
            Check(d.Clock.Contains("1200 MHz"),"nominal DDR clock derived from configured rate");
            Check(SpdBase.Crc(System.Text.Encoding.ASCII.GetBytes("123456789"),9)==0x31C3,"JEDEC CRC reference");
            var spd=new byte[128];spd[1]=0x11;spd[2]=12;spd[21]=5;
            spd[24]=spd[25]=spd[26]=112;spd[123]=unchecked((byte)-50);spd[27]=1;spd[28]=8;
            BitConverter.GetBytes(SpdBase.Crc(spd,126)).CopyTo(spd,126);
            var merged=new byte[raw.Length+140];
            raw.CopyTo(merged,0);BitConverter.GetBytes(merged.Length-8).CopyTo(merged,4);
            merged[raw.Length]=130;merged[raw.Length+1]=138;merged[raw.Length+4]=32;merged[raw.Length+8]=128;
            spd.CopyTo(merged,raw.Length+10);
            string profile=Dimm.Parse(merged).Single().Profile;
            Check(profile.Contains("15, 17") && profile.Contains("13.95") && profile.Contains("tRAS  33"),"native type 130 DDR4 profile and signed fine timebase");
            merged[raw.Length+35]^=1;
            Check(Dimm.Parse(merged).Single().Profile==null,"invalid DDR4 CRC rejected");
            var block=new SpdBase();block.Add(spd,0,0,64);
            Check(block.Describe()==null,"partial SPD suppressed");
            block.Add(spd,64,64,64);
            Check(block.Describe()==profile,"reassemble matching SPD blocks");
            block.Add(new byte[]{99},0,0,1);
            Check(block.Describe()==null,"overlapping SPD conflict rejected");
            raw[raw.Length-1]=1;Check(Dimm.Parse(raw).Count==0,"truncated SMBIOS strings");
            raw[raw.Length-1]=0;raw[9]=0;Check(Dimm.Parse(raw).Count==0,"invalid SMBIOS length");
            Check(Dimm.Resolve(s.Modules,2,32)==null && Dimm.Resolve(s.Modules,0x20000,33)==null && Dimm.Resolve(new[]{d,d},0x20000,32)==null,"handle must be unique and valid");
            Log(s,47,Xml("0x12001000","0x20002").Replace("</EventData>","<Data Name='ModuleHandle'>32</Data></EventData>"));
            Check(s.Results.Single().Module==d&&s.Results.Single().Line.Contains("DIMM A1"),"map WHEA module by SMBIOS handle");
            var t=s.Timings;
            t.Field("X","DRAM tCL,Auto");t.Field("X","tRAS=65535");t.Field("X","clock=2400");t.Field("X","tRP=12 ns");
            Check(t.Display()==T.NoTiming,"no inferred timing");
            t.Field("X","DRAM CAS Latency (tCL),16;[Optional:Auto]");t.Field("X","tRCD=17");t.Field("X","RAS Precharge=17");t.Field("X","tRAS=36 clocks");t.Field("X","Command Rate=2T");
            Check(t.Display().Contains("CL 16") && t.Display().Contains("tRAS 36") && t.Display().Contains("CR 2"),"firmware cycles");
            t.Field("X","tCL:18");
            Check(t.Display().Contains("CL —")&&!t.Display().Contains("CL 16"),"conflicting cycle values hidden");
            Check(s.Report().Contains("ModuleCo") && s.Report().Contains("tRCD 17"),"native timings included in report");
            var oem=System.Text.Encoding.ASCII.GetBytes("Memory tCL=14\0tRP=15\0\0");
            var bios=new byte[oem.Length+13];
            BitConverter.GetBytes(bios.Length-8).CopyTo(bios,4);
            bios[8]=11;bios[9]=5;bios[12]=2;oem.CopyTo(bios,13);
            var ts=new TimingSet();Dimm.Parse(bios,ts);
            Check(ts.Display().Contains("CL 14") && ts.Display().Contains("tRP 15"),"SMBIOS OEM timings");
        }
        static void Monitoring() {
            var s=Example();
            Log(s,47,Xml("0x12001000"));Log(s,46,Xml("0x12002000"));
            s.Results[0].Occurred=s.At.AddDays(-3);
            s.Results[1].Occurred=s.At;
            s.Results.AddRange(Import.Input("0xABC",true));
            var graph=Tracking.Days(s);
            Check(graph.Count==30 && graph[s.At.Date][1]==1 && graph.Values.Sum(x=>x.Sum())==2,"daily WHEA only");
            Check(graph[s.At.Date.AddDays(-1)].Sum()==0 && graph[s.At.Date.AddDays(-3)][0]==1,"empty days and severity");
            s.Days=0;s.Results[0].Occurred=s.At.AddYears(-5);
            Check(Tracking.Days(s).Count==366,"bound full-log chart");
            s.Days=30;
            var state=new State(new ulong[]{0x12002,0xD0000},false);
            var boot=s.At.AddDays(-1).ToUniversalTime();
            var verify=Tracking.Check(state,s,boot,boot.AddDays(-1),"");
            Check(verify.Contains(T.RebootSeen)&&verify.Contains(T.VisibleMap+"    /    1")&&verify.Contains(T.AbsentMap+"    /    0"),"boot map and log evidence");
            Check(Tracking.Check(state,s,boot,DateTime.UtcNow,"").Contains(T.RebootNeeded),"pending restart");
            s.Map.FaultText=()=>T.NoMap;
            Check(Tracking.Check(state,s,boot,null,"").Contains(T.UnknownMap),"incomplete map");
            Check(Language.Initialize(new[]{"--lang=en","--verify"}).Single()=="--verify","verification helper language");
            var snap=Snapshot.Capture(s);
            var clone=Snapshot.Parse(snap.Encode());
            Check(clone.Encode()==snap.Encode() && clone.Counts[0xABC]==0 && clone.Extras,"snapshot round trip");
            var next=Example();Log(next,47,Xml("0x12002000"));Log(next,47,Xml("0x22000000"));
            string comparison=clone.Compare(Snapshot.Capture(next));
            Check(comparison.Contains(T.NewPages+"   •   1")&&comparison.Contains(T.GonePages+"   •   2")&&comparison.Contains(T.BothPages+"   •   1"),"new, missing and recurring pages");
            Throws(()=>Snapshot.Parse(snap.Encode().Replace("0x12002","0x12001")),"duplicate snapshot PFN");
            Throws(()=>Snapshot.Parse(snap.Encode()+"extra"),"trailing snapshot junk");
            Throws(()=>Snapshot.Parse(snap.Encode().Split('\n')[0]),"missing snapshot data");
            Check(LiveWatch.Inspect(Map(),47,Xml("0x12345678")).Results.Count==1,"live memory event");
            Check(!LiveWatch.Inspect(Map(),17,Xml("0x12345678")).Results.Any(),"live ignores PCIe");
            Check(PageChart.Level(s.Group().First())==4,"critical map priority");
        }
        static void Buffers() {
            Check(LoadTest.Limit(500)==0 && LoadTest.Limit(600)==88 && LoadTest.Limit(2048)==1024 && LoadTest.Limit(64000)==4096,"memory budget");
            int last=0;
            var token=System.Threading.CancellationToken.None;
            Check(LoadTest.Run(2,1,token,i=>last=i)==T.LoadOk && last==100,"six fill and verify patterns");
            string mismatch=LoadTest.Run(1,1,token,i=>{},b=>b[0][7]^=1);
            Check(mismatch.Contains(T.Mismatch+"0x1C")&&mismatch.Contains(T.NoBufferPfn),"injected corruption has only buffer offset");
            Throws(()=>LoadTest.Run(1,1,new System.Threading.CancellationToken(true),i=>{}),"cancel stress");
            Throws(()=>LoadTest.Run(4097,1,token,i=>{}),"reject oversized test");
            Check(LoadTest.Latency(1,token,i=>last=i)>0 && last==100,"native dependent-load latency");
            Throws(()=>LoadTest.Latency(1,new System.Threading.CancellationToken(true),i=>{}),"cancel latency");
        }
        static void Updates() {
            var path=Path.Combine(Path.GetTempPath(),"RAMScopeTest-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            string pref=Path.Combine(path,"options.txt");
            string dir=Path.Combine(path,"v1.3.0");
            string dest=Path.Combine(dir,"RAMScope.exe");
            try {
                Preferences.Read(pref);
                Check(!Preferences.Dark&&!Preferences.Automatic&&Preferences.Alerts&&!File.Exists(pref),"no update traffic by default");
                Preferences.Write(pref,true,false,true); Preferences.Read(pref);
                Check(Preferences.Dark&&Preferences.Automatic&&!Preferences.Alerts,"persist theme, notifications and updates");
                File.WriteAllText(pref,"invalid");Preferences.Read(pref);
                Check(!Preferences.Dark&&!Preferences.Automatic,"invalid options fail closed");
                var exe=File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"RamScope.exe"));
                Func<byte[],string> hash=bytes=>{
                    using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
                };
                var sums=System.Text.Encoding.ASCII.GetBytes(hash(exe)+"  RAMScope.exe\n");
                Func<string,byte[],Updater.Asset> file=(name,bytes)=>new Updater.Asset{name=name,size=bytes.Length,digest="sha256:"+hash(bytes),
                    browser_download_url="https://github.com/BegemotX99/RAMScope/releases/download/v1.3.0/"+name};
                var json=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new Updater.Release{tag_name="v1.3.0",draft=false,prerelease=false,
                    assets=new[]{file("RAMScope.exe",exe),file("SHA256SUMS.txt",sums)}});
                var older=new Version(1,2,0,0);
                var release=Updater.Parse(json,older);
                Check(release!=null && Updater.Parse(json,new Version(1,3,0,0))==null && Updater.Parse(json,new Version(1,4,0,0))==null,"only a newer stable release");
                Throws(()=>Updater.Parse(json.Replace("v1.3.0","v1.3.0-beta"),older),"ignore pre-release tag");
                Throws(()=>Updater.Parse(json.Replace("github.com","example.com"),older),"reject foreign assets");
                Check(!Updater.Redirect(new Uri("http://release-assets.githubusercontent.com/")) &&
                    !Updater.Redirect(new Uri("https://release-assets.githubusercontent.com.example.org/")) &&
                    Updater.Redirect(new Uri("https://release-assets.githubusercontent.com/")),"HTTPS redirect scope");
                Check(Updater.Stage(release,exe,sums,path)==dest && File.Exists(dest),"verified offline portable update");
                Check(Updater.Stage(release,exe,sums,path)==dest,"same verified update reusable");
                exe[0]^=1;Throws(()=>Updater.Verify(release,exe,sums),"tampered download rejected");
                exe[0]^=1;sums[0]^=1;Throws(()=>Updater.Verify(release,exe,sums),"tampered checksums rejected");
            } finally {
                if(File.Exists(pref)) File.Delete(pref);
                if(File.Exists(dest)) File.Delete(dest);
                if(Directory.Exists(dir)) Directory.Delete(dir);
                Directory.Delete(path);
            }
        }
        static void Picture(Form f,string dir,string file) {
            Appearance.Apply(f);
            var controls=f.Controls.Cast<Control>().ToArray();
            using(var surface=new Panel{Size=f.ClientSize,BackColor=f.BackColor,Font=f.Font}) {
                surface.Controls.AddRange(controls);
                surface.CreateControl(); surface.PerformLayout();
                using(var img=new Bitmap(surface.Width,surface.Height)) { surface.DrawToBitmap(img,new Rectangle(0,0,img.Width,img.Height));img.Save(Path.Combine(dir,file+".png"),ImageFormat.Png); }
                f.Controls.AddRange(controls);
            }
        }
        static void Languages() {
            Check(!string.IsNullOrWhiteSpace(Language.WindowsLanguage()),"Windows display language query");
            Language.Select(LanguageMode.Auto,"ru-RU");
            Check(Language.Russian && Language.Code=="ru","Russian Windows display language");
            Language.Select(LanguageMode.Auto,"ru");
            Check(Language.Russian,"neutral Russian display language");
            Language.Select(LanguageMode.Auto,"en-AU");
            Check(!Language.Russian,"English Windows display language");
            Language.Select(LanguageMode.Auto,"fr-FR");
            Check(!Language.Russian,"fallback to English");
            Language.Select(LanguageMode.English,"ru");
            Check(!Language.Russian && Language.Mode==LanguageMode.English,"force English on Russian Windows");
            var path=Path.Combine(Path.GetTempPath(),"ramscope-"+Guid.NewGuid().ToString("N")+".txt");
            try {
                Check(Language.ReadPreference(path)==LanguageMode.Auto && !File.Exists(path),"first launch creates no preference");
                foreach(var mode in new[]{LanguageMode.Russian,LanguageMode.English,LanguageMode.Auto}) {
                    Check(Language.SavePreference(mode,path) && Language.ReadPreference(path)==mode,"persist "+mode);
                }
                File.WriteAllText(path,"xx");
                Check(Language.ReadPreference(path)==LanguageMode.Auto,"ignore invalid language");
                File.WriteAllText(path,new string('a',80));
                Check(Language.ReadPreference(path)==LanguageMode.Auto,"ignore oversized preference");
                Check(!Language.SavePreference(LanguageMode.Russian,null),"graceful persistence failure");
            } finally { if(File.Exists(path)) File.Delete(path); }
            var s=Example();
            Log(s,47,Xml("0x1ACDEF000"));
            Log(s,47,Xml("0x1ACDEF000","0"));
            s.Results.AddRange(Import.Input("0x1200110",false));
            s.Results.AddRange(Import.Parse("[Data Error] Test: 1, CPU: 0, Address: 1200110, Expected: 001, Actual: 002"));
            s.Results.AddRange(Import.Parse("Bad Pages\n0x4001..0x4002"));
            Whea.DiagnosticResult(s,"<Event><EventData><Data Name='NumBadPages'>0</Data></EventData></Event>","test");
            var en=s.Report();
            Check(en.Contains("Memory diagnostics") && en.Contains("Test 1") && en.Contains("Manual") &&
                !en.Any(c=>c>='\u0400' && c<='\u04ff'),"English report includes native and imported evidence");
            var settings=new State(new ulong[]{0x101,0x202},null);
            string code=settings.Code;
            Language.Select(LanguageMode.Russian,"en");
            var ru=s.Report();
            Check(ru.Contains("Диагностика оперативной памяти") && ru.Contains("Тест 1") && ru.Contains("Вручную") &&
                !ru.Contains("Memory diagnostics") && ru.Contains("0x1ACDEF000"),"switch report language without a new scan");
            Check(settings.Code==code && State.Load(code).Same(settings),"journal is language invariant");
            Check(Language.ReviewArguments(null)=="--lang=ru --manage","management uses the selected language");
            string[] args=Language.ReviewArguments(new ulong[]{0x101,0x202}).Split(' ');
            Language.Select(LanguageMode.English,"en");
            var rest=Language.Initialize(args);
            Check(Language.Russian && string.Join(" ",rest)=="--review 0x101 0x202","elevated review receives language and unmodified PFNs");
            Throws(()=>Language.Initialize(new[]{"--lang=fr","--manage"}),"reject unknown language in helper");
            Throws(()=>Language.Initialize(new[]{"--lang=en","--other"}),"reject unexpected helper");
            var strings=typeof(T).GetProperties(BindingFlags.Public|BindingFlags.Static);
            foreach(var mode in new[]{LanguageMode.English,LanguageMode.Russian}) {
                Language.Select(mode,null);
                Check(strings.Length>=210 && strings.All(p=>!string.IsNullOrWhiteSpace((string)p.GetValue(null))),"nonempty UI catalog "+mode);
                if(!Language.Russian) Check(s.Report()==en,"English report roundtrip");
            }
            Language.Select(LanguageMode.Auto,Language.WindowsLanguage());
        }
        static void Screens(string dir) {
            foreach(var mode in new[]{LanguageMode.English,LanguageMode.Russian}) {
                Language.Select(mode,null);
                RenderScreens(Path.Combine(dir,Language.Code));
            }
            Language.Select(LanguageMode.Auto,Language.WindowsLanguage());
        }
        static void RenderScreens(string dir) {
            Directory.CreateDirectory(dir);
            var s=Example();
            using(var f=new MainWindow()) {
                f.SettingsFile=Path.Combine(dir,"language-test.txt");
                f.ShowScan(s); Picture(f,dir,"empty");
                Check(f.Controls.OfType<Button>().Any(x=>x.Text.StartsWith(T.LabelForDays(30))),"initial scan period");
                Log(s,47,Xml("0x1ACDEF000"));Log(s,47,Xml("0x1ACDEF480"));
                Log(s,47,Xml("0x78900000")); Log(s,17,Xml("0"));
                s.Results.AddRange(Import.Input("0x4001..0x4002 0xD0000",true));
                f.ShowScan(s);
                var grid=f.Controls.OfType<DataGridView>().Single();
                Check(grid.Rows[grid.Rows.Count-1].Cells[0].ReadOnly,"non-RAM row unavailable");
                grid.Rows[0].Cells[0].Value=true;
                Picture(f,dir,"sample");
                Check(f.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<Button>()).Any(x=>x.Text==T.Review && x.Enabled),"selection enables review");
                Preferences.Dark=true;Appearance.Palette();Appearance.Apply(f);
                f.SwitchLanguage(Language.Mode);
                Picture(f,dir,"dark");
                Check(grid.BackgroundColor==Appearance.Surface && grid.Rows[0].Cells[1].InheritedStyle.ForeColor==Ui.Ink &&
                    grid.Rows[0].Cells[1].InheritedStyle.BackColor==Appearance.Surface,"dark grid contrast");
                Preferences.Dark=false;Appearance.Palette();Appearance.Apply(f);f.SwitchLanguage(Language.Mode);
                using(var options=f.Options()) Picture(options,dir,"settings");
                using(var compare=MainWindow.CompareDialog(s)) Picture(compare,dir,"compare");
                using(var load=LoadTest.Dialog()) Picture(load,dir,"stress");
                var data=Example();
                for(int i=0;i<30;i++) {
                    int hits=new[]{1,0,2,1,0,0,4,1,3,0,5,4,0,1,0,4,0,0,3,1,2,7,2,0,0,1,2,4,6,3}[i];
                    for(int j=0;j<hits;j++) {
                        Log(data,j>=5?46:47,Xml(Num.Hex(0x10000000UL+((ulong)(i*i%159)*0x2B000000)+((ulong)j*8192))));
                        data.Results.Last().Occurred=data.At.AddDays(i-29);
                    }
                }
                using(var history=Ui.Chart(data,false)) Picture(history,dir,"history");
                using(var chart=Ui.Chart(data,true)) {
                    Picture(chart,dir,"map");
                    var heat=chart.Controls.OfType<PageChart>().Single();
                    ulong end=heat.Last;
                    while(heat.Zoom(0)) {}
                    Check(heat.Step==1 && !heat.Zoom(-1) && heat.Last<=320,"zoom down to individual PFNs");
                    heat.ResetView(); Check(heat.Last==end,"map reset");
                }
                var start=Language.Mode;
                f.Add(Import.Input("0x1ACDEF800",false),null);
                grid.Rows[0].Cells[0].Value=true;
                var report=s.Report();
                var other=Language.Russian?LanguageMode.English:LanguageMode.Russian;
                f.SwitchLanguage(other);
                Check(f.Text==T.MainTitle && grid.Columns[1].HeaderText==T.PfnHeading && s.Report().Contains(T.ManualSource),"live UI and source labels translated");
                Check(Equals(grid.Rows[0].Cells[0].Value,true) && s.Report().Contains("0x1ACDEF800") &&
                    Language.ReadPreference(f.SettingsFile)==other,"live switch keeps checks and manual imports");
                f.SwitchLanguage(start);
                Check(s.Report()==report && Equals(grid.Rows[0].Cells[0].Value,true),"switching back preserves original observations");
                f.SwitchLanguage(LanguageMode.Auto);
                Check(Language.ReadPreference(f.SettingsFile)==LanguageMode.Auto &&
                    Language.Russian==Language.WindowsLanguage().Equals("ru",StringComparison.OrdinalIgnoreCase),"automatic mode restores Windows language");
                f.SwitchLanguage(start);
                using(var prompt=Ui.Preview(new ulong[]{0x1ACDEF})) {
                    Check(prompt.ActiveControl!=null && prompt.ActiveControl.Text==T.Cancel,"confirmation defaults to cancel");
                    Picture(prompt,dir,"confirm");
                }
            }
            var old=new State(new ulong[]{0x101},null);
            using(var f=new Review(old,old.Merge(new ulong[]{0x1ACDEF},Map()),null,"")) {
                Picture(f,dir,"preview");
                var check=f.Controls.OfType<CheckBox>().ToArray();
                var ok=f.Controls.OfType<Button>().Single(b=>b.Text==T.Exclude);
                Check(!ok.Enabled,"write disabled by default");
                check[0].Checked=true;Check(!ok.Enabled,"one acknowledgement insufficient");
                check[1].Checked=true;Check(ok.Enabled,"review ready after both checks");
                check[0].Checked=false;Check(!ok.Enabled,"review can be withdrawn");
            }
        }
        [STAThread] public static int Main(string[] args) {
            try {
                Logs(); Imports(); Boot(); Languages(); ModulesAndTiming(); Monitoring(); Buffers(); Updates();
                if(args.Contains("--scan")) {
                    var s=Whea.Read(30);
                    Console.WriteLine("DIMM slots "+s.Modules.Count+" • native cycle data "+(s.Timings.Display()!=T.NoTiming)+" • valid DDR4 SPD "+s.Modules.Count(m=>m.Profile!=null));
                    Console.WriteLine(s.Summary());Console.WriteLine("Events "+s.Events+"  |  memory "+s.Results.Count+"  |  runs "+s.Map.Runs.Count);
                    Check(s.Error==null && s.Map.Fault==null,"read-only live smoke");
                    using(var watcher=new System.Diagnostics.Eventing.Reader.EventLogWatcher(new System.Diagnostics.Eventing.Reader.EventLogQuery(
                        "System",System.Diagnostics.Eventing.Reader.PathType.LogName,LiveWatch.Filter))) {
                        watcher.EventRecordWritten+=(sender,a)=>a.EventRecord?.Dispose();
                        watcher.Enabled=true;
                        Check(watcher.Enabled,"read-only subscription start");
                        watcher.Enabled=false;
                    }
                }
                if(args.Length>1 && args[0]=="--screens") { Application.EnableVisualStyles();Screens(args[1]); }
                Console.WriteLine("Passed "+count); return 0;
            }catch(Exception e){Console.WriteLine(e.ToString());return 1;}
        }
    }
}
