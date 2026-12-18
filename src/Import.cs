using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RamScope {
    // Text only. Never navigate a report, execute its commands or interpret arbitrary hex as a fault.
    static class Import {
        static Regex Rx(string pattern) {
            return new Regex(pattern,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromSeconds(2));
        }
        static readonly Regex Data=Rx(@"\[Data Error\]\s*Test:\s*(?<test>\d{1,3}),\s*(?:CPU:\s*\d+,\s*)?(?:Address|Addr):\s*(?:0x)?(?<addr>[0-9a-f]{1,16})(?:/[a-z0-9_./-]+)?\s*,\s*Expected:\s*(?:0x)?(?<exp>[0-9a-f]{1,16})\s*,\s*Actual:\s*(?:0x)?(?<got>[0-9a-f]{1,16})\b");
        static readonly Regex List=Rx(@"(?m)^[ \t]*bcdedit(?:\.exe)?[ \t]+/set[ \t]+(?:\{badmemory\}|""\{badmemory\}"")[ \t]+badmemorylist[ \t]+(?<numbers>0x[0-9a-f]{1,16}(?:[ \t]+0x[0-9a-f]{1,16})*)[ \t]*\r?$");
        static readonly Regex Single=Rx(@"^(0x[0-9a-f]{1,16})(?:\.\.(0x[0-9a-f]{1,16}))?$");
        public static List<Finding> Input(string text,bool pfn) {
            if (text.Length>65536) throw new FormatException("Слишком длинный список.");
            var list=new List<Finding>();
            foreach(string word in Regex.Split(text.Trim(),@"[\s,;]+")) {
                var m=Single.Match(word);
                if(!m.Success || (!pfn && m.Groups[2].Success)) throw new FormatException("Укажите значения в формате 0x… через пробел. Диапазоны допустимы только в режиме PFN.");
                ulong a=Num.Parse(m.Groups[1].Value),b=m.Groups[2].Success?Num.Parse(m.Groups[2].Value):a;
                if (a>b || (pfn ? b : b>>12)>Num.MaxPfn || a==0 || b-a>255 || list.Count+(int)(b-a)+1>256)
                    throw new FormatException("Проверьте границы. Допускается до 256 значений без нулевого адреса.");
                for(ulong n=a;n<=b;n++) list.Add(new Finding{Origin=pfn?"Bad Pages":"Ввод",When="Вручную",
                    Pfn=pfn?n:n>>12,Address=pfn?(ulong?)null:n, Listing=true,Imprecise=a!=b,
                    Note=a!=b?"Диапазон Memtest86+ может включать исправные страницы.":pfn?"Номер страницы из теста.":"Физический адрес из теста."});
            }
            return list.GroupBy(x=>pfn?x.Pfn:x.Address).Select(x=>x.OrderByDescending(i=>i.Imprecise).First()).ToList();
        }
        public static List<Finding> FileData(string file,out string fingerprint) {
            using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)) {
                if (stream.Length>16*1024*1024) throw new FormatException("Размер отчёта превышает 16 МиБ.");
                using(var sha=SHA256.Create()) fingerprint=BitConverter.ToString(sha.ComputeHash(stream));
                stream.Position=0;
                using(var reader=new StreamReader(stream,Encoding.UTF8,true)) {
                    var items=Parse(reader.ReadToEnd());
                    foreach(var item in items) item.When=Path.GetFileName(file)+" • "+item.When;
                    return items;
                }
            }
        }
        public static List<Finding> Parse(string text) {
            if(text.Length>16*1024*1024) throw new FormatException("Слишком большой отчёт.");
            text=text.Replace("\r\n","\n").Replace('\r','\n');
            if(text.IndexOf('<')>=0) {
                text=Rx(@"(?s)<!--.*?-->|<(script|style)\b[^>]*>.*?</\1\s*>").Replace(text," ");
                if(Rx(@"<(?:script|style)\b|<!--").IsMatch(text)) throw new FormatException("Незакрытый фрагмент HTML. Проверьте исходный файл.");
                text=Rx(@"</?(?:tr|li|p|br|div|pre|code|td)\b[^>]*>").Replace(text,"\n");
                text=WebUtility.HtmlDecode(Rx(@"<[^>]{1,8192}>").Replace(text," "));
            }
            text=text.Replace('\u00a0',' ');
            var list=new List<Finding>();
            var trusted=new HashSet<ulong>();
            int matched=0;
            bool ambiguous=false;
            foreach(Match m in Data.Matches(text)) {
                if(list.Count>=20000) throw new FormatException("Более 20 000 результатов. Разделите журнал.");
                int t=int.Parse(m.Groups["test"].Value);
                matched++;
                if(!SafeTest(t)) ambiguous=true;
                ulong addr,exp,got;
                if(!Num.Try(m.Groups["addr"].Value,out addr,true) || !Num.Try(m.Groups["exp"].Value,out exp,true) ||
                    !Num.Try(m.Groups["got"].Value,out got,true) || exp==got) {ambiguous=true;continue;}
                bool ok=SafeTest(t) && addr>=0x100000 && (addr>>12)<=Num.MaxPfn;
                if(ok) trusted.Add(addr>>12); else ambiguous=true;
                list.Add(new Finding{Origin="MemTest86",When="Ошибка "+(list.Count+1),Address=addr,Pfn=ok?(ulong?)(addr>>12):null,
                    Note="Тест "+t+" • "+Num.Hex(exp)+" ≠ "+Num.Hex(got)+(ok?"":" • Без точной локализации, только отчёт.")});
            }
            if(Rx(@"\[Data Error\]").Matches(text).Count!=matched) ambiguous=true;
            foreach(Match m in List.Matches(text)) {
                var pages=Input(m.Groups["numbers"].Value,true);
                if (list.Count+pages.Count>20500) throw new FormatException("Слишком длинный список PFN.");
                foreach(var entry in pages) {
                    entry.Origin="MemTest86 PFN"; entry.When="Список";
                    entry.Note="PFN из badmemorylist в отчёте. Возможна неполная выборка ошибок.";
                    if(ambiguous && !trusted.Contains(entry.Pfn.Value)) {
                        entry.Note="Только отчёт. PFN "+Num.Hex(entry.Pfn.Value)+" не подтверждён точным тестом.";
                        entry.Pfn=null;
                    }
                    list.Add(entry);
                }
            }
            if (list.Count==0) {
                var pages=Rx(@"(?im)^\s*Bad pages(?:\s*\([^\r\n]*\))?\s*:?\s*(?:-{2,}\s*)?(?<pages>0x[0-9a-f]+(?:\.\.0x[0-9a-f]+)?(?:[\s,]+0x[0-9a-f]+(?:\.\.0x[0-9a-f]+)?)*)\s*$").Match(text);
                if(pages.Success && !ambiguous) {
                    var entries=Input(pages.Groups["pages"].Value,true);
                    foreach(var item in entries) item.When="Список";
                    return entries;
                }
                throw new FormatException("Поддерживаемые строки не найдены. Нужен отчёт с [Data Error], badmemorylist или Bad Pages. Это не доказывает отсутствие ошибок.");
            }
            return list;
        }
        static bool SafeTest(int n) { return (n>=1 && n<=5) || (n>=7 && n<=12); }
    }
}
