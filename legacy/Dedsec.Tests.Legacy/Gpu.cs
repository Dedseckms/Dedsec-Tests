using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using SharpDX;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using Buffer=SharpDX.Direct3D11.Buffer;
using Device=SharpDX.Direct3D11.Device;
using MapFlags=SharpDX.Direct3D11.MapFlags;
namespace Dedsec.Legacy;
internal static class Gpu
{
    public static Measure Run(double seconds)
    {
        using(var factory=new Factory1())using(var adapter=factory.GetAdapter1(0))
        {
            if((adapter.Description1.Flags&AdapterFlags.Software)!=0)return Measure.Missing("gpu_compute","Программный адаптер не участвует");
            using(var device=new Device(adapter,DeviceCreationFlags.None,FeatureLevel.Level_11_0))using(var context=device.ImmediateContext)
            using(var stream=typeof(Gpu).Assembly.GetManifestResourceStream("compute.cso")!)
            {
                byte[] code=new byte[stream.Length];stream.Read(code,0,code.Length);
                using(var shader=new ComputeShader(device,code))using(var output=new Buffer(device,new BufferDescription(262144,ResourceUsage.Default,BindFlags.UnorderedAccess,CpuAccessFlags.None,ResourceOptionFlags.BufferStructured,4)))
                using(var uav=new UnorderedAccessView(device,output))using(var staging=new Buffer(device,new BufferDescription(262144,ResourceUsage.Staging,BindFlags.None,CpuAccessFlags.Read,ResourceOptionFlags.None,0)))
                using(var disjoint=new Query(device,new QueryDescription{Type=QueryType.TimestampDisjoint}))using(var start=new Query(device,new QueryDescription{Type=QueryType.Timestamp}))using(var end=new Query(device,new QueryDescription{Type=QueryType.Timestamp}))
                {
                    context.ComputeShader.Set(shader);context.ComputeShader.SetUnorderedAccessView(0,uav);
                    double Batch(int count){context.Begin(disjoint);context.End(start);for(int i=0;i<count;i++)context.Dispatch(1024,1,1);context.End(end);context.End(disjoint);context.Flush();var clock=Stopwatch.StartNew();bool Get<T>(Query query,out T data)where T:struct{while(!context.GetData(query,AsynchronousFlags.DoNotFlush,out data)){device.DeviceRemovedReason.CheckError();if(clock.Elapsed.TotalSeconds>8)throw new TimeoutException("GPU-таймер недоступен");System.Threading.Thread.Sleep(1);}return true;}Get(disjoint,out QueryDataTimestampDisjoint timing);Get(start,out long a);Get(end,out long b);if(timing.Disjoint)return 0;if(timing.Frequency<=0||b<=a)throw new InvalidOperationException("Некорректный GPU-таймер");return (b-a)/(double)timing.Frequency;}
                    int batch=16,bad=0;while(Batch(batch)==0)if(++bad>8)throw new InvalidOperationException("Частота GPU нестабильна");var sample=Stopwatch.StartNew();long passes=0;double elapsed=0;while(sample.Elapsed.TotalSeconds<seconds){double time=Batch(batch);if(time==0){if(++bad>8)throw new InvalidOperationException("GPU timing disjoint");continue;}elapsed+=time;passes+=batch;batch=(int)Math.Max(1,Math.Min(Math.Min(4096,batch*2),Math.Round(batch*.05/time)));}if(passes==0)throw new InvalidOperationException("Нет измеренных интервалов");context.ComputeShader.SetUnorderedAccessView(0,null);context.CopyResource(output,staging);var mapped=context.MapSubresource(staging,0,MapMode.Read,MapFlags.None);try{var values=new int[65536];Marshal.Copy(mapped.DataPointer,values,0,values.Length);for(uint i=0;i<65536;i++){uint expected=i+1;for(int j=0;j<256;j++){expected^=expected<<13;expected^=expected>>17;expected^=expected<<5;}if(unchecked((uint)values[i])!=expected)return new Measure{Metric="gpu_compute",Status="failed",Detail="Неверный результат GPU lane "+i};}}finally{context.UnmapSubresource(staging,0);}return Measure.Result("gpu_compute",passes*65536d*256/elapsed/1e6,"Miter/s",elapsed,adapter.Description1.Description+"; D3D11 FL11; GPU timestamps; verified output; legacy suite");
                }
            }
        }
    }
}
