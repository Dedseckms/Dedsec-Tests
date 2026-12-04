using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
namespace Dedsec.Tests;
public sealed class GpuVerificationException(string message):Exception(message);
public sealed class GpuTimingException(string message):Exception(message);
public static class GpuReliability
{
    public static void WaitForQuery(Func<bool> available,CancellationToken token,TimeSpan timeout)
    {
        var clock=Stopwatch.StartNew();while(true){token.ThrowIfCancellationRequested();if(available())return;if(clock.Elapsed>=timeout)throw new GpuTimingException("Драйвер не вернул данные GPU-таймера за отведённое время. Результат не рассчитан.");token.WaitHandle.WaitOne(1);}
    }
    public static int NextBatch(int previous,double seconds)
    {if(!double.IsFinite(seconds)||seconds<=0)throw new GpuTimingException("Некорректная длительность GPU-пакета.");return (int)Math.Clamp(Math.Round(previous*.05/seconds),1,Math.Min(4096,previous*2));}
    public static Measurement Failure(Exception error,int adapter)
    {
        string status=error is GpuVerificationException?"failed":"skipped";var details=new List<string>{$"GPU adapter #{adapter}; {error.GetType().Name}; HRESULT 0x{error.HResult:X8}"};for(Exception? item=error;item!=null&&details.Count<10;item=item.InnerException)details.Add(item.Message);
        return new("gpu_compute",0,"Miter/s",status,string.Join("\n",details),0);
    }
}
public static class BenchmarkMonitoring
{
    // A CPU benchmark can occupy the ThreadPool. Temperature acquisition must not queue behind it.
    public static Task<T> Read<T>(Func<T> read)=>Task.Factory.StartNew(read,CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
    public static string? StopReason(IReadOnlyList<SensorRow> sensors,bool temperaturesWereAvailable,int limit)
    {
        var hottest=sensors.Where(TemperaturePolicy.Eligible).MaxBy(s=>s.Value);
        if(hottest==null&&temperaturesWereAvailable)return "Доступные ранее температурные датчики перестали отвечать.";
        return hottest!=null&&hottest.Value>=limit?$"Температурный лимит: {hottest.Device} / {hottest.Name} — {hottest.Value:F1} °C, установленный предел {limit} °C.":null;
    }
}
