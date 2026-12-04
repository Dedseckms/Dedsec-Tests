using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;
namespace Dedsec.Legacy;
internal static class Tests
{
    private static readonly byte[] Data=Make();
    private static readonly byte[] Golden={0x4c,0x50,0x4b,0x06,0x7e,0xe5,0x63,0x97,0xa2,0x2a,0x33,0x52,0x7c,0x9a,0x6e,0x29,0xd9,0xb2,0x20,0x8b,0xdb,0x1b,0x09,0x59,0x4b,0x4d,0x14,0x6e,0x0d,0x17,0x78,0x69};
    private static byte[] Make(){var data=new byte[1048576];uint seed=0xDED;for(int i=0;i<data.Length;i++){seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;data[i]=(byte)seed;}return data;}
    public static async Task<Measure> Cpu(bool multi,CancellationToken token,double seconds=5)
    {
        int workers=multi?Environment.ProcessorCount:1;long total=0;var clock=Stopwatch.StartNew();await Task.WhenAll(Enumerable.Range(0,workers).Select(_=>Task.Run(()=>{using(var hash=SHA256.Create()){long count=0;while(clock.Elapsed.TotalSeconds<seconds){token.ThrowIfCancellationRequested();if(!hash.ComputeHash(Data).SequenceEqual(Golden))throw new InvalidDataException("CPU SHA-256: неверный результат");count++;}Interlocked.Add(ref total,count);}},token)));return Measure.Result(multi?"cpu_multi":"cpu_single",total/clock.Elapsed.TotalSeconds,"MiB/s",clock.Elapsed.TotalSeconds,"Legacy .NET Framework SHA256; fixed 1 MiB seeded blocks; every hash verified; workers="+workers);
    }
    public static Measure MemoryCopy(CancellationToken token,double seconds=4)
    {
        if(Native.Memory().Available<256UL*1048576)return Measure.Missing("ram_copy","Нужно 256 MiB свободной RAM");var a=new byte[64*1048576];var b=new byte[a.Length];new Random(0xDED).NextBytes(a);Buffer.BlockCopy(a,0,b,0,a.Length);long passes=0;var clock=Stopwatch.StartNew();while(clock.Elapsed.TotalSeconds<seconds){token.ThrowIfCancellationRequested();Buffer.BlockCopy(a,0,b,0,a.Length);passes++;}if(!a.SequenceEqual(b))throw new InvalidDataException("RAM: копия не совпала");return Measure.Result("ram_copy",passes*64/clock.Elapsed.TotalSeconds,"MiB/s",clock.Elapsed.TotalSeconds,"64 MiB verified memory copy; cache effects included");
    }
    public static Measure MemoryCheck(CancellationToken token)
    {
        int mib=(int)Math.Min(128,Native.Memory().Available/4/1048576);if(mib<16)return Measure.Missing("ram_errors","Нужно 16 MiB доступной RAM");var data=new uint[mib*1048576/4];long errors=0;var clock=Stopwatch.StartNew();foreach(uint pattern in new uint[]{0,uint.MaxValue,0xaaaaaaaa,0x55555555}){for(int i=0;i<data.Length;i++){if((i&65535)==0)token.ThrowIfCancellationRequested();data[i]=pattern^(uint)i;}for(int i=0;i<data.Length;i++){if((i&65535)==0)token.ThrowIfCancellationRequested();if(data[i]!=(pattern^(uint)i))errors++;}}var result=Measure.Result("ram_errors",errors,"errors",clock.Elapsed.TotalSeconds,mib+" MiB; four address-dependent patterns; only allocated process memory");if(errors>0)result.Status="failed";return result;
    }
    public static async Task<Measure> Gpu(CancellationToken token,double seconds=5)
    {
        string file=Path.Combine(Store.Root,"gpu-"+Guid.NewGuid().ToString("N")+".json");Directory.CreateDirectory(Store.Root);using(var p=Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,$"--gpu-worker {seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)} \"{file}\""){UseShellExecute=false,CreateNoWindow=true})!)
        {
            Dedsec.Tests.ChildJob.Add(p);try{var wait=Stopwatch.StartNew();await Task.Run(()=>{while(!p.WaitForExit(50)){token.ThrowIfCancellationRequested();if(wait.Elapsed.TotalSeconds>seconds+25)throw new TimeoutException("GPU worker: таймаут");}},token);if(p.ExitCode!=0||!File.Exists(file))return Measure.Missing("gpu_compute","GPU worker не вернул результат; код "+p.ExitCode);return new JavaScriptSerializer().Deserialize<Measure>(File.ReadAllText(file));}
            finally{try{if(!p.HasExited)p.Kill();}catch{}try{File.Delete(file);}catch{}}
        }
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]private static extern bool WriteFile(SafeFileHandle h,IntPtr data,uint size,out uint written,IntPtr offset);
    [DllImport("kernel32.dll",SetLastError=true)]private static extern bool ReadFile(SafeFileHandle h,IntPtr data,uint size,out uint read,IntPtr offset);
    [DllImport("kernel32.dll",SetLastError=true)]private static extern bool SetFilePointerEx(SafeFileHandle h,long distance,out long position,uint method);
    [DllImport("kernel32.dll",SetLastError=true)]private static extern bool FlushFileBuffers(SafeFileHandle h);
    public static unsafe List<Measure> Disk(string folder,CancellationToken token)
    {
        var drive=new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder)));if(!drive.IsReady||drive.AvailableFreeSpace<1073741824||drive.DriveType!=DriveType.Fixed&&drive.DriveType!=DriveType.Removable)throw new IOException("Нужен локальный том с 1 GiB свободного места");string area=Path.Combine(folder,"DedsecLegacy-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(area);string file=Path.Combine(area,"test.tmp");IntPtr allocation=Marshal.AllocHGlobal(1048576+4096);IntPtr aligned=new IntPtr((allocation.ToInt64()+4095)&~4095L);Marshal.Copy(Data,0,aligned,Data.Length);var check=new byte[Data.Length];
        try{using(var h=CreateFile(file,0xc0000000,0,IntPtr.Zero,1,0xa4000000,IntPtr.Zero)){if(h.IsInvalid)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());var clock=Stopwatch.StartNew();for(int i=0;i<256;i++){token.ThrowIfCancellationRequested();if(!WriteFile(h,aligned,1048576,out uint done,IntPtr.Zero)||done!=1048576)throw new IOException("Ошибка записи");}if(!FlushFileBuffers(h))throw new IOException("Ошибка сброса");double write=clock.Elapsed.TotalSeconds;if(!SetFilePointerEx(h,0,out _,0))throw new IOException("Ошибка seek");clock.Restart();for(int i=0;i<256;i++){token.ThrowIfCancellationRequested();if(!ReadFile(h,aligned,1048576,out uint done,IntPtr.Zero)||done!=1048576)throw new IOException("Ошибка чтения");Marshal.Copy(aligned,check,0,check.Length);if(!check.SequenceEqual(Data))throw new InvalidDataException("Данные диска не совпали");}double read=clock.Elapsed.TotalSeconds;var random=new Random(0xDED);clock.Restart();for(int i=0;i<128;i++){token.ThrowIfCancellationRequested();if(!SetFilePointerEx(h,random.Next(256*256)*4096L,out _,0)||!ReadFile(h,aligned,4096,out uint done,IntPtr.Zero)||done!=4096)throw new IOException("Ошибка случайного чтения");}return new List<Measure>{Measure.Result("disk_write",256/write,"MiB/s",write,"256 MiB; unbuffered write-through"),Measure.Result("disk_read",256/read,"MiB/s",read,"256 MiB; unbuffered; all bytes verified"),Measure.Result("disk_latency",clock.Elapsed.TotalMilliseconds/128,"ms",clock.Elapsed.TotalSeconds,"128 seeded random 4 KiB reads")};}}
        finally{Marshal.FreeHGlobal(allocation);try{File.Delete(file);Directory.Delete(area);}catch{}}
    }
}
