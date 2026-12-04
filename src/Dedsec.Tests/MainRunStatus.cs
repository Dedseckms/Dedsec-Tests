using System;
using System.Linq;
using System.Threading.Tasks;
namespace Dedsec.Tests;
public partial class MainWindow
{
    private string? runStopReason;private bool processPolling;private DateTime lastProcessRead;
    private void StopRun(string reason)
    {
        if(run==null||run.IsCancellationRequested)return;runStopReason=$"{phase}: {reason}";
        if(report!=null){report.StopReason=runStopReason;TraceRun(report,"Остановка: "+runStopReason);}Activity.Text=runStopReason;run.Cancel();
    }
    private static void TraceRun(Report report,string text)
    {if(report.RunTrace.Count<100)report.RunTrace.Add(DateTimeOffset.Now.ToString("O")+" · "+text);}
    private static bool Checkpoint(Report report)
    {try{SaveReport(report);return true;}catch(Exception error){TraceRun(report,"Ошибка сохранения локального отчёта: "+error.Message);return false;}}
    private async Task PollProcesses()
    {
        if(processPolling||(DateTime.UtcNow-lastProcessRead).TotalSeconds<5)return;processPolling=true;
        try{processes=await Task.Run(telemetry.Processes);lastProcessRead=DateTime.UtcNow;if(liveGrid!=null&&current=="processes")LiveTable.Refresh(liveGrid,processRows,processes,p=>p.Pid.ToString());}
        catch{/* Process enumeration is optional and cannot stall temperature acquisition. */}
        finally{processPolling=false;}
    }
}
