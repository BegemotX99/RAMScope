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
    static class Ui {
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
            var b=Place(p,new Button{Text=text,BackColor=primary?Accent:Color.White,ForeColor=primary?Color.White:Ink,
                FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,UseVisualStyleBackColor=false,Font=Font(9.6f,true)},x,y,w,38,anchors);
            b.FlatAppearance.BorderSize=primary?0:1;
            b.FlatAppearance.BorderColor=Rule;
            b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(0,88,76):Color.FromArgb(231,243,242);
            b.EnabledChanged+=(s,e)=>b.BackColor=b.Enabled?(primary?Accent:Color.White):Rule;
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
            form.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        public static void Error(Exception ex) { MessageBox.Show(ex.Message,"RamScope",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        public static void TextReport(string text) {
            using(var f=new Form()) {
                Init(f,"RamScope   /   Отчёт",925,570);
                f.MinimumSize=new Size(680,420);
                Label(f,"Отчёт о памяти",20,12,410,38,16,true);
                var t=Place(f,new TextBox{Multiline=true,ReadOnly=true,BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle,
                    ScrollBars=ScrollBars.Both,WordWrap=false,Font=Font(10,false,true),Text=text,MaxLength=0},22,62,881,430,Fill);
                t.Select(0,0);
                Btn(f,"Сохранить TXT…",567,510,178,()=>{
                    using(var dialog=new SaveFileDialog{FileName="RamScope-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".txt",Filter="Текст UTF-8|*.txt",AddExtension=true,DefaultExt="txt"}) {
                        if(dialog.ShowDialog(f)==DialogResult.OK) File.WriteAllText(dialog.FileName,text,new UTF8Encoding(true));
                    }
                },true,End);
                f.CancelButton=Btn(f,"Закрыть",756,510,147,()=>f.Close(),false,End);
                f.ResumeLayout(true); f.ShowDialog();
            }
        }
        public static List<Finding> Manual() {
            using(var form=new Form()) {
                Init(form,"RamScope   /   Добавить результаты",660,398,true);
                Label(form,"Значения из теста памяти",22,12,600,42,16,true);
                var mode=Place(form,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},26,72,606,30);
                mode.Items.AddRange(new[]{"Физические адреса в байтах  •  поле Address","Номера страниц PFN  •  Bad Pages в Memtest86+"});
                var info=Label(form,"",23,109,610,55,10,false,Dim);
                mode.SelectedIndexChanged+=(s,e)=>info.Text=mode.SelectedIndex==0 ?
                    "Введите значения с префиксом 0x через пробел. Не используйте виртуальные адреса программы или данные из столбцов Expected и Actual." :
                    "Каждый PFN уже обозначает страницу. Для диапазона введите две точки между PFN. Диапазон может включать исправные страницы.";
                mode.SelectedIndex=0;
                var box=Place(form,new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Font=Font(11,false,true),MaxLength=65536},26,177,606,107);
                Label(form,"Добавление в таблицу не меняет конфигурацию Windows.",23,287,610,36,9.5f,false,Dim);
                List<Finding> result=null;
                Btn(form,"Добавить в отчёт",302,337,182,()=>{result=Import.Input(box.Text,mode.SelectedIndex==1); form.DialogResult=DialogResult.OK;},true);
                form.CancelButton=Btn(form,"Отмена",496,337,136,()=>form.Close());
                form.ResumeLayout(true);
                return form.ShowDialog()==DialogResult.OK?result:null;
            }
        }
    }

    sealed class MainWindow:Form {
        readonly Button period;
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
            Ui.Init(this,"RAMScope 1.1   /   Диагностика оперативной памяти",1064,686);
            MinimumSize=new Size(1000,600);
            var header=Ui.Place(this,new Panel{BackColor=Ui.Ink},0,0,1064,78,Ui.Wide);
            Ui.Place(header,new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom},22,15,48,48);
            Ui.Label(header,"RAMScope",80,9,250,36,18,true,Color.White);
            Ui.Label(header,"ДИАГНОСТИКА ОЗУ",82,43,240,22,8.5f,true,Ui.Mint);
            hardware=Ui.Label(header,"Чтение конфигурации…",350,17,686,42,11,true,Color.White,Ui.Wide);
            hardware.TextAlign=ContentAlignment.MiddleRight;
            var rangeMenu=new ContextMenuStrip{Font=Ui.Font(10)};
            period=Ui.Btn(this,"30 дней     ▾",25,101,151,()=>rangeMenu.Show(period,0,period.Height));
            foreach(int days in new[]{7,30,90,0}) {
                string label=days==0?"Весь журнал":days+" дней";
                rangeMenu.Items.Add(label,null,(o,e)=>{daysBack=days;period.Text=label+"     ▾";RefreshEvents();});
            }
            Disposed+=(o,e)=>rangeMenu.Dispose();
            refresh=Ui.Btn(this,"Обновить WHEA",186,101,166,()=>RefreshEvents(),true);
            load=Ui.Btn(this,"Импорт MemTest86",367,101,190,()=>ImportFile());
            manual=Ui.Btn(this,"Ввести адреса",567,101,147,()=>{var items=Ui.Manual(); if(items!=null) Add(items,"Ручной ввод");});
            manage=Ui.Btn(this,"BCD и отмена",734,101,148,()=>Launch(null),false,Ui.Right);
            report=Ui.Btn(this,"Отчёт и экспорт",892,101,147,()=>Ui.TextReport(scan.Report()),false,Ui.Right);
            var cards=Ui.Place(this,new TableLayoutPanel{ColumnCount=3,RowCount=1,BackColor=Ui.Bg},20,156,1024,82,Ui.Wide);
            for(int i=0;i<3;i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.333f));
            events=Card(cards,"Все события WHEA",0);
            memory=Card(cards,"Записи об ошибках ОЗУ",1);
            pages=Card(cards,"Страницы с адресом",2);
            summary=Ui.Label(this,"Читаем системный журнал…",23,240,1018,43,10,true,Ui.Dim,Ui.Wide);
            grid=Ui.Place(this,new DataGridView{AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,
                BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false,ColumnHeadersHeight=40,
                ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
                GridColor=Ui.Rule,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,EnableHeadersVisualStyles=false,
                ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None},25,285,1014,260,Ui.Fill);
            grid.RowTemplate.Height=38;
            grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(226,234,241),ForeColor=Ui.Ink,
                SelectionBackColor=Color.FromArgb(226,234,241),SelectionForeColor=Ui.Ink,Font=Ui.Font(9.5f,true),Padding=new Padding(5,0,0,0)};
            grid.DefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.White,ForeColor=Ui.Ink,SelectionBackColor=Color.FromArgb(220,244,239),
                SelectionForeColor=Ui.Ink,Font=Ui.Font(),Padding=new Padding(5,0,0,0)};
            grid.Columns.Add(new DataGridViewCheckBoxColumn{HeaderText="Выбор",FillWeight=70,MinimumWidth=65});
            string[] titles={"Страница PFN","Пример адреса","Записи","Источник","Оценка"};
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
                Ui.TextReport("Страница "+Num.Hex(p.Id)+"    /    "+p.Status+"\r\n\r\n"+string.Join("\r\n",p.Items.Select(i=>i.Line)));
            }};
            empty=Ui.Place(this,new Panel{BackColor=Color.White},25,285,1014,260,Ui.Fill);
            emptyTitle=Ui.Label(empty,"Поиск записей памяти…",15,15,984,42,15,true,Ui.Ink,Ui.Wide);
            emptyInfo=Ui.Label(empty,"",15,60,984,65,10.5f,false,Ui.Dim,Ui.Wide);
            emptyTitle.TextAlign=emptyInfo.TextAlign=ContentAlignment.MiddleCenter;
            empty.Resize+=(s,e)=>CenterEmpty();
            CenterEmpty();
            origin=Ui.Label(this,"",24,548,1016,42,9.3f,false,Ui.Dim,Ui.Low|AnchorStyles.Right);
            var foot=Ui.Place(this,new Panel{BackColor=Color.White},0,597,1064,89,Ui.Low|AnchorStyles.Right);
            selection=Ui.Label(foot,"Ничего не выбрано",22,12,570,30,11,true);
            Ui.Label(foot,"Изменения загрузки потребуют прав администратора и подтверждения.",23,43,660,26,9.5f,false,Ui.Dim);
            apply=Ui.Btn(foot,"Проверить и исключить…",777,24,262,()=>Launch(chosen.OrderBy(x=>x).ToArray()),true,Ui.Right);
            apply.Enabled=false;
            Shown+=(s,e)=>RefreshEvents();
            ResumeLayout(true);
            var available=Screen.FromControl(this).WorkingArea;
            if(Height>available.Height && available.Height>=MinimumSize.Height) Height=available.Height;
            if(Width>available.Width && available.Width>=MinimumSize.Width) Width=available.Width;
        }
        void CenterEmpty() {
            int offset=Math.Max(2,(empty.Height-emptyTitle.Height-emptyInfo.Height)/2);
            emptyTitle.Top=offset; emptyInfo.Top=emptyTitle.Bottom;
        }
        static Label Card(TableLayoutPanel parent,string caption,int i) {
            var p=new Panel{BackColor=Color.White,Margin=new Padding(5,0,5,0),Dock=DockStyle.Fill};
            parent.Controls.Add(p,i,0);
            Ui.Label(p,caption,14,7,275,26,9.5f,true,Ui.Dim);
            return Ui.Label(p,"—",13,32,267,42,19,true,i==2?Ui.Accent:Ui.Ink);
        }
        void Busy(bool b) {
            busy=b;
            foreach(Control c in new Control[]{period,refresh,manual,load,report,manage,grid}) c.Enabled=!busy;
            UseWaitCursor=b;
            UpdateBottom();
        }
        async void RefreshEvents() {
            if(busy) return;
            Busy(true);
            summary.Text="Читаем системный журнал…";
            int days=daysBack;
            try {
                var data=await Task.Run(()=>Whea.Read(days));
                if(!IsDisposed) ShowScan(data);
            } catch(Exception ex) { Ui.Error(ex); }
            finally { if(!IsDisposed) Busy(false); }
        }
        internal void ShowScan(Scan data) {
            scan=data;
            originalCount=scan.Results.Count;
            RenderData();
        }
        void RenderData() {
            if(scan.Results.Count>originalCount) scan.Results.RemoveRange(originalCount,scan.Results.Count-originalCount);
            scan.Results.AddRange(extras);
            scan.Imported=extras.Count==0?"":"Загружено  "+string.Join(", ",files)+". Список PFN и последние строки отчёта могут быть неполными.";
            groups=scan.Group();
            chosen.Clear();
            events.Text=scan.Error!=null && scan.Events==0?"—":scan.Events.ToString("N0");
            memory.Text=scan.Results.Count(x=>!x.Listing).ToString("N0");
            pages.Text=groups.Length.ToString("N0");
            hardware.Text=scan.Hardware;
            summary.Text=scan.Summary();
            summary.ForeColor=scan.Error!=null || scan.Results.Count>0 || scan.Map.Fault!=null || scan.BadCount>0 || scan.Skipped>0 || scan.Filtered>0 ? Ui.Orange : Ui.Dim;
            empty.Visible=groups.Length==0;
            grid.Visible=groups.Length>0;
            emptyTitle.Text=scan.Error!=null?"Проверьте доступ к журналу":scan.Results.Count==0 && scan.BadCount==0?"Нет страниц для исключения":"Нет точных адресов";
            emptyInfo.Text="Для проверки памяти без ECC загрузите отчёт MemTest86 с флешки\r\nили введите номера из режима Bad Pages в Memtest86+.";
            origin.Text=extras.Count>0?"Внешних записей — "+extras.Count+". Нажмите здесь, чтобы убрать импорт. Двойной щелчок по странице откроет подробности.":
                "Данные на "+scan.At.ToString("dd.MM.yyyy  HH:mm")+"    /    Другие события "+(scan.Other+scan.Unknown)+"    /    Пропущено "+(scan.Skipped+scan.Filtered)+"    /    Двойной щелчок по странице откроет подробности.";
            origin.Cursor=extras.Count>0?Cursors.Hand:Cursors.Default;
            origin.Click-=ClearImport; if(extras.Count>0) origin.Click+=ClearImport;
            rendering=true;
            grid.Rows.Clear();
            var rows=new List<DataGridViewRow>();
            foreach(var p in groups) {
                var row=new DataGridViewRow();
                row.CreateCells(grid,false,Num.Hex(p.Id),p.Sample,p.Count>0?p.Count.ToString():"—",p.Sources,p.Status);
                row.Height=grid.RowTemplate.Height;
                row.Cells[0].ReadOnly=false;
                if(!p.InRam) {
                    row.DefaultCellStyle.ForeColor=Ui.Dim;
                    row.Cells[0]=new DataGridViewTextBoxCell{Value="—",ToolTipText="Адрес вне разрешённых диапазонов ОЗУ."};
                    row.Cells[0].ReadOnly=true;
                }
                row.Cells[5].Style.ForeColor=p.Status=="Есть повторы"?Ui.Accent:Ui.Orange;
                rows.Add(row);
            }
            if(rows.Count>0) grid.Rows.AddRange(rows.ToArray());
            grid.ClearSelection();
            rendering=false; UpdateBottom();
        }
        void ClearImport(object sender,EventArgs e) {
            if(busy) return;
            extras.Clear(); files.Clear(); fingerprints.Clear(); RenderData();
        }
        void UpdateBottom() {
            selection.Text=chosen.Count==0?"Страницы не выбраны":chosen.Count>64?"Выберите не более 64 страниц":"Исключить выбранные страницы?     "+chosen.Count+" шт.   /   "+(chosen.Count*4)+" КиБ";
            apply.Enabled=!busy && chosen.Count>0 && chosen.Count<=64;
        }
        void Add(List<Finding> findings,string source) {
            if (extras.Count+findings.Count>25000) throw new InvalidOperationException("Сначала уберите предыдущий импорт.");
            extras.AddRange(findings); files.Add(source); RenderData();
        }
        async void ImportFile() {
            using(var dlg=new OpenFileDialog{Filter="Отчёты MemTest86|*.html;*.htm;*.txt;*.log|Все файлы|*.*"}) {
                if(dlg.ShowDialog(this)!=DialogResult.OK) return;
                
                Busy(true);
                try {
                    string path=dlg.FileName, fingerprint=null;
                    var data=await Task.Run(()=>Import.FileData(path,out fingerprint));
                    if(IsDisposed) return;
                    if(fingerprints.Contains(fingerprint)) throw new InvalidOperationException("Этот отчёт уже импортирован. Повторные записи не добавлены.");
                    if(files.Contains(dlg.SafeFileName)) throw new InvalidOperationException("Такое имя уже используется. Переименуйте второй отчёт для различения источников.");
                    Add(data,dlg.SafeFileName);
                    fingerprints.Add(fingerprint);
                } catch(Exception ex) { Ui.Error(ex); }
                finally { if(!IsDisposed) Busy(false); }
            }
        }
        async void Launch(ulong[] request) {
            if(request!=null && request.Any(id=>!chosen.Contains(id) || !scan.Map.Contains(id))) return;
            if(request!=null && MessageBox.Show(this,"Передать на проверку "+request.Length+" стр. ("+(4*request.Length)+" КиБ)?\r\n\r\n"+
                Num.List(request)+"\r\n\r\nНа следующем экране вы увидите текущую конфигурацию и сможете подтвердить изменение или отказаться.",
                "Проверка исключений",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
            Busy(true);
            try {
                int code;
                if(BootStore.Admin) code=Review.Open(request);
                else {
                    var info=new ProcessStartInfo(Application.ExecutablePath,request==null?"--manage":"--review "+Num.List(request)){
                        Verb="runas",UseShellExecute=true,WorkingDirectory=Environment.SystemDirectory};
                    using(var child=Process.Start(info)) { await Task.Run(()=>child.WaitForExit()); code=child.ExitCode; }
                }
                if(!IsDisposed && code==10) {
                    chosen.Clear(); RenderData();
                    summary.Text="BCD изменён. Перезагрузите Windows вручную и повторно проверьте память.";
                }
            } catch(System.ComponentModel.Win32Exception e) { if(e.NativeErrorCode!=1223) Ui.Error(e); }
            catch(Exception e) { Ui.Error(e); }
            finally { if(!IsDisposed) Busy(false); }
        }
    }
}
