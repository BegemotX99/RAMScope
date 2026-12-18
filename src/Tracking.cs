using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace RamScope {
    static class Tracking {
        [DllImport("kernel32.dll")]
        static extern ulong GetTickCount64();
        public static string Verify() {
            var state=new BootStore().Read();
            var last=History.Latest(state);
            DateTime? written=null;
            if(last!=null && !last.Prepared && last.After.Same(state)) written=File.GetLastWriteTimeUtc(last.FileName);
            var boot=DateTime.UtcNow.AddMilliseconds(-(double)GetTickCount64());
            var scan=Whea.Read(0,false);
            string warning="";
            try { BootStore.CheckOverrides(); } catch(Exception ex) { warning=ex.Message; }
            if(!new BootStore().Read().Same(state)) throw new InvalidOperationException(T.StateShift);
            return Check(state,scan,boot,written,warning);
        }
        public static string Check(State state,Scan s,DateTime boot,DateTime? written,string warning) {
            var report=new StringBuilder();
            report.AppendLine(T.VerifyTitle).AppendLine(state.Display);
            report.AppendLine(T.BootTime+boot.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"));
            if(written.HasValue) {
                report.AppendLine(T.JournalTime+written.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"));
                report.AppendLine(written.Value.AddSeconds(5)<boot?T.RebootSeen:T.RebootNeeded);
            } else report.AppendLine(T.NoJournal);
            if(state.Allow!=false) report.AppendLine(T.AccessWarning);
            if(!string.IsNullOrEmpty(warning)) report.AppendLine(warning);
            report.AppendLine(s.PfaText());
            if(s.Map.Fault!=null) report.AppendLine(s.Map.Fault);
            if(s.Error!=null) report.AppendLine(s.Error);
            if(s.Skipped>0) report.AppendLine(T.ParseCount+s.Skipped);
            var recent=s.Results.Where(r=>r.IsWhea && r.Occurred.HasValue && r.Occurred.Value.ToUniversalTime()>=boot).ToArray();
            report.AppendLine().AppendLine(T.SinceBoot+recent.Length+"    "+T.Critical+" × "+recent.Count(r=>r.Fatal));
            report.AppendLine(T.BootColumns);
            var hits=recent.Where(r=>r.Pfn.HasValue).ToLookup(r=>r.Pfn.Value);
            foreach(ulong p in state.Pages) {
                bool known=s.Map.Fault==null && s.Map.Runs.Count>0 && p>=0x100 && Environment.SystemPageSize==4096;
                bool visible=known && s.Map.Contains(p);
                string status=!known?T.UnknownMap:visible?T.VisibleMap:T.AbsentMap;
                report.AppendLine(Num.Hex(p)+"    /    "+status+"    /    "+(hits[p].Any()?hits[p].Count().ToString():s.Error==null?"0":"—"));
            }
            report.AppendLine().AppendLine(T.BootLimits);
            return report.AppendLine(T.BootLogLimit).ToString();
        }
        public static SortedDictionary<DateTime,int[]> Days(Scan s) {
            var rows=new SortedDictionary<DateTime,int[]>();
            var records=s.Results.Where(r=>r.IsWhea && r.Occurred.HasValue && r.Occurred.Value.Date<=s.At.Date).ToArray();
            DateTime start=s.Days==0?records.Select(r=>r.Occurred.Value.Date).DefaultIfEmpty(s.At.Date).Min():s.At.Date.AddDays(1-s.Days);
            start=new[]{start,s.At.Date.AddDays(-365)}.Max();
            for(var d=start;d<=s.At.Date;d=d.AddDays(1)) rows[d]=new int[2];
            foreach(var r in records) if(r.Occurred.Value.Date>=start) rows[r.Occurred.Value.Date][r.Fatal?1:0]++;
            return rows;
        }
    }

    sealed class Snapshot {
        public DateTime Date;
        public int Days,Unresolved;
        public bool Limited,Extras;
        public readonly SortedDictionary<ulong,int> Counts=new SortedDictionary<ulong,int>();
        public static Snapshot Capture(Scan s) {
            var snap=new Snapshot{Date=s.At,Days=s.Days,Limited=s.Error!=null||s.Skipped>0,Extras=s.Results.Any(r=>!r.IsWhea),
                Unresolved=s.Results.Count(r=>!r.Pfn.HasValue)};
            foreach(var p in s.Group()) snap.Counts.Add(p.Id,p.Count);
            return snap;
        }
        public string Encode() {
            var b=new StringBuilder();
            b.AppendLine(string.Join(" ","RAMScope1",Date.ToString("yyyyMMddHHmmss",CultureInfo.InvariantCulture),Days,Unresolved,Limited?1:0,Extras?1:0,Counts.Count));
            foreach(var pair in Counts) b.AppendLine(Num.Hex(pair.Key)+" "+pair.Value);
            return b.ToString();
        }
        public static Snapshot Read(string path) {
            using(var fs=File.OpenRead(path)) {
                if(fs.Length>8*1024*1024) throw new InvalidDataException(T.InvalidSnapshot);
                using(var reader=new StreamReader(fs,Encoding.UTF8)) return Parse(reader.ReadToEnd());
            }
        }
        static int Int(string text) {
            int n;
            if(!int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out n)||n>10000000) throw new FormatException(T.InvalidSnapshot);
            return n;
        }
        public static Snapshot Parse(string data) {
            var snap=new Snapshot();
            using(var r=new StringReader(data)) {
                var h=(r.ReadLine()??"").Split(' ');
                var invalid=new InvalidDataException(T.InvalidSnapshot);
                if(h.Length!=7 || h[0]!="RAMScope1" || !DateTime.TryParseExact(h[1],"yyyyMMddHHmmss",CultureInfo.InvariantCulture,DateTimeStyles.None,out snap.Date)
                    || Int(h[4])>1 || Int(h[5])>1 || !new[]{0,7,30,90}.Contains(Int(h[2]))) throw invalid;
                snap.Days=Int(h[2]); snap.Unresolved=Int(h[3]); snap.Limited=Int(h[4])==1; snap.Extras=Int(h[5])==1;
                int count=Int(h[6]);
                if(count>300000) throw invalid;
                for(int i=0;i<count;i++) {
                    var pair=(r.ReadLine()??"").Split(' ');
                    ulong p;
                    if(pair.Length!=2 || !pair[0].StartsWith("0x",StringComparison.Ordinal) || !Num.Try(pair[0],out p) ||
                        p>Num.MaxPfn || snap.Counts.ContainsKey(p)) throw invalid;
                    snap.Counts.Add(p,Int(pair[1]));
                }
                if(r.ReadLine()!=null) throw invalid;
            }
            return snap;
        }
        string Summary() {
            return Date.ToString("yyyy-MM-dd HH:mm")+"   /   "+T.LabelForDays(Days)+"   /   PFN × "+Counts.Count+
                "   /   "+T.Records+" × "+Counts.Values.Sum(v=>(long)v)+"   /   "+T.NoPageCount+Unresolved+
                (Limited?"   •   "+T.IncompleteLog:"")+(Extras?"   •   "+T.ManualOrImport:"");
        }
        public string Compare(Snapshot after) {
            var b=new StringBuilder();
            b.AppendLine(T.BeforeText+Summary()).AppendLine(T.AfterText+after.Summary());
            if(Days!=after.Days || Extras!=after.Extras || Date>=after.Date || Limited || after.Limited)
                b.AppendLine(T.DifferentInputs);
            if(after.Days==0 || Date>after.Date.AddDays(-after.Days)) b.AppendLine(T.Overlap);
            b.AppendLine(T.SnapCaution);
            b.AppendLine(T.MappingHint);
            Action<string,IEnumerable<ulong>> section=(title,items)=>{
                var keys=items.OrderBy(k=>k).ToArray();
                b.AppendLine().AppendLine(title+"   •   "+keys.Length);
                foreach(ulong k in keys) b.AppendLine(Num.Hex(k)+"    "+(Counts.ContainsKey(k)?Counts[k].ToString():"—")+"   →   "+(after.Counts.ContainsKey(k)?after.Counts[k].ToString():"—"));
            };
            section(T.NewPages,after.Counts.Keys.Except(Counts.Keys));
            section(T.BothPages,Counts.Keys.Intersect(after.Counts.Keys));
            section(T.GonePages,Counts.Keys.Except(after.Counts.Keys));
            return b.ToString();
        }
    }
}
