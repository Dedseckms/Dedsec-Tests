using System;
using System.Collections.Generic;
using System.Linq;
namespace Dedsec.Tests;
public static class TemperaturePolicy
{
    public static bool HardwareGroup(string group)=>group=="Cpu"||group.StartsWith("Gpu",StringComparison.Ordinal)||group=="Storage";
    public static bool IsMarginName(string name){string normalized=new(name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());return normalized.Contains("distance")&&normalized.Contains("tjmax")||normalized.Contains("thermalmargin");}
    public static bool IsLimitName(string name)
    {
        string normalized=new(name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        return normalized.Contains("tjmax")&&!normalized.Contains("distance")||new[]{"threshold","warningtemperature","criticaltemperature","temperaturelimit","triptemperature"}.Any(normalized.Contains);
    }
    public static bool Eligible(SensorRow sensor)=>sensor.Type=="Temperature"&&sensor.Unit=="°C"&&float.IsFinite(sensor.Value)&&HardwareGroup(sensor.Group)&&!IsLimitName(sensor.Name)&&!IsMarginName(sensor.Name);
    public static List<SensorRow> Readings(IEnumerable<SensorRow> sensors)=>sensors.Where(Eligible).ToList();
}
