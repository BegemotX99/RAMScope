using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;

namespace RamScope {
    static partial class Ui {
        public static Color Ink=Color.FromArgb(18,39,63),Dim=Color.FromArgb(72,96,119),
            Accent=Color.FromArgb(0,107,93),Bg=Color.FromArgb(243,246,250),Rule=Color.FromArgb(218,227,235),
            Mint=Color.FromArgb(63,227,188),Orange=Color.FromArgb(155,76,13);
        public const AnchorStyles Wide=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        public const AnchorStyles Fill=Wide|AnchorStyles.Bottom;
        public const AnchorStyles Right=AnchorStyles.Top|AnchorStyles.Right;
        public const AnchorStyles Low=AnchorStyles.Bottom|AnchorStyles.Left;
        public const AnchorStyles End=AnchorStyles.Bottom|AnchorStyles.Right;
        public static Font Font(float size=10,bool bold=false,bool code=false) {
            return new Font(code?"Consolas":"Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);
        }
        public static T Place<T>(Control parent,T item,int x,int y,int w,int h, AnchorStyles anchors=AnchorStyles.Top|AnchorStyles.Left) where T:Control {
            item.Bounds=new Rectangle(x,y,w,h);
            item.Anchor=anchors;
            parent.Controls.Add(item);
            return item;
        }
        public static Label Label(Control p,string text,int x,int y,int w,int h,float size=10,bool bold=false,Color? color=null,AnchorStyles anchors=AnchorStyles.Top|AnchorStyles.Left) {
            return Place(p,new Label{Text=text,Font=Font(size,bold),AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,ForeColor=color??Ink},x,y,w,h,anchors);
        }
        public static Button Btn(Control p,string text,int x,int y,int w,Action action,bool primary=false,AnchorStyles anchors=AnchorStyles.Top|AnchorStyles.Left) {
            var b=Place(p,new Button{Text=text,BackColor=primary?Appearance.Primary:Appearance.Surface,ForeColor=primary?Color.White:Ink,
                FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,UseVisualStyleBackColor=false,Font=Font(9.6f,true)},x,y,w,38,anchors);
            b.FlatAppearance.BorderSize=primary?0:1;
            b.FlatAppearance.BorderColor=Rule;
            b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(0,88,76):Appearance.Hover;
            b.EnabledChanged+=(s,e)=>b.BackColor=b.Enabled?(primary?Appearance.Primary:Appearance.Surface):Rule;
            b.Click+=(s,e)=>{try {action();} catch(Exception ex) {Error(ex);} };
            return b;
        }
        public static void Init(Form form,string title,int width,int height,bool fixedSize=false) {
            form.SuspendLayout();
            form.AutoScaleMode=AutoScaleMode.Dpi;
            form.AutoScaleDimensions=new SizeF(96,96);
            form.Font=Font();
            form.Text=title;
            form.BackColor=Bg; form.ForeColor=Ink;
            form.StartPosition=FormStartPosition.CenterScreen;
            if (fixedSize) { form.FormBorderStyle=FormBorderStyle.FixedDialog; form.MaximizeBox=false; form.MinimizeBox=false; }
            form.ClientSize=new Size(width,height);
            form.Load+=(o,e)=>Appearance.Apply(form);
            form.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        public static void Error(Exception ex) { MessageBox.Show(ex.Message,"RamScope",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        public static void TextReport(string text,string title=null) {
            using(var f=new Form()) {
                Init(f,title??T.ReportWindow,925,570);
                f.MinimumSize=new Size(680,420);
                Label(f,title??T.ReportTitle,20,12,860,38,16,true);
                var t=Place(f,new TextBox{Multiline=true,ReadOnly=true,BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle,
                    ScrollBars=ScrollBars.Both,WordWrap=false,Font=Font(10,false,true),Text=text,MaxLength=0},22,62,881,430,Fill);
                t.Select(0,0);
                Btn(f,T.SaveText,567,510,178,()=>{
                    using(var dialog=new SaveFileDialog{Title=T.SaveText,FileName="RamScope-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".txt",Filter=T.TextFilter,AddExtension=true,DefaultExt="txt"}) {
                        if(dialog.ShowDialog(f)==DialogResult.OK) File.WriteAllText(dialog.FileName,text,new UTF8Encoding(true));
                    }
                },true,End);
                f.CancelButton=Btn(f,T.Close,756,510,147,()=>f.Close(),false,End);
                f.ResumeLayout(true); f.ShowDialog();
            }
        }
        internal static Form Preview(ulong[] pages) {
            var form=new Form();
            Init(form,T.PreviewTitle,654,356,true);
            Label(form,T.GoToPreview,21,12,615,44,15,true);
            Label(form,T.SelectedTotal+"   "+pages.Length+"    /    "+4*pages.Length+T.KiB,23,60,608,28,10,true,Accent);
            Place(form,new TextBox{Multiline=true,ReadOnly=true,BackColor=Color.White,
                ScrollBars=ScrollBars.Vertical,Font=Font(10,false,true),Text=Num.List(pages)},25,96,604,101);
            Label(form,T.PreviewAction,22,202,610,72,10,false,Dim);
            Btn(form,T.Continue,305,294,158,()=>form.DialogResult=DialogResult.OK,true);
            var cancel=Btn(form,T.Cancel,474,294,155,()=>form.DialogResult=DialogResult.Cancel);
            form.CancelButton=cancel; form.ActiveControl=cancel;
            form.ResumeLayout(true);
            return form;
        }
        public static List<Finding> Manual() {
            using(var form=new Form()) {
                Init(form,T.InputWindow,660,398,true);
                Label(form,T.InputTitle,22,12,600,42,16,true);
                var mode=Place(form,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},26,72,606,30);
                mode.Items.AddRange(new[]{T.ByteOption,T.PfnOption});
                var info=Label(form,"",23,109,610,55,10,false,Dim);
                mode.SelectedIndexChanged+=(s,e)=>info.Text=mode.SelectedIndex==0 ?
                    T.AddressHelp :
                    T.PfnHelp;
                mode.SelectedIndex=0;
                var box=Place(form,new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Font=Font(11,false,true),MaxLength=65536},26,177,606,107);
                Label(form,T.InputHint,23,287,610,36,9.5f,false,Dim);
                List<Finding> result=null;
                Btn(form,T.AddToReport,302,337,182,()=>{result=Import.Input(box.Text,mode.SelectedIndex==1); form.DialogResult=DialogResult.OK;},true);
                form.CancelButton=Btn(form,T.Cancel,496,337,136,()=>form.Close());
                form.ResumeLayout(true);
                return form.ShowDialog()==DialogResult.OK?result:null;
            }
        }
    }

    sealed partial class MainWindow:Form {
        readonly Button period,languageButton;
        readonly Label subtitle,privilege;
        readonly Label[] cardTitles=new Label[3];
        readonly ContextMenuStrip rangeMenu=new ContextMenuStrip{Font=Ui.Font(10)};
        readonly ContextMenuStrip languages=new ContextMenuStrip{Font=Ui.Font(10)};
        bool pendingRestart,manualEntries;
        internal string SettingsFile=Language.PreferencePath;
        int daysBack=30;
        readonly Label hardware,events,memory,pages,summary,selection,origin,emptyTitle,emptyInfo;
        readonly Button refresh,load,manual,report,apply,manage;
        readonly DataGridView grid;
        readonly Panel empty;
        readonly List<Finding> extras=new List<Finding>();
        readonly HashSet<string> files=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> fingerprints=new HashSet<string>();
        readonly HashSet<ulong> chosen=new HashSet<ulong>();
        Page[] groups=new Page[0];
        Scan scan;
        bool busy,rendering;
        int originalCount;
        public MainWindow() {
            Ui.Init(this,T.MainTitle,1064,732);
            MinimumSize=new Size(1060,655);
            var header=Ui.Place(this,new Panel{Name="Masthead",BackColor=Appearance.Header},0,0,1064,78,Ui.Wide);
            Ui.Place(header,new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom},22,15,48,48);
            Ui.Label(header,"RAMScope",80,9,250,36,18,true,Color.White);
            subtitle=Ui.Label(header,T.Subtitle,82,43,286,22,8.5f,true,Ui.Mint);
            hardware=Ui.Label(header,T.ReadingHardware,252,17,620,42,11,true,Color.White,Ui.Wide);
            hardware.TextAlign=ContentAlignment.MiddleRight;
            languageButton=Ui.Btn(header,Language.ButtonText,893,20,146,()=>languages.Show(languageButton,0,languageButton.Height),false,Ui.Right);
            languageButton.Name="Language";
            languageButton.BackColor=Appearance.Header;
            languageButton.ForeColor=Color.White;
            languageButton.FlatAppearance.BorderColor=Ui.Dim;
            languageButton.FlatAppearance.MouseOverBackColor=Ui.Accent;
            languageButton.FlatAppearance.MouseDownBackColor=Ui.Accent;
            languageButton.EnabledChanged+=(o,e)=>languageButton.BackColor=Appearance.Header;
            foreach(LanguageMode mode in new[]{LanguageMode.Auto,LanguageMode.English,LanguageMode.Russian}) {
                var item=new ToolStripMenuItem{Tag=mode};
                item.Click+=(o,e)=>SwitchLanguage(mode);
                languages.Items.Add(item);
            }
            period=Ui.Btn(this,"",25,101,151,()=>rangeMenu.Show(period,0,period.Height));
            foreach(int days in new[]{7,30,90,0}) {
                var item=new ToolStripMenuItem{Tag=days};
                item.Click+=(o,e)=>{daysBack=days;UpdateMenus();RefreshEvents();};
                rangeMenu.Items.Add(item);
            }
            UpdateMenus();
            Disposed+=(o,e)=>{rangeMenu.Dispose();languages.Dispose();};
            refresh=Ui.Btn(this,T.Refresh,186,101,166,()=>RefreshEvents(),true);
            load=Ui.Btn(this,T.Import,367,101,190,()=>ImportFile());
            manual=Ui.Btn(this,T.EnterAddresses,567,101,147,()=>{var items=Ui.Manual(); if(items!=null) Add(items,null);});
            manage=Ui.Btn(this,T.Manage,734,101,148,()=>Launch(null),false,Ui.Right);
            report=Ui.Btn(this,T.ReportExport,892,101,147,()=>Ui.TextReport(scan.Report()),false,Ui.Right);
            var cards=Ui.Place(this,new TableLayoutPanel{ColumnCount=3,RowCount=1,BackColor=Ui.Bg},20,202,1024,82,Ui.Wide);
            for(int i=0;i<3;i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.333f));
            events=Card(cards,T.EventCount,0);
            memory=Card(cards,T.MemoryCount,1);
            pages=Card(cards,T.PageCount,2);
            summary=Ui.Label(this,T.ReadingEvents,23,286,1018,43,10,true,Ui.Dim,Ui.Wide);
            grid=Ui.Place(this,new DataGridView{AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,
                BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false,ColumnHeadersHeight=40,
                ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
                GridColor=Ui.Rule,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,EnableHeadersVisualStyles=false,
                ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None},25,331,1014,260,Ui.Fill);
            grid.RowTemplate.Height=38;
            grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(226,234,241),ForeColor=Ui.Ink,
                SelectionBackColor=Color.FromArgb(226,234,241),SelectionForeColor=Ui.Ink,Font=Ui.Font(9.5f,true),Padding=new Padding(5,0,0,0)};
            grid.DefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.White,ForeColor=Ui.Ink,SelectionBackColor=Color.FromArgb(220,244,239),
                SelectionForeColor=Ui.Ink,Font=Ui.Font(),Padding=new Padding(5,0,0,0)};
            grid.Columns.Add(new DataGridViewCheckBoxColumn{HeaderText=T.Select,FillWeight=70,MinimumWidth=65});
            string[] titles={T.PfnHeading,T.Sample,T.Records,T.Source,T.Status};
            int[] widths={149,182,80,233,202};
            for(int i=0;i<titles.Length;i++) {
                var col=new DataGridViewTextBoxColumn{HeaderText=titles[i],FillWeight=widths[i],ReadOnly=true,SortMode=DataGridViewColumnSortMode.NotSortable};
                if(i<2) col.DefaultCellStyle.Font=Ui.Font(10.5f,true,true);
                grid.Columns.Add(col);
            }
            grid.CurrentCellDirtyStateChanged+=(s,e)=>{ if(grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell) grid.CommitEdit(DataGridViewDataErrorContexts.Commit); };
            grid.CellValueChanged+=(s,e)=>{
                if(rendering || e.RowIndex<0 || e.ColumnIndex!=0 || e.RowIndex>=groups.Length) return;
                var item=groups[e.RowIndex];
                if(item.InRam && Equals(grid.Rows[e.RowIndex].Cells[0].Value,true)) chosen.Add(item.Id);
                else chosen.Remove(item.Id);
                UpdateBottom();
            };
            grid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0 && e.ColumnIndex>0) {
                var p=groups[e.RowIndex];
                Ui.TextReport(T.Page+Num.Hex(p.Id)+"    /    "+p.Status+"\r\n\r\n"+string.Join("\r\n",p.Items.Select(i=>i.Line)));
            }};
            empty=Ui.Place(this,new Panel{BackColor=Color.White},25,331,1014,260,Ui.Fill);
            emptyTitle=Ui.Label(empty,T.Searching,15,15,984,42,15,true,Ui.Ink,Ui.Wide);
            emptyInfo=Ui.Label(empty,"",15,60,984,65,10.5f,false,Ui.Dim,Ui.Wide);
            emptyTitle.TextAlign=emptyInfo.TextAlign=ContentAlignment.MiddleCenter;
            empty.Resize+=(s,e)=>CenterEmpty();
            CenterEmpty();
            origin=Ui.Label(this,"",24,594,1016,42,9.3f,false,Ui.Dim,Ui.Low|AnchorStyles.Right);
            var foot=Ui.Place(this,new Panel{BackColor=Color.White},0,643,1064,89,Ui.Low|AnchorStyles.Right);
            selection=Ui.Label(foot,T.NoSelection,22,12,570,30,11,true);
            privilege=Ui.Label(foot,T.PrivilegeHint,23,43,660,26,9.5f,false,Ui.Dim);
            apply=Ui.Btn(foot,T.Review,777,24,262,()=>Launch(chosen.OrderBy(x=>x).ToArray()),true,Ui.Right);
            apply.Enabled=false;
            AddTools();
            Shown+=(s,e)=>{RefreshEvents();if(Preferences.Automatic)CheckVersion(true);};
            ResumeLayout(true);
            var available=Screen.FromControl(this).WorkingArea;
            if(Height>available.Height && available.Height>=MinimumSize.Height) Height=available.Height;
            if(Width>available.Width && available.Width>=MinimumSize.Width) Width=available.Width;
        }
        void UpdateMenus() {
            languageButton.Text=Language.ButtonText;
            languageButton.AccessibleName=T.LanguageLabel;
            foreach(ToolStripMenuItem item in languages.Items) {
                LanguageMode mode=(LanguageMode)item.Tag;
                item.Text=mode==LanguageMode.Auto?T.Auto:mode==LanguageMode.Russian?"Русский":"English";
                item.Checked=mode==Language.Mode;
            }
            period.Text=T.LabelForDays(daysBack)+"     ▾";
            foreach(ToolStripMenuItem item in rangeMenu.Items) {
                item.Text=T.LabelForDays((int)item.Tag);
                item.Checked=(int)item.Tag==daysBack;
            }
        }

        internal void SwitchLanguage(LanguageMode mode) {
            if(busy) return;
            Language.Select(mode,Language.WindowsLanguage());
            SuspendLayout();
            try {
                Text=T.MainTitle; ToolNames();
                UpdateMenus();
                subtitle.Text=T.Subtitle;
                privilege.Text=T.PrivilegeHint;
                refresh.Text=T.Refresh; load.Text=T.Import; manual.Text=T.EnterAddresses;
                manage.Text=T.Manage; report.Text=T.ReportExport; apply.Text=T.Review;
                cardTitles[0].Text=T.EventCount; cardTitles[1].Text=T.MemoryCount; cardTitles[2].Text=T.PageCount;
                string[] titles={T.Select,T.PfnHeading,T.Sample,T.Records,T.Source,T.Status};
                for(int i=0;i<titles.Length;i++) grid.Columns[i].HeaderText=titles[i];
                if(scan!=null) RenderData(true);
                else {
                    hardware.Text=T.ReadingHardware; summary.Text=T.ReadingEvents;
                    emptyTitle.Text=T.Searching; UpdateBottom();
                }
            } finally { ResumeLayout(true); }
            if(!Language.SavePreference(mode,SettingsFile))
                MessageBox.Show(this,T.PreferenceWarning,"RAMScope",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }

        void CenterEmpty() {
            int offset=Math.Max(2,(empty.Height-emptyTitle.Height-emptyInfo.Height)/2);
            emptyTitle.Top=offset; emptyInfo.Top=emptyTitle.Bottom;
        }
        Label Card(TableLayoutPanel parent,string caption,int i) {
            var p=new Panel{BackColor=Color.White,Margin=new Padding(5,0,5,0),Dock=DockStyle.Fill};
            parent.Controls.Add(p,i,0);
            cardTitles[i]=Ui.Label(p,caption,14,7,275,26,9.5f,true,Ui.Dim);
            return Ui.Label(p,"—",13,32,267,42,19,true,i==2?Ui.Accent:Ui.Ink);
        }
        void Busy(bool b) {
            busy=b;
            foreach(var tool in tools) tool.Enabled=!b;
            foreach(Control c in new Control[]{languageButton,period,refresh,manual,load,report,manage,grid}) c.Enabled=!busy;
            UseWaitCursor=b;
            UpdateBottom();
        }
        async void RefreshEvents(bool preserve=false) {
            if(busy) return;
            Busy(true);
            summary.Text=T.ReadingEvents;
            int days=daysBack;
            try {
                var data=await Task.Run(()=>Whea.Read(days,!preserve));
                if(preserve && scan!=null) data.Timings=scan.Timings;
                if(!IsDisposed) ShowScan(data,preserve);
            } catch(Exception ex) {
                if(!IsDisposed) {
                    if(scan==null) ShowScan(new Scan{Map=new PhysicalMap{FaultText=()=>T.MapReadFailed},LogError=ex.Message,Days=days});
                    Ui.Error(ex);
                }
            }
            finally { if(!IsDisposed) Busy(false); }
        }
        internal void ShowScan(Scan data,bool preserve=false) {
            scan=data;
            originalCount=scan.Results.Count;
            RenderData(preserve);
        }
        void RenderData(bool keepSelection=false) {
            if(scan.Results.Count>originalCount) scan.Results.RemoveRange(originalCount,scan.Results.Count-originalCount);
            scan.Results.AddRange(extras);
            IEnumerable<string> sources=files;
            if(manualEntries) sources=sources.Concat(new[]{T.ManualSource});
            scan.Imported=extras.Count==0?"":T.Imported+string.Join(", ",sources)+T.PartialImport;
            groups=scan.Group();
            if(!keepSelection) chosen.Clear();
            else chosen.IntersectWith(groups.Where(g=>g.InRam).Select(g=>g.Id));
            events.Text=scan.Error!=null && scan.Events==0?"—":scan.Events.ToString("N0");
            memory.Text=scan.Results.Count(x=>!x.Listing).ToString("N0");
            pages.Text=groups.Length.ToString("N0");
            hardware.Text=scan.Hardware;
            summary.Text=pendingRestart?T.RestartHint:scan.Summary();
            summary.ForeColor=scan.Error!=null || scan.Results.Count>0 || scan.Map.Fault!=null || scan.BadCount>0 || scan.Skipped>0 || scan.Filtered>0 ? Ui.Orange : Ui.Dim;
            empty.Visible=groups.Length==0;
            grid.Visible=groups.Length>0;
            emptyTitle.Text=scan.Error!=null?T.CheckAccess:scan.Results.Count==0 && scan.BadCount==0?T.NoPages:T.NoAddresses;
            emptyInfo.Text=T.EmptyHint;
            origin.Text=extras.Count>0?T.FileCount+extras.Count+T.ClearImport:
                T.DataTime+scan.At.ToString("dd.MM.yyyy  HH:mm")+T.OtherCount+(scan.Other+scan.Unknown)+T.SkippedCount+(scan.Skipped+scan.Filtered)+T.OpenHint;
            origin.Cursor=extras.Count>0?Cursors.Hand:Cursors.Default;
            origin.Click-=ClearImport; if(extras.Count>0) origin.Click+=ClearImport;
            rendering=true;
            grid.Rows.Clear();
            var rows=new List<DataGridViewRow>();
            foreach(var p in groups) {
                var row=new DataGridViewRow();
                row.CreateCells(grid,chosen.Contains(p.Id),Num.Hex(p.Id),p.Sample,p.Count>0?p.Count.ToString():"—",p.Sources,p.Status);
                row.Height=grid.RowTemplate.Height;
                row.DefaultCellStyle.ForeColor=Ui.Ink;
                row.DefaultCellStyle.BackColor=Appearance.Surface;
                row.DefaultCellStyle.SelectionForeColor=Ui.Ink;
                row.Cells[0].ReadOnly=false;
                if(!p.InRam) {
                    row.DefaultCellStyle.ForeColor=Ui.Dim;
                    row.Cells[0]=new DataGridViewTextBoxCell{Value="—",ToolTipText=T.OutsideTip};
                    row.Cells[0].ReadOnly=true;
                }
                row.Cells[5].Style.ForeColor=p.Status==T.Repeated?Ui.Accent:Ui.Orange;
                rows.Add(row);
            }
            if(rows.Count>0) grid.Rows.AddRange(rows.ToArray());
            grid.ClearSelection();
            rendering=false; UpdateBottom();
        }
        void ClearImport(object sender,EventArgs e) {
            if(busy) return;
            extras.Clear(); files.Clear(); fingerprints.Clear(); manualEntries=false; RenderData();
        }
        void UpdateBottom() {
            selection.Text=chosen.Count==0?T.NoSelection:chosen.Count>64?T.SelectionLimit:T.SelectionPrompt+chosen.Count+T.SelectionDivider+(chosen.Count*4)+T.KiB;
            apply.Enabled=!busy && chosen.Count>0 && chosen.Count<=64;
        }
        internal void Add(List<Finding> findings,string source) {
            if (extras.Count+findings.Count>25000) throw new InvalidOperationException(T.ClearFirst);
            extras.AddRange(findings);
            if(source==null) manualEntries=true;
            else files.Add(source);
            RenderData();
        }
        async void ImportFile() {
            using(var dlg=new OpenFileDialog{Title=T.FileOpen,Filter=T.FileFilter}) {
                if(dlg.ShowDialog(this)!=DialogResult.OK) return;
                
                Busy(true);
                try {
                    string path=dlg.FileName, fingerprint=null;
                    var data=await Task.Run(()=>Import.FileData(path,out fingerprint));
                    if(IsDisposed) return;
                    if(fingerprints.Contains(fingerprint)) throw new InvalidOperationException(T.DuplicateReport);
                    if(files.Contains(dlg.SafeFileName)) throw new InvalidOperationException(T.DuplicateName);
                    Add(data,dlg.SafeFileName);
                    fingerprints.Add(fingerprint);
                } catch(Exception ex) { Ui.Error(ex); }
                finally { if(!IsDisposed) Busy(false); }
            }
        }
        async void Launch(ulong[] request,bool verify=false) {
            if(request!=null && request.Any(id=>!chosen.Contains(id) || !scan.Map.Contains(id))) return;
            if(request!=null) {
                using(var preview=Ui.Preview(request))
                    if(preview.ShowDialog(this)!=DialogResult.OK) return;
            }
            Busy(true);
            try {
                int code;
                if(BootStore.Admin && verify) {
                    var result=await Task.Run(()=>Tracking.Verify());
                    if(!IsDisposed) Ui.TextReport(result,T.VerifyTitle);
                    return;
                }
                if(BootStore.Admin) code=Review.Open(request);
                else {
                    var info=new ProcessStartInfo(Application.ExecutablePath,verify?"--lang="+Language.Code+" --verify":Language.ReviewArguments(request)){
                        Verb="runas",UseShellExecute=true,WorkingDirectory=Environment.SystemDirectory};
                    using(var child=Process.Start(info)) { await Task.Run(()=>child.WaitForExit()); code=child.ExitCode; }
                }
                if(!IsDisposed && code==10) {
                    pendingRestart=true; RenderData();
                }
            } catch(System.ComponentModel.Win32Exception e) { if(e.NativeErrorCode!=1223) Ui.Error(e); }
            catch(Exception e) { Ui.Error(e); }
            finally { if(!IsDisposed) Busy(false); }
        }
    }
}
