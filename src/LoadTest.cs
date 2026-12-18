using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RamScope {
    static class LoadTest {
        [StructLayout(LayoutKind.Sequential)]
        struct Status {
            public uint Length,Load;
            public ulong Total,Available,Commit,FreeCommit,Virtual,FreeVirtual,Extended;
        }
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool GlobalMemoryStatusEx(ref Status status);
        public static int Limit(ulong available) {
            return available<576?0:(int)Math.Min(4096UL,Math.Min(available/2,available-512));
        }
        static int Budget() {
            var st=new Status{Length=(uint)Marshal.SizeOf(typeof(Status))};
            return GlobalMemoryStatusEx(ref st)?Limit(Math.Min(st.Available,st.FreeCommit)>>20):0;
        }
        const int Words=262144;
        static uint Value(int pattern,int index,uint seed) {
            switch(pattern) {
                case 0: return 0;
                case 1: return uint.MaxValue;
                case 2: return (index&1)==0?0xaaaaaaaa:0x55555555;
                case 3: return (index&1)==0?0x55555555:0xaaaaaaaa;
                default:
                    uint v=unchecked((uint)index*0x9e3779b9U+seed);
                    v=unchecked((v^(v>>16))*0x85ebca6bU);
                    return pattern==4?v:~v;
            }
        }
        // One MiB per block. A mismatch identifies only an offset in this program's buffers.
        public static string Run(int mib,int passes,CancellationToken stop,Action<int> progress,Action<uint[][]> beforeRead=null) {
            if(mib<1||mib>4096||passes<1||passes>20) throw new ArgumentOutOfRangeException();
            var chunks=new uint[mib][];
            int step=0,percent=0;
            for(int cycle=0;cycle<passes;cycle++)
            for(int pattern=0;pattern<6;pattern++)
            for(int read=0;read<2;read++)
            for(int i=0;i<mib;i++) {
                stop.ThrowIfCancellationRequested();
                if(i==0 && read==1) beforeRead?.Invoke(chunks);
                if(chunks[i]==null) {
                    if(i%32==0 && Budget()<Math.Min(32,mib-i)) throw new InvalidOperationException(T.LowMemory);
                    chunks[i]=new uint[Words];
                }
                uint[] block=chunks[i];
                uint seed=0x512311U+(uint)cycle;
                int offset=i*Words;
                if(read==0) {
                    for(int j=0;j<Words;j++) block[j]=Value(pattern,offset+j,seed);
                } else {
                    for(int j=0;j<Words;j++) {
                        uint expected=Value(pattern,offset+j,seed),actual=block[j];
                        if(actual!=expected) return T.Mismatch+Num.Hex((ulong)(offset+j)*4)+
                            "    "+Num.Hex(expected)+" → "+Num.Hex(actual)+"\r\n"+T.NoBufferPfn;
                    }
                }
                int next=++step*100/(mib*12*passes);
                if(next!=percent) {percent=next;progress(percent);}
            }
            return T.LoadOk;
        }

        // A random single cycle, one pointer per cache line. Dependent loads prevent parallel lookups.
        public static double Latency(int mib,CancellationToken stop,Action<int> progress) {
            if(mib<1 || mib>512) throw new ArgumentOutOfRangeException();
            int n=mib*Words/16;
            var links=new int[n*16];
            var random=new Random(723);
            for(int i=1;i<n;i++) {
                if((i&8191)==0) stop.ThrowIfCancellationRequested();
                int p=random.Next(i)*16;
                links[i*16]=links[p]; links[p]=i*16;
            }
            var samples=new double[3];
            int cursor=0;
            for(int pass=0;pass<=samples.Length;pass++) {
                var time=Stopwatch.StartNew();
                for(int i=0;i<n;i+=8192) {
                    stop.ThrowIfCancellationRequested();
                    for(int j=0;j<8192;j++) cursor=links[cursor];
                }
                time.Stop();
                if(cursor!=0) throw new InvalidOperationException(T.NoBufferPfn);
                if(pass>0) samples[pass-1]=time.ElapsedTicks*1e9/Stopwatch.Frequency/n;
                progress(25*(pass+1));
            }
            Array.Sort(samples);
            return samples[1];
        }

        public static Form Dialog() {
            var f=new Form();
            Ui.Init(f,T.Stress,680,440,true);
            Ui.Label(f,T.LoadHeading,20,10,640,38,15,true);
            Ui.Label(f,T.LoadWarning,22,52,635,60,10,false,Ui.Orange);
            Ui.Label(f,T.LoadSize,22,117,145,28);
            var size=Ui.Place(f,new NumericUpDown{Minimum=64,Maximum=4096,Value=256,Increment=64},175,117,105,30);
            Ui.Label(f,T.Passes,322,117,130,28);
            var passes=Ui.Place(f,new NumericUpDown{Minimum=1,Maximum=20,Value=1},468,117,102,30);
            var bar=Ui.Place(f,new ProgressBar(),25,165,630,14);
            var info=Ui.Label(f,T.NoBufferPfn,22,190,638,74,10,true);
            Ui.Label(f,T.LatencyInfo,22,266,640,74,10,false,Ui.Dim);
            CancellationTokenSource source=null;
            Button run=null,delay=null,cancel=null;
            Func<bool,Task> start=async latency=>{
                if(source!=null) return;
                int amount=latency?128:(int)size.Value,count=(int)passes.Value;
                if(amount>Budget()) {info.Text=T.LowMemory+Budget();return;}
                run.Enabled=delay.Enabled=size.Enabled=passes.Enabled=false;
                source=new CancellationTokenSource();
                var token=source.Token;
                var current=source;
                info.Text=latency?T.Latency+"…":T.Stress+"…";
                cancel.Text=T.StopTask; bar.Value=0;
                var progress=new Progress<int>(v=>{if(source==current&&!f.IsDisposed) bar.Value=v;});
                Action<int> tick=((IProgress<int>)progress).Report;
                try {
                    string result=await Task.Run(()=>latency?
                        T.Latency+"    "+Latency(128,token,tick).ToString("F1")+" ns    /    128 MiB":
                        Run(amount,count,token,tick));
                    if(!f.IsDisposed) { info.Text=result; bar.Value=100; }
                } catch(OperationCanceledException) { info.Text=T.Stopped; }
                catch(Exception ex) { info.Text=ex.Message; }
                finally {
                    source.Dispose();source=null;
                    run.Enabled=delay.Enabled=size.Enabled=passes.Enabled=true;
                    cancel.Text=T.Close;
                }
            };
            run=Ui.Btn(f,T.StartTest,24,372,218,async ()=>await start(false),true);
            delay=Ui.Btn(f,T.Latency,252,372,222,async ()=>await start(true));
            cancel=Ui.Btn(f,T.Close,484,372,170,()=>{if(source!=null)source.Cancel();else f.Close();});
            f.CancelButton=cancel;
            f.FormClosing+=(o,e)=>{if(source!=null) {source.Cancel();e.Cancel=true;}};
            f.ResumeLayout(true);
            return f;
        }
    }
}
