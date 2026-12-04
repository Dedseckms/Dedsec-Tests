using System;
using System.Windows.Forms;
namespace Dedsec.Legacy;
internal static class Program
{
    [STAThread]private static void Main(string[] args)
    {
        if(args.Length==3&&args[0]=="--gpu-worker"){try{var value=Gpu.Run(double.Parse(args[1],System.Globalization.CultureInfo.InvariantCulture));System.IO.File.WriteAllText(args[2],Store.Json(value));}catch(Exception error){System.IO.File.WriteAllText(args[2],Store.Json(Measure.Missing("gpu_compute",error.GetType().Name+" 0x"+error.HResult.ToString("X8")+": "+error.Message)));}return;}
        if(args.Length==2&&args[0]=="--self-test"){try{var report=new LocalReport{System=Machine.Read()};report.Measurements.Add(Tests.Cpu(false,System.Threading.CancellationToken.None,.2).GetAwaiter().GetResult());report.Measurements.Add(Tests.Cpu(true,System.Threading.CancellationToken.None,.2).GetAwaiter().GetResult());report.Measurements.Add(Tests.MemoryCopy(System.Threading.CancellationToken.None,.2));report.Measurements.Add(Tests.MemoryCheck(System.Threading.CancellationToken.None));report.Measurements.Add(Tests.Gpu(System.Threading.CancellationToken.None,.5).GetAwaiter().GetResult());report.Measurements.AddRange(Tests.Disk(System.IO.Path.GetTempPath(),System.Threading.CancellationToken.None));report.Completed=report.Measurements.TrueForAll(m=>m.Status=="ok");System.IO.File.WriteAllText(args[1],Store.Json(report));Environment.ExitCode=report.Completed?0:1;}catch(Exception error){System.IO.File.WriteAllText(args[1],error.ToString());Environment.ExitCode=1;}return;}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new MainForm(args.Length==1&&args[0]=="--capture"));
    }
}
