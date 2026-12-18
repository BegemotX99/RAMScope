using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Text;
using System.Threading.Tasks;

namespace RamScope {
    sealed partial class MainWindow {
        LiveWatch live;
        readonly Button[] tools=new Button[8];
        void ToolNames() {
            var names=new[]{T.Graph,T.MapTool,T.ModulesTool,T.Stress,T.CompareTool,T.VerifyTool,
                live==null?T.LiveOff:T.LiveOn,T.Settings};
            for(int i=0;i<names.Length;i++) tools[i].Text=names[i];
            tools[6].ForeColor=live==null?Ui.Ink:Ui.Accent;
        }
        static void Display(Form f) {using(f) f.ShowDialog();}
        void AddTools() {
            var bar=Ui.Place(this,new TableLayoutPanel{ColumnCount=8,RowCount=1,Margin=Padding.Empty,Padding=Padding.Empty},21,146,1022,44,Ui.Wide);
            var actions=new Action[]{()=>Display(Ui.Chart(scan,false)),()=>Display(Ui.Chart(scan,true)),
                ()=>Ui.TextReport(TimingSet.Inventory(scan),T.ModulesTool),()=>Display(LoadTest.Dialog()),()=>Display(CompareDialog(scan)),
                ()=>Launch(null,true),ToggleLive,()=>Display(Options())};
            for(int i=0;i<actions.Length;i++) {
                bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,12.5f));
                var b=tools[i]=Ui.Btn(bar,"",0,0,119,actions[i]);
                b.Dock=DockStyle.Fill;b.Margin=new Padding(4,3,4,3);
                b.Font=Ui.Font(9.3f,true);
            }
            ToolNames();
            Disposed+=(o,e)=>{live?.Dispose();live=null;};
        }
        void ToggleLive() {
            if(live!=null) {live.Dispose();live=null;}
            else {
                live=new LiveWatch(scan.Map,Icon,()=>!busy&&!IsDisposed,()=>RefreshEvents(true),
                    message=>{if(live!=null) ToggleLive();Ui.Error(new IOException(message));});
                RefreshEvents(true);
            }
            ToolNames();
        }
        internal static Form CompareDialog(Scan current) {
            var snap=Snapshot.Capture(current);
            var f=new Form();
            Ui.Init(f,T.CompareTool,706,354,true);
            Ui.Label(f,T.CompareTitle,20,9,666,48,16,true);
            Ui.Label(f,T.CompareSteps,23,58,660,86,10,false,Ui.Dim);
            Ui.Label(f,T.SnapCaution,23,148,660,74,10,true,Ui.Orange);
            Func<string,Snapshot> open=title=>{
                using(var dialog=new OpenFileDialog{Title=title,Filter="RAMScope (*.ramscope)|*.ramscope"})
                    return dialog.ShowDialog(f)==DialogResult.OK?Snapshot.Read(dialog.FileName):null;
            };
            Ui.Btn(f,T.SaveSnap,25,228,200,()=>{
                using(var dialog=new SaveFileDialog{FileName="RAMScope-"+snap.Date.ToString("yyyyMMdd-HHmmss")+".ramscope",
                    Filter="RAMScope (*.ramscope)|*.ramscope",DefaultExt="ramscope"}) {
                    if(dialog.ShowDialog(f)==DialogResult.OK) File.WriteAllText(dialog.FileName,snap.Encode(),new UTF8Encoding(false));
                }
            });
            Ui.Btn(f,T.VsNow,235,228,225,()=>{
                var before=open(T.BeforeText); if(before!=null) Ui.TextReport(before.Compare(snap),T.CompareTool);
            },true);
            Ui.Btn(f,T.TwoSnaps,470,228,210,()=>{
                var before=open(T.BeforeText); if(before==null) return;
                var after=open(T.AfterText); if(after!=null) Ui.TextReport(before.Compare(after),T.CompareTool);
            });
            f.CancelButton=Ui.Btn(f,T.Close,522,291,158,()=>f.Close());
            f.ResumeLayout(true);return f;
        }
    }
}
