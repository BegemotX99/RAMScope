using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace RamScope {
    static class Num {
        public const ulong MaxPfn = (1UL << 40) - 1;
        public static string Hex(ulong value) { return "0x" + value.ToString("X"); }
        public static string List(IEnumerable<ulong> pages) { return string.Join(" ", pages.Select(Hex)); }
        public static bool Try(string text, out ulong value, bool forceHex = false) {
            value = 0;
            if (string.IsNullOrWhiteSpace(text) || text.IndexOf('\0')>=0) return false;
            text = text.Trim();
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) {
                text = text.Substring(2);
                forceHex = true;
            }
            return (!forceHex || text.Length <= 16) && ulong.TryParse(text,
                forceHex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }
        public static ulong Parse(string text) {
            ulong value;
            if (!Try(text, out value)) throw new FormatException(T.InvalidNumber);
            return value;
        }
    }

    sealed class PhysicalMap {
        [DllImport("advapi32.dll", CharSet=CharSet.Unicode)]
        static extern int RegQueryValueEx(SafeRegistryHandle key, string name, IntPtr reserved, out uint type, [Out] byte[] data, ref uint size);
        [DllImport("kernel32.dll", SetLastError=true)]
        static extern uint GetSystemFirmwareTable(uint provider, uint id, [Out] byte[] data, uint size);
        [DllImport("kernel32.dll", SetLastError=true)]
        static extern bool GetPhysicallyInstalledSystemMemory(out ulong kb);
        public readonly List<Tuple<ulong,ulong>> Runs = new List<Tuple<ulong,ulong>>();
        public Func<string> FaultText;
        public string Fault => FaultText?.Invoke();
        public bool Contains(ulong pfn) {
            if (Fault != null || pfn > Num.MaxPfn || pfn < 0x100 || Environment.SystemPageSize != 4096) return false;
            ulong start = pfn << 12;
            return Runs.Any(r=>r.Item1 <= start && start + 4096 <= r.Item2);
        }
        public ulong RequiredMask {
            get {
                ulong top = Runs.Count > 0 ? Runs.Max(r=>r.Item2) - 1 : 0xFFFFFFFFFFFFUL;
                for (int shift=1; shift<64; shift*=2) top |= top >> shift;
                return top & ~4095UL;
            }
        }
        public static PhysicalMap Read() {
            try {
                using(var key=Registry.LocalMachine.OpenSubKey(@"HARDWARE\RESOURCEMAP\System Resources\Physical Memory")) {
                    uint size=0, type;
                    if (key==null || RegQueryValueEx(key.Handle,".Translated",IntPtr.Zero,out type,null,ref size)!=0 ||
                        type!=8 || size<36 || size>1048576) return new PhysicalMap{FaultText=()=>T.RangesMissing};
                    var bytes = new byte[size];
                    if (RegQueryValueEx(key.Handle,".Translated",IntPtr.Zero,out type,bytes,ref size)!=0 ||
                        type!=8 || size!=bytes.Length) return new PhysicalMap{FaultText=()=>T.MapReadFailed};
                    return Decode(bytes);
                }
            } catch(FormatException) { return new PhysicalMap{FaultText=()=>T.MapFormat}; }
            catch(Exception e) { string detail=e.Message; return new PhysicalMap{FaultText=()=>detail}; }
        }
        // x64 CM_RESOURCE_LIST. Descriptors are packed on four-byte boundaries.
        public static PhysicalMap Decode(byte[] b) {
            var fail=new FormatException(T.MapFormat);
            var result=new PhysicalMap();
            if (b.Length<20 || BitConverter.ToUInt32(b,0)!=1) throw fail;
            uint count=BitConverter.ToUInt32(b,16);
            if (count==0 || count>50000 || b.Length!=20L+count*20L) throw fail;
            for (int i=20; i<b.Length; i+=20) {
                int shift=0;
                if (b[i]==7) {
                    switch (BitConverter.ToUInt16(b,i+2) & 0xE00) {
                        case 0x200: shift=8; break;
                        case 0x400: shift=16; break;
                        case 0x800: shift=32; break;
                        default: throw fail;
                    }
                } else if (b[i]!=3) throw fail;
                ulong start=BitConverter.ToUInt64(b,i+4);
                ulong len=(ulong)BitConverter.ToUInt32(b,i+12) << shift;
                if (len==0 || start>=(1UL<<52) || len>(1UL<<52)-start) throw fail;
                result.Runs.Add(Tuple.Create(start,start+len));
            }
            ulong previous=0;
            foreach(var run in result.Runs.OrderBy(x=>x.Item1)) {
                if(run.Item1<previous) throw fail;
                previous=run.Item2;
            }
            return result;
        }
        // SMBIOS describes the reported capabilities of firmware, not the state of the memory controller.
        public static Func<string> Hardware() {
            ulong kb;
            bool known=GetPhysicallyInstalledSystemMemory(out kb);
            var ecc = new List<byte>();
            int sticks=0;
            try {
                const uint provider = 0x52534D42; // RSMB
                uint n=GetSystemFirmwareTable(provider,0,null,0);
                if (n>8 && n<=1048576) {
                    var data=new byte[n];
                    if (GetSystemFirmwareTable(provider,0,data,n)==n) {
                        for (int i=8; i+4<=n && data[i]!=127; ) {
                            int len=data[i+1];
                            if (len<4 || i+len>n) break;
                            if (data[i]==16 && len>=7 && data[i+5]==3) ecc.Add(data[i+6]);
                            if (data[i]==17 && len>=14 && BitConverter.ToUInt16(data,i+12)!=0) sticks++;
                            i+=len;
                            while (i+1<n && (data[i]!=0 || data[i+1]!=0)) i++;
                            i+=2;
                        }
                    }
                }
            } catch { ecc.Clear(); }
            bool hasEcc=ecc.Count>0 && ecc.All(x=>x==5||x==6);
            bool noEcc=ecc.Count>0 && ecc.All(x=>x==3);
            return ()=>{
                string memory=known ? (kb/1048576.0).ToString("0.##")+T.GiB : T.UnknownSize;
                string mode=hasEcc?"ECC":noEcc?T.NonEcc:T.UnknownEcc;
                return memory+(sticks>0?"    /    "+sticks+" DIMM":"")+"    /    "+mode+T.Smbios;
            };
        }
        public static Func<string> Pfa() {
            try {
                using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\WHEA")) {
                    var raw=key==null ? null : key.GetValue("BadPages");
                    if (raw==null) return ()=>T.NoPfa;
                    var b=raw as byte[];
                    if (b==null || b.Length%8!=0 || b.Length>65536) return ()=>T.PfaFormat;
                    string pages=Num.List(Enumerable.Range(0,b.Length/8).Select(i=>BitConverter.ToUInt64(b,i*8)));
                    return ()=>T.PfaList+pages;
                }
            } catch(Exception e) { string detail=e.Message; return ()=>T.PfaUnavailable+detail; }
        }
    }
}
