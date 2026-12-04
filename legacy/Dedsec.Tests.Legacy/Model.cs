using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
namespace Dedsec.Legacy;
public sealed class Measure
{
    public string Metric{get;set;}="";public double Value{get;set;}public string Unit{get;set;}="";public string Status{get;set;}="ok";public string Detail{get;set;}="";public double Seconds{get;set;}
    public static Measure Result(string metric,double value,string unit,double seconds,string detail)=>new Measure{Metric=metric,Value=value,Unit=unit,Seconds=seconds,Detail=detail};
    public static Measure Missing(string metric,string detail)=>new Measure{Metric=metric,Status="skipped",Detail=detail};
}
public sealed class Finding{public string Title{get;set;}="";public string Evidence{get;set;}="";public string Next{get;set;}="";public bool Warning{get;set;}}
public sealed class Machine
{
    public string Cpu{get;set;}="Не получен";public int Threads{get;set;}public string Gpu{get;set;}="Не получена";public string Windows{get;set;}="";public string Architecture{get;set;}="";public ulong Ram{get;set;}public List<string> Disks{get;set;}=new List<string>();
    public static Machine Read()
    {
        var m=new Machine{Threads=Environment.ProcessorCount,Architecture=Environment.Is64BitOperatingSystem?"x64":"x86",Ram=Native.Memory().Total};m.Cpu=Query("Win32_Processor","Name").FirstOrDefault()??m.Cpu;m.Gpu=string.Join(" / ",Query("Win32_VideoController","Name"));m.Windows=string.Join(" ",Query("Win32_OperatingSystem","Caption,Version"));m.Disks=Query("Win32_DiskDrive","Model,Size");return m;
    }
    private static List<string> Query(string type,string columns)
    {
        var result=new List<string>();try{using(var query=new ManagementObjectSearcher("SELECT "+columns+" FROM "+type)){query.Options.Timeout=TimeSpan.FromSeconds(5);using(var rows=query.Get())foreach(ManagementObject row in rows)using(row)result.Add(string.Join(" · ",columns.Split(',').Select(c=>c=="Size"&&ulong.TryParse(Convert.ToString(row[c]),out ulong size)?Native.Size(size):Convert.ToString(row[c]))));}}catch{}return result;
    }
}
public sealed class LocalReport
{
    public string SuiteVersion{get;set;}="dedsec-legacy-v1";public string AppVersion{get;set;}="0.1.0-legacy-preview";public DateTime CreatedUtc{get;set;}=DateTime.UtcNow;public Machine? System{get;set;}public List<Measure> Measurements{get;set;}=new List<Measure>();public List<Finding> Findings{get;set;}=new List<Finding>();public bool Completed{get;set;}public string StopReason{get;set;}="";public List<string> Trace{get;set;}=new List<string>();
}
internal static class Store
{
    public static string Root=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DedsecTests.Legacy");
    public static string Json(object value)=>new JavaScriptSerializer{MaxJsonLength=2_000_000}.Serialize(value);
    public static void Save(LocalReport report){Directory.CreateDirectory(Path.Combine(Root,"reports"));File.WriteAllText(Path.Combine(Root,"reports",report.CreatedUtc.ToString("yyyyMMdd-HHmmss-ffff")+".json"),Json(report));}
}
internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]internal sealed class MemoryInfo{public uint Length=(uint)Marshal.SizeOf(typeof(MemoryInfo));public uint Load;public ulong Total,Available,PageTotal,PageAvailable,VirtualTotal,VirtualAvailable,Extended;}
    [DllImport("kernel32.dll",SetLastError=true)]private static extern bool GlobalMemoryStatusEx([In,Out]MemoryInfo info);
    [DllImport("kernel32.dll",SetLastError=true)]private static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    public static MemoryInfo Memory(){var info=new MemoryInfo();if(!GlobalMemoryStatusEx(info))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());return info;}
    private static long? oldIdle,oldTotal;
    public static double? Cpu(){if(!GetSystemTimes(out long idle,out long kernel,out long user))return null;long total=kernel+user;double? result=oldTotal.HasValue&&total>oldTotal.Value?Math.Max(0,Math.Min(100,100d*(1-(idle-oldIdle!.Value)/(double)(total-oldTotal.Value)))):(double?)null;oldIdle=idle;oldTotal=total;return result;}
    public static string Size(ulong bytes)=>bytes>=1073741824?$"{bytes/1073741824d:F1} GiB":$"{bytes/1048576d:F0} MiB";
}
