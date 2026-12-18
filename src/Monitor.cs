using System;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Windows.Forms;

namespace RamScope {
    sealed class LiveWatch:IDisposable {
        public const string Filter="*[System[Provider[@Name='Microsoft-Windows-WHEA-Logger'] and (EventID=1 or EventID=2 or EventID=22 or EventID=23 or EventID=46 or EventID=47 or EventID=48 or EventID=49)]]";
        readonly object gate=new object();
        readonly EventLogWatcher watcher;
        readonly Timer clock=new Timer{Interval=1800};
        readonly NotifyIcon icon;
        readonly Func<bool> ready;
        readonly Action refresh;
        readonly Action<string> failed;
        readonly PhysicalMap map;
        int events,critical;
        ulong? last;
        string fault;
        bool closed;
        public LiveWatch(PhysicalMap memory,System.Drawing.Icon graphic,Func<bool> idle,Action onChange,Action<string> error) {
            map=memory;ready=idle;refresh=onChange;failed=error;
            watcher=new EventLogWatcher(new EventLogQuery("System",PathType.LogName,Filter));
            icon=new NotifyIcon{Icon=graphic,Text="RAMScope  •  WHEA"};
            try {
                watcher.EventRecordWritten+=OnEvent;
                clock.Tick+=Tick;
                watcher.Enabled=true;icon.Visible=true;
                clock.Start();
            } catch { Dispose();throw; }
        }
        internal static Scan Inspect(PhysicalMap memory,int id,string xml) {
            var scan=new Scan{Map=memory};
            Whea.Parse(scan,id,"",xml);
            return scan;
        }
        void OnEvent(object sender,EventRecordWrittenEventArgs args) {
            try {
                using(var record=args.EventRecord) {
                    if(args.EventException!=null) throw args.EventException;
                    if(record==null||record.ProviderName!="Microsoft-Windows-WHEA-Logger") return;
                    var scan=Inspect(map,record.Id,record.ToXml());
                    lock(gate) {
                        if(closed || scan.Results.Count==0) return;
                        events++;
                        if(scan.Results.Any(r=>r.Fatal)) critical++;
                        last=scan.Results.Select(r=>r.Pfn).FirstOrDefault(p=>p.HasValue);
                    }
                }
            } catch(Exception ex) {lock(gate) if(!closed) fault=ex.Message;}
        }
        void Tick(object sender,EventArgs e) {
            if(closed||!ready()) return;
            int count,bad;ulong? pfn;string message;
            lock(gate) {
                count=events;bad=critical;pfn=last;message=fault;
                events=critical=0;last=null;
            }
            if(message!=null) {failed(message);return;}
            if(count==0) return;
            refresh();
            if(Preferences.Alerts) icon.ShowBalloonTip(6000,"RAMScope  •  WHEA",
                T.NewEvents+count+"     "+T.Critical+" × "+bad+
                (pfn.HasValue?"\r\nPFN "+Num.Hex(pfn.Value):""),bad>0?ToolTipIcon.Error:ToolTipIcon.Warning);
        }
        public void Dispose() {
            lock(gate) {if(closed) return;closed=true;}
            clock.Stop();clock.Dispose();
            icon.Visible=false;icon.Dispose();
            watcher.EventRecordWritten-=OnEvent;
            watcher.Dispose();
        }
    }
}
