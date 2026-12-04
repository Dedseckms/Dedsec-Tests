using Dedsec.Tests;
internal static class BenchmarkChecks
{
    internal static void Run(Action<bool,string> check)
    {
        int polls=0;GpuReliability.WaitForQuery(()=>++polls==4,CancellationToken.None,TimeSpan.FromSeconds(1));check(polls==4,"GPU query waits through not-ready responses instead of falsely failing the benchmark");
        try{GpuReliability.WaitForQuery(()=>false,CancellationToken.None,TimeSpan.FromMilliseconds(5));throw new Exception("Missing timer accepted");}catch(GpuTimingException error){check(GpuReliability.Failure(error,0).Status=="skipped","Unavailable GPU timing produces no fabricated score or computation-failure claim");}
        using(var cancel=new CancellationTokenSource()){cancel.Cancel();try{GpuReliability.WaitForQuery(()=>true,cancel.Token,TimeSpan.FromSeconds(1));throw new Exception("Cancellation ignored");}catch(OperationCanceledException){check(true,"GPU query polling honours cancellation before reading another result");}}
        check(GpuReliability.Failure(new GpuVerificationException("mismatch"),0).Status=="failed"&&GpuReliability.Failure(new TimeoutException("timeout"),0).Status=="skipped","Actual GPU output mismatch remains fatal while timeout is explicitly unavailable");
        check(GpuReliability.NextBatch(16,.000001)==32&&GpuReliability.NextBatch(4096,1)==205,"GPU batch growth is bounded during frequency changes");
        var hot=new SensorRow("CPU","CPU Package","Temperature",98,"°C","Cpu");check(BenchmarkMonitoring.StopReason(new[]{hot},true,90)!.Contains("CPU Package"),"Real CPU overheating stops the run and identifies the exact sensor");
        var reference=Telemetry.MapSensor("Board","AUXTIN",LibreHardwareMonitor.Hardware.HardwareType.SuperIO,LibreHardwareMonitor.Hardware.SensorType.Temperature,5,90);
        var threshold=Telemetry.MapSensor("CPU","Core TjMax",LibreHardwareMonitor.Hardware.HardwareType.Cpu,LibreHardwareMonitor.Hardware.SensorType.Temperature,3,100);
        var margin=Telemetry.MapSensor("CPU","DistanceToTjMax",LibreHardwareMonitor.Hardware.HardwareType.Cpu,LibreHardwareMonitor.Hardware.SensorType.Temperature,7,90);
        var percent=new SensorRow("CPU","CPU Total","Load",90,"%","Cpu");
        var healthy=new SensorRow("CPU","CPU Package","Temperature",50,"°C","Cpu");var sensors=new[]{reference,threshold,margin,percent,healthy};check(reference.Type=="ReferenceTemperature"&&threshold.Type=="TemperatureLimit"&&margin.Type=="TemperatureDelta"&&BenchmarkMonitoring.StopReason(sensors,true,90)==null,"AUX, TjMax, thermal margins and 90 percent load never become false overheat stops");
        check(BenchmarkMonitoring.StopReason(new[]{reference},true,90)!=null&&BenchmarkMonitoring.StopReason(new[]{reference},false,90)==null,"Loss of a previously available protection sensor still stops the run; reference-only monitoring is never advertised as protection");
        var report=new Report{StopReason="private-stop",LastPhase="private-phase",RunTrace=new(){"private-log"}};string publicJson=System.Text.Json.JsonSerializer.Serialize(report.PublicPayload(),Json.Options);check(!publicJson.Contains("private-"),"Stop reason and diagnostic run journal are local and excluded from publication");
    }
    internal static void Scheduling()
    {
        ThreadPool.GetMinThreads(out int min,out int minIo);ThreadPool.GetMaxThreads(out int max,out int maxIo);using var occupied=new ManualResetEventSlim();using var release=new ManualResetEventSlim();
        try{if(!ThreadPool.SetMinThreads(1,minIo)||!ThreadPool.SetMaxThreads(1,maxIo))throw new Exception("Cannot isolate pool");ThreadPool.QueueUserWorkItem(_=>{occupied.Set();release.Wait();});if(!occupied.Wait(2000))throw new Exception("Pool fixture did not start");var read=BenchmarkMonitoring.Read(()=>Thread.CurrentThread.IsThreadPoolThread);if(!read.Wait(2000)||read.Result)throw new Exception("Monitoring queued behind the benchmark");Console.WriteLine("PASS Production monitoring reader completes on an independent thread while ThreadPool is fully occupied");}
        finally{release.Set();ThreadPool.SetMaxThreads(max,maxIo);ThreadPool.SetMinThreads(min,minIo);}
    }
}
