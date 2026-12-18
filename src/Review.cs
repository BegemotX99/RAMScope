using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace RamScope {
    sealed class Review:Form {
        readonly State before,after;
        readonly Record undo;
        readonly Button confirm,cancel;
        readonly CheckBox hardware,key;
        bool changed,saving;
        public static int Open(ulong[] pages) {
            var old=new BootStore().Read();
            State next=null;
            Record last=null;
            string reason="";
            if(pages==null) {
                last=History.Latest(old);
                if(last==null) reason=T.NoHistory;
                else if(!old.Same(last.After)) reason=T.ExternalChange;
                else next=last.Before;
            } else {
                BootStore.CheckOverrides();
                next=old.Merge(pages,PhysicalMap.Read());
            }
            using(var f=new Review(old,next,last,reason)) {
                f.ShowDialog();
                return f.changed?10:0;
            }
        }
        public Review(State old, State next, Record last,string reason) {
            before=old; after=next; undo=last;
            bool reverse=last!=null,view=next==null;
            Ui.Init(this,T.BootTitle,778,567,true);
            Ui.Label(this,view?T.CurrentPageList:reverse?T.UndoQuestion:T.ExcludeQuestion,20,13,735,43,16,true);
            Ui.Label(this,view?reason:reverse?T.UndoExplanation:
                T.AddCount+next.Pages.Except(old.Pages).Count()+T.SharedSetting,21,60,730,43,10,false,Ui.Dim);
            string preview=T.Current+old.Display;
            if(!view) {
                var diff=reverse?old.Pages.Except(next.Pages):next.Pages.Except(old.Pages);
                preview+="\r\n\r\n"+(reverse?T.Remove:T.Add)+"    "+Num.List(diff)+T.After+next.Display;
            }
            if(view) preview+="\r\n\r\n"+PhysicalMap.Pfa().Invoke();
            if(!view && !reverse && old.Pages.Length>0 && old.Allow!=false)
                preview=T.AffectsAll+preview;
            var box=Ui.Place(this,new TextBox{Multiline=true,ReadOnly=true,BackColor=Color.White,Font=Ui.Font(10,false,true),BorderStyle=BorderStyle.FixedSingle,
                ScrollBars=ScrollBars.Vertical,Text=preview},24,111,730,207);
            box.Select(0,0);
            Ui.Label(this,view?T.SavedCaution:
                (reverse?T.UndoWarning:T.Temporary)+
                T.BootRisk,
                21,325,735,65,10,true,Ui.Orange);
            hardware=Ui.Place(this,new CheckBox{Text=reverse?T.UndoCheck:T.AddressCheck},26,396,726,32);
            key=Ui.Place(this,new CheckBox{Text=T.BackupCheck},26,433,728,36);
            hardware.CheckedChanged+=(s,e)=>UpdateConfirm(); key.CheckedChanged+=(s,e)=>UpdateConfirm();
            confirm=Ui.Btn(this,reverse?T.Restore:T.Exclude,347,500,226,()=>Save(),true);
            cancel=Ui.Btn(this,view?T.Close:T.Cancel,585,500,169,()=>Close());
            CancelButton=cancel; ActiveControl=cancel;
            confirm.Enabled=false;
            confirm.Visible=hardware.Visible=key.Visible=!view;
            if(view) Ui.Label(this,T.BackupFolder+History.Root,20,400,728,75,10,false,Ui.Dim);
            FormClosing+=(s,e)=>{if(saving) e.Cancel=true;};
            ResumeLayout(true);
        }
        void UpdateConfirm() { confirm.Enabled=!saving && after!=null && hardware.Checked && key.Checked; }
        async void Save() {
            if(saving || after==null || !hardware.Checked || !key.Checked) return;
            saving=true; UseWaitCursor=true; cancel.Enabled=confirm.Enabled=hardware.Enabled=key.Enabled=false;
            try {
                var folder=await Task.Run(()=>History.Commit(before,after,undo));
                changed=true;
                MessageBox.Show(this,T.Confirmed+folder,
                    T.Saved,MessageBoxButtons.OK,MessageBoxIcon.Information);
            } catch(Exception e) { Ui.Error(e); }
            finally { saving=false; Close(); }
        }
    }
}
