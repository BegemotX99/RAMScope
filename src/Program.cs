using System;
using System.Linq;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("RamScope")]
[assembly: AssemblyProduct("RamScope")]
[assembly: AssemblyDescription("WHEA and MemTest86 memory page report for Windows")]
[assembly: AssemblyInformationalVersion("1.3.0")]
[assembly: AssemblyVersion("1.3.0.0")]

namespace RamScope {
    static class Program {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
        static extern bool SetDllDirectory(string dir);
        [STAThread] static int Main(string[] args) {
            SetDllDirectory("");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException+=(s,e)=>Ui.Error(e.Exception);
            try {
                args=Language.Initialize(args);
                Preferences.Read(Preferences.FileName);
                Appearance.Palette();
                if (args.Length==0) { Application.Run(new MainWindow()); return 0; }
                if (!BootStore.Admin) throw new UnauthorizedAccessException(T.UseMain);
                if(args.Length==1 && args[0]=="--verify") {
                    Ui.TextReport(Tracking.Verify(),T.VerifyTitle);
                    return 0;
                }
                if(args.Length==1 && args[0]=="--manage") return Review.Open(null);
                if(args.Length>=2 && args.Length<=65 && args[0]=="--review") {
                    if(args.Skip(1).Any(x=>!x.StartsWith("0x",StringComparison.OrdinalIgnoreCase)))
                        throw new ArgumentException(T.HexRequired);
                    ulong[] list=args.Skip(1).Select(Num.Parse).Distinct().ToArray();
                    return Review.Open(list);
                }
                throw new ArgumentException(T.NoArguments);
            } catch(Exception e) { Ui.Error(e); return 2; }
        }
    }
}
