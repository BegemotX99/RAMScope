using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace RamScope {
    static class Preferences {
        public static bool Dark,Automatic;
        public static bool Alerts=true;
        public static string FileName => Language.PreferencePath==null?null:Path.Combine(Path.GetDirectoryName(Language.PreferencePath),"options.txt");
        public static void Read(string path) {
            Dark=Automatic=false; Alerts=true;
            try {
                if(path==null || !File.Exists(path) || new FileInfo(path).Length>20) return;
                string value=File.ReadAllText(path);
                if(value.Length!=3 || value.Trim('0','1').Length!=0) return;
                Dark=value[0]=='1'; Alerts=value[1]=='1'; Automatic=value[2]=='1';
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        public static void Write(string path,bool dark,bool alerts,bool automatic) {
            if(string.IsNullOrEmpty(path)) throw new IOException(T.PreferenceWarning);
            string folder=Path.GetDirectoryName(path);
            Directory.CreateDirectory(folder);
            var temp=Path.Combine(folder,Path.GetRandomFileName());
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var w=new StreamWriter(f)) w.Write((dark?"1":"0")+(alerts?"1":"0")+(automatic?"1":"0"));
            try {
                if(File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
            } finally {if(File.Exists(temp)) File.Delete(temp);}
            Dark=dark; Alerts=alerts; Automatic=automatic;
        }
    }
    static class Appearance {
        static readonly Color[] light={Ui.Ink,Ui.Dim,Ui.Bg,Ui.Rule,Ui.Orange,Ui.Accent,Color.White};
        static readonly Color[] dark={Color.FromArgb(232,239,250),Color.FromArgb(179,197,219),Color.FromArgb(17,26,39),
            Color.FromArgb(60,79,103),Color.FromArgb(255,185,112),Color.FromArgb(78,224,191),Color.FromArgb(31,45,64)};
        public static Color Header=>light[0];
        public static Color Surface=>Preferences.Dark?dark[6]:light[6];
        public static Color Primary=>light[5];
        public static Color Hover=>Preferences.Dark?dark[3]:Color.FromArgb(231,243,242);
        public static void Palette() {
            var a=Preferences.Dark?dark:light;
            Ui.Ink=a[0]; Ui.Dim=a[1]; Ui.Bg=a[2]; Ui.Rule=a[3]; Ui.Orange=a[4]; Ui.Accent=a[5];
        }
        static Color Convert(Color c) {
            var from=Preferences.Dark?light:dark;
            var to=Preferences.Dark?dark:light;
            for(int i=0;i<from.Length;i++) if(c.ToArgb()==from[i].ToArgb()) return to[i];
            return c;
        }
        public static void Apply(Control c) {
            if(c.Name=="Masthead") return;
            if(c is Button b) {
                bool primary=b.FlatAppearance.BorderSize==0;
                b.BackColor=b.Enabled?(primary?Primary:Surface):Ui.Rule;
                b.ForeColor=primary?Color.White:Ui.Ink;
                b.FlatAppearance.BorderColor=Ui.Rule;
                b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(0,88,76):Hover;
            } else if(c is DataGridView grid) {
                grid.GridColor=Ui.Rule;grid.BackgroundColor=Surface;
                var h=grid.ColumnHeadersDefaultCellStyle;var d=grid.DefaultCellStyle;
                h.BackColor=h.SelectionBackColor=Preferences.Dark?dark[3]:Color.FromArgb(226,234,241);
                h.ForeColor=h.SelectionForeColor=d.ForeColor=d.SelectionForeColor=Ui.Ink;
                d.BackColor=Surface;
                d.SelectionBackColor=Preferences.Dark?Color.FromArgb(25,83,81):Color.FromArgb(220,244,239);
                grid.ColumnHeadersDefaultCellStyle=h;
                grid.DefaultCellStyle=d;
                return;
            } else if(c is TextBoxBase || c is ComboBox || c is NumericUpDown) {
                c.BackColor=Surface;c.ForeColor=Ui.Ink;
            } else {
                if(c is Form) {c.BackColor=Ui.Bg;c.ForeColor=Ui.Ink;}
                else {c.BackColor=Convert(c.BackColor);c.ForeColor=Convert(c.ForeColor);}
            }
            foreach(Control child in c.Controls) Apply(child);
        }
    }

    sealed partial class MainWindow {
        bool updating;
        async void CheckVersion(bool automatic) {
            if(updating || (automatic && BootStore.Admin)) return;
            updating=true;
            try {
                string file=await Updater.Check();
                if(IsDisposed) return;
                if(file!=null) Ui.TextReport(T.UpdateReady+"\r\n\r\n"+file,T.Settings);
                else if(!automatic) MessageBox.Show(this,T.CurrentVersion,"RAMScope");
            } catch(Exception ex) {if(!IsDisposed && !automatic) Ui.Error(ex);}
            finally {updating=false;}
        }
        internal Form Options() {
            var f=new Form();
            Ui.Init(f,T.Settings,670,402,true);
            Ui.Label(f,T.Settings,22,12,610,42,16,true);
            Func<string,int,bool,CheckBox> option=(caption,y,value)=>Ui.Place(f,new CheckBox{Text=caption,Checked=value},26,y,620,36);
            var dark=option(T.DarkMode,68,Preferences.Dark);
            var alerts=option(T.NotifyErrors,111,Preferences.Alerts);
            var automatic=option(T.AutoUpdate,154,Preferences.Automatic);
            Ui.Label(f,BootStore.Admin?T.NormalUser:
                T.UpdateInfo,24,201,620,90,10,false,Ui.Dim);
            var check=Ui.Btn(f,T.CheckNow,25,336,222,()=>{f.Close();CheckVersion(false);});
            check.Enabled=!updating && !BootStore.Admin;
            Ui.Btn(f,T.SaveOptions,331,336,153,()=>{
                Preferences.Write(Preferences.FileName,dark.Checked,alerts.Checked,automatic.Checked);
                Appearance.Palette();Appearance.Apply(this);ToolNames();
                if(scan!=null) RenderData(true);
                f.Close();
            },true);
            f.CancelButton=Ui.Btn(f,T.Cancel,495,336,148,()=>f.Close());
            f.ResumeLayout(true);return f;
        }
    }
}
