using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace RamScope {
    enum LanguageMode { Auto, English, Russian }

    static class Language {
        [DllImport("kernel32.dll")]
        static extern ushort GetUserDefaultUILanguage();

        public static LanguageMode Mode { get; private set; }
        public static bool Russian { get; private set; }
        public static string Code => Russian ? "ru" : "en";
        public static string ButtonText => Mode==LanguageMode.Auto
            ? T.AutoShort+" · "+Code.ToUpperInvariant()+"   ▾"
            : (Russian?"Русский":"English")+"   ▾";

        internal static string WindowsLanguage() {
            // The display language can differ from Windows' region and numeric formats.
            try {
                return CultureInfo.GetCultureInfo(GetUserDefaultUILanguage()).TwoLetterISOLanguageName;
            } catch(CultureNotFoundException) {
                return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            }
        }
        internal static void Select(LanguageMode mode,string windowsLanguage) {
            Mode=mode;
            Russian=mode==LanguageMode.Russian || (mode==LanguageMode.Auto &&
                (string.Equals(windowsLanguage,"ru",StringComparison.OrdinalIgnoreCase) ||
                 (windowsLanguage??"").StartsWith("ru-",StringComparison.OrdinalIgnoreCase)));
        }
        public static string PreferencePath {
            get {
                string root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return string.IsNullOrWhiteSpace(root) ? null : Path.Combine(root,"RAMScope","language.txt");
            }
        }
        internal static LanguageMode ReadPreference(string path) {
            try {
                if(string.IsNullOrEmpty(path) || !File.Exists(path)) return LanguageMode.Auto;
                using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)) {
                    if(file.Length>32) return LanguageMode.Auto;
                    using(var reader=new StreamReader(file,Encoding.UTF8,true)) {
                        string token=reader.ReadToEnd().Trim().ToLowerInvariant();
                        if(token=="ru") return LanguageMode.Russian;
                        if(token=="en") return LanguageMode.English;
                    }
                }
            } catch(IOException) {} catch(UnauthorizedAccessException) {} catch(System.Security.SecurityException) {}
            return LanguageMode.Auto;
        }
        internal static bool SavePreference(LanguageMode mode,string path) {
            if(string.IsNullOrWhiteSpace(path)) return false;
            string temp=null;
            try {
                var dir=Path.GetDirectoryName(path);
                Directory.CreateDirectory(dir);
                string candidate=Path.Combine(dir,Path.GetRandomFileName());
                using(var file=new FileStream(candidate,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var writer=new StreamWriter(file,new UTF8Encoding(false))) {
                    temp=candidate;
                    writer.Write(mode==LanguageMode.Auto?"auto":mode==LanguageMode.Russian?"ru":"en");
                }
                if(File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
                temp=null;
                return true;
            } catch(IOException) {} catch(UnauthorizedAccessException) {} catch(System.Security.SecurityException) {}
            finally {
                if(temp!=null && File.Exists(temp)) {
                    try { File.Delete(temp); } catch(IOException) {} catch(UnauthorizedAccessException) {}
                }
            }
            return false;
        }

        // Carry the resolved language across UAC even if another administrator approves the request.
        // Neither a helper launch nor reading the default creates or edits the preference file.
        public static string ReviewArguments(ulong[] pages) {
            return "--lang="+Code+" "+(pages==null?"--manage":"--review "+Num.List(pages));
        }
        public static string[] Initialize(string[] args) {
            if(args.Length>0 && args[0].StartsWith("--lang=",StringComparison.Ordinal)) {
                if(args.Length<2 || (args[1]!="--manage" && args[1]!="--review" && args[1]!="--verify") ||
                    (args[0]!="--lang=ru" && args[0]!="--lang=en"))
                    throw new ArgumentException(T.LanguageInvalid);
                Select(args[0]=="--lang=ru"?LanguageMode.Russian:LanguageMode.English,null);
                var rest=new string[args.Length-1];
                Array.Copy(args,1,rest,0,rest.Length);
                return rest;
            }
            Select(ReadPreference(PreferencePath),WindowsLanguage());
            return args;
        }
    }
}
