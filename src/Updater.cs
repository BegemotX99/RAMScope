using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace RamScope {
    static class Updater {
        const string Repo="BegemotX99/RAMScope";
        const string Latest="https://api.github.com/repos/"+Repo+"/releases/latest";
        const int ExeLimit=16*1024*1024;
        public sealed class Asset {
            public string name {get;set;}
            public string browser_download_url {get;set;}
            public string digest {get;set;}
            public int size {get;set;}
        }
        public sealed class Release {
            public string tag_name {get;set;}
            public bool? draft {get;set;}
            public bool? prerelease {get;set;}
            public Asset[] assets {get;set;}
            public Asset File(string name) {return assets.Single(a=>a.name==name);}
        }
        static Exception Invalid() {return new InvalidDataException(T.BadUpdate);}
        public static Release Parse(string json,Version current) {
            var parser=new JavaScriptSerializer{MaxJsonLength=524288,RecursionLimit=24};
            Release r=parser.Deserialize<Release>(json);
            Version v;
            if(r==null || r.draft!=false || r.prerelease!=false ||
                !Regex.IsMatch(r.tag_name??"", @"\Av[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z") ||
                !Version.TryParse(r.tag_name.Substring(1),out v) || "v"+v!=r.tag_name) throw Invalid();
            if(v<=new Version(current.Major,current.Minor,current.Build)) return null;
            foreach(string name in new[]{"RAMScope.exe","SHA256SUMS.txt"}) {
                if(r.assets==null || r.assets.Count(x=>x!=null&&x.name==name)!=1 || r.assets.Any(x=>x==null)) throw Invalid();
                var a=r.File(name);
                if(a.browser_download_url!="https://github.com/"+Repo+"/releases/download/"+r.tag_name+"/"+name ||
                    !Regex.IsMatch(a.digest??"",@"\Asha256:[0-9a-f]{64}\z") || a.size<=0 || a.size>(name=="RAMScope.exe"?ExeLimit:32768)) throw Invalid();
            }
            return r;
        }
        public static bool Redirect(Uri target) {
            return target!=null && target.IsAbsoluteUri && target.Scheme=="https" && target.IsDefaultPort &&
                string.IsNullOrEmpty(target.UserInfo) && target.Host=="release-assets.githubusercontent.com";
        }
        static async Task<byte[]> Fetch(HttpClient client,string url,int limit,CancellationToken token) {
            var address=new Uri(url);
            for(int redirects=0;redirects<=1;redirects++) {
                using(var response=await client.GetAsync(address,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false)) {
                    if((int)response.StatusCode>=300 && (int)response.StatusCode<400) {
                        address=response.Headers.Location;
                        if(!Redirect(address)) throw Invalid();
                        continue;
                    }
                    response.EnsureSuccessStatusCode();
                    if(response.Content.Headers.ContentLength>limit) throw Invalid();
                    using(var stream=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using(var cancel=token.Register(()=>stream.Dispose()))
                    using(var buffer=new MemoryStream()) {
                        int n;
                        var block=new byte[16384];
                        while((n=await stream.ReadAsync(block,0,block.Length,token).ConfigureAwait(false))>0) {
                            if(buffer.Length+n>limit) throw Invalid();
                            buffer.Write(block,0,n);
                        }
                        return buffer.ToArray();
                    }
                }
            }
            throw Invalid();
        }
        static string Digest(byte[] data) {
            using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();
        }
        public static void Verify(Release r,byte[] exe,byte[] sums) {
            var x=r.File("RAMScope.exe");var y=r.File("SHA256SUMS.txt");
            string digest=Digest(exe);
            var lines=Encoding.ASCII.GetString(sums).Split('\n').Select(t=>t.TrimEnd('\r')).Where(t=>t.EndsWith("  RAMScope.exe",StringComparison.Ordinal)).ToArray();
            if(x.size!=exe.Length || y.size!=sums.Length || x.digest!="sha256:"+digest || y.digest!="sha256:"+Digest(sums)
                || lines.Length!=1 || lines[0]!=digest+"  RAMScope.exe") throw Invalid();
        }
        public static string Stage(Release r,byte[] exe,byte[] sums,string root) {
            Verify(r,exe,sums);
            var dir=Path.Combine(root,r.tag_name);
            Directory.CreateDirectory(dir);
            var dest=Path.Combine(dir,"RAMScope.exe");
            if(File.Exists(dest)) {
                if(new FileInfo(dest).Length!=exe.Length || Digest(File.ReadAllBytes(dest))!=Digest(exe)) throw Invalid();
                return dest;
            }
            string temp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
            using(var w=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) w.Write(exe,0,exe.Length);
            try {
                var name=AssemblyName.GetAssemblyName(temp);
                if(name.Name!="RamScope" || "v"+name.Version.ToString(3)!=r.tag_name || name.Version.Revision!=0 ||
                    name.ProcessorArchitecture!=ProcessorArchitecture.Amd64 || Digest(File.ReadAllBytes(temp))!=Digest(exe)) throw Invalid();
                File.Move(temp,dest);
                return dest;
            } finally {if(File.Exists(temp)) File.Delete(temp);}
        }
        // Portable updates stay side-by-side. Never run downloaded bytes or write to the elevated helper.
        public static async Task<string> Check() {
            if(BootStore.Admin || Language.PreferencePath==null) throw new InvalidOperationException(T.NormalUser);
            using(var timer=new CancellationTokenSource(TimeSpan.FromSeconds(35)))
            using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false})) {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("RAMScope/1.3");
                var json=await Fetch(client,Latest,524288,timer.Token).ConfigureAwait(false);
                var r=Parse(Encoding.UTF8.GetString(json),Assembly.GetExecutingAssembly().GetName().Version);
                if(r==null) return null;
                var sums=await Fetch(client,r.File("SHA256SUMS.txt").browser_download_url,32768,timer.Token).ConfigureAwait(false);
                var exe=await Fetch(client,r.File("RAMScope.exe").browser_download_url,ExeLimit,timer.Token).ConfigureAwait(false);
                return Stage(r,exe,sums,Path.Combine(Path.GetDirectoryName(Language.PreferencePath),"Updates"));
            }
        }
    }
}
