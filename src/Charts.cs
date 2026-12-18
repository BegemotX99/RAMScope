using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace RamScope {
    sealed class ActivityChart:Control {
        readonly KeyValuePair<DateTime,int[]>[] data;
        public ActivityChart(SortedDictionary<DateTime,int[]> days) {
            DoubleBuffered=true; data=days.ToArray();
            BackColor=Appearance.Surface;
        }
        protected override void OnPaint(PaintEventArgs e) {
            if(data.Length==0 || Width<120 || Height<90) return;
            var g=e.Graphics;
            int x=62,h=Height-60,w=Width-x-24,top=20;
            int scale=Math.Max(4,((data.Max(d=>d.Value.Sum())+3)/4)*4);
            using(var tick=new SolidBrush(Ui.Dim))
            using(var regular=new SolidBrush(Ui.Accent))
            using(var critical=new SolidBrush(Ui.Orange))
            using(var line=new Pen(Ui.Rule)) {
                for(int j=0;j<=4;j++) {
                    int y=top+h-j*h/4;
                    g.DrawLine(line,x,y,x+w,y);
                    string t=(scale*j/4).ToString();
                    g.DrawString(t,Font,tick,x-g.MeasureString(t,Font).Width-6,y-Font.Height/2);
                }
                float dx=(float)w/data.Length;
                for(int i=0;i<data.Length;i++) {
                    var row=data[i];
                    float left=x+i*dx;
                    float bar=Math.Max(1,Math.Min(44,dx*0.8f)),y=top+h;
                    for(int part=0;part<2;part++) {
                        if(row.Value[part]==0) continue;
                        float height=Math.Max(1,h*(float)row.Value[part]/scale);
                        y-=height;
                        g.FillRectangle(part==0?regular:critical,left+(dx-bar)/2,y,bar,height);
                    }
                    int spacing=(int)Math.Ceiling(76/dx);
                    if(i%spacing==0 && left+46<Width) g.DrawString(row.Key.ToString("dd.MM"),Font,tick,left,top+h+9);
                }
            }
        }
    }

    sealed class PageChart:Control {
        const int Columns=32,Rows=10,Cells=Columns*Rows;
        readonly Scan scan;
        readonly Page[] pages;
        readonly Action<string> status;
        readonly Color[] colors;
        public ulong First {get;private set;}
        public ulong Last {get;private set;}
        readonly int[] levels=new int[Cells];
        readonly int[] counts=new int[Cells];
        public PageChart(Scan data,Action<string> changed) {
            DoubleBuffered=true;Cursor=Cursors.Hand;
            scan=data;status=changed;pages=data.Group();
            colors=new[]{Ui.Rule,Preferences.Dark?Color.FromArgb(33,128,119):Color.FromArgb(118,205,189),
                Color.FromArgb(99,147,228),Color.FromArgb(245,180,63),Color.FromArgb(212,65,70)};
            ResetView();
        }
        public static int Level(Page p) {return p.Items.Any(x=>x.Fatal)?4:p.Count>1?3:2;}
        public ulong Step=>Math.Max(1UL,(Last-First+Cells-1)/Cells);
        public void ResetView() {
            First=0;
            Last=Math.Max(scan.Map.Runs.Select(r=>(r.Item2+4095)>>12).DefaultIfEmpty(1UL).Max(),
                pages.Select(p=>p.Id+1).DefaultIfEmpty(1UL).Max());
            UpdateView();
        }
        public bool Zoom(int cell) {
            if(cell<0||cell>=Cells||Step==1) return false;
            ulong start=First+(ulong)cell*Step;
            if(start>=Last) return false;
            Last=Math.Min(Last,start+Step);First=start;
            UpdateView();return true;
        }
        string Range(ulong first,ulong last) {return "PFN "+Num.Hex(first)+" – "+Num.Hex(last-1);}
        void UpdateView() {
            Array.Clear(counts,0,Cells);
            Array.Clear(levels,0,Cells);
            for(int i=0;i<Cells;i++) {
                ulong a=First+(ulong)i*Step,b=Math.Min(Last,a+Step);
                if(a>=Last) break;
                if(scan.Map.Fault==null && scan.Map.Runs.Any(r=>r.Item1<(b<<12) && r.Item2>(a<<12))) levels[i]=1;
            }
            foreach(var p in pages) if(p.Id>=First && p.Id<Last) {
                int i=(int)((p.Id-First)/Step);
                counts[i]++;levels[i]=Math.Max(levels[i],Level(p));
            }
            Overview();Invalidate();
        }
        void Overview() {status(Range(First,Last)+"     •     "+Step.ToString("N0")+T.PerCell+"     •     "+T.PageCount+"    "+counts.Sum());}
        int Cell(Point p) {return p.Y*Rows/Math.Max(1,Height)*Columns+p.X*Columns/Math.Max(1,Width);}
        protected override void OnMouseClick(MouseEventArgs e) {
            if(e.Button==MouseButtons.Right) ResetView();
            else if(!Zoom(Cell(e.Location))) OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) {Overview();}
        protected override void OnMouseMove(MouseEventArgs e) {
            int i=Cell(e.Location);if(i<0||i>=Cells) return;
            ulong a=First+(ulong)i*Step;
            if(a>=Last) {Overview();return;}
            status(Range(a,Math.Min(Last,a+Step))+"     •     "+T.PageCount+"    "+counts[i]+"     •     "+Legend()[levels[i]]);
        }
        public static string[] Legend() {return new[]{T.Gap,"RAM",T.Reported,T.Repeated,T.Critical};}
        public Color ColorAt(int n) {return colors[n];}
        protected override void OnPaint(PaintEventArgs e) {
            for(int i=0;i<Cells && First+(ulong)i*Step<Last;i++) {
                int x=i%Columns,y=i/Columns;
                var rect=Rectangle.FromLTRB(x*Width/Columns+2,y*Height/Rows+2,(x+1)*Width/Columns-2,(y+1)*Height/Rows-2);
                using(var brush=new SolidBrush(colors[levels[i]])) e.Graphics.FillRectangle(brush,rect);
                if(counts[i]>0) TextRenderer.DrawText(e.Graphics,counts[i]>99?"+":counts[i].ToString(),Font,rect,
                    levels[i]==4?Color.White:Color.FromArgb(12,30,48),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
            }
        }
    }
    static partial class Ui {
        public static Form Chart(Scan s,bool map) {
            var f=new Form();
            string title=map?T.MapTool:T.Graph;
            Init(f,title,940,582);
            f.MinimumSize=new Size(830,500);
            Label(f,title,19,9,500,44,16,true);
            if(map) {
                Label(f,s.Map.Fault??T.MapHelp,21,54,896,49,10,false,s.Map.Fault==null?Dim:Orange,Wide);
                var details=Label(f,"",20,459,898,45,11,true,Ink,Low|AnchorStyles.Right);
                var chart=Place(f,new PageChart(s,value=>details.Text=value),22,146,896,310,Fill);
                var labels=PageChart.Legend();
                for(int i=0;i<5;i++) {
                    Place(f,new Panel{BackColor=chart.ColorAt(i)},23+159*i,112,14,14);
                    Label(f,labels[i],42+159*i,103,140,32,9.2f);
                }
                Btn(f,T.ResetZoom,22,520,185,chart.ResetView,false,Low);
            } else {
                var days=Tracking.Days(s);
                Label(f,T.DailyHint,20,50,900,34,10,false,Dim,Wide);
                Label(f,T.NonFatal+"    "+days.Values.Sum(x=>x[0]),21,86,325,32,10,true,Accent);
                Label(f,T.Critical+"    "+days.Values.Sum(x=>x[1]),355,86,395,32,10,true,Orange);
                Place(f,new ActivityChart(days),22,127,896,236,Wide);
                string rows=string.Join("\r\n",days.Reverse().Select(d=>d.Key.ToString("yyyy-MM-dd")+"         "+T.Records+"   "+d.Value.Sum()+"         "+T.Critical+"   "+d.Value[1]));
                Place(f,new TextBox{Text=rows,Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,
                    Font=Font(10,false,true),BackColor=Appearance.Surface,ScrollBars=ScrollBars.Vertical},22,380,896,120,Fill);
                Label(f,s.Error??(s.Skipped>0?T.ParseCount+s.Skipped:T.ZeroDays),21,511,684,54,9.5f,false,s.Error!=null||s.Skipped>0?Orange:Dim,Low|AnchorStyles.Right);
            }
            f.CancelButton=Btn(f,T.Close,754,520,162,()=>f.Close(),false,End);
            f.ResumeLayout(true);return f;
        }
    }
}
