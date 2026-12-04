using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Management;
namespace Dedsec.Legacy;
internal static class Diagnostic
{
    public static List<Finding> Read()
    {
        var list=new List<Finding>();var memory=Native.Memory();list.Add(new Finding{Title="Оперативная память",Evidence=$"Занято {memory.Load}%, доступно {Native.Size(memory.Available)}",Warning=memory.Load>=90,Next="Проверь процессы и файл подкачки; занятость RAM не является проверкой её целостности."});foreach(var drive in DriveInfo.GetDrives())try{if(drive.IsReady&&drive.DriveType==DriveType.Fixed)list.Add(new Finding{Title="Свободное место · "+drive.Name,Evidence=Native.Size((ulong)drive.AvailableFreeSpace)+" из "+Native.Size((ulong)drive.TotalSize),Warning=drive.AvailableFreeSpace/(double)drive.TotalSize<.1,Next="Не удаляй системные файлы вслепую. Проверка не меняет том."});}catch{}
        try{using(var search=new ManagementObjectSearcher("SELECT Name,ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))using(var rows=search.Get())foreach(ManagementObject row in rows)using(row)list.Add(new Finding{Title="Устройство требует внимания",Evidence=Convert.ToString(row["Name"])+"; код "+Convert.ToString(row["ConfigManagerErrorCode"]),Warning=true,Next="Проверь Диспетчер устройств и драйвер от производителя; код не доказывает аппаратную поломку."});}catch(Exception error){list.Add(new Finding{Title="PnP недоступен",Evidence=error.Message,Next="Проверку нельзя считать пройденной."});}
        foreach(string log in new[]{"System","Application"})try{var clock=Stopwatch.StartNew();using(var reader=new EventLogReader(new EventLogQuery(log,PathType.LogName,"*[System[(Level=1 or Level=2) and TimeCreated[timediff(@SystemTime)<=604800000]]]"){ReverseDirection=true})){int count=0;while(count<60&&clock.Elapsed.TotalSeconds<5){using(var record=reader.ReadEvent(TimeSpan.FromMilliseconds(300))){if(record==null)break;count++;string next=record.Id==41?"Нештатное выключение не указывает причину: сопоставь с BugCheck, питанием, температурой и временем сбоя.":record.ProviderName?.IndexOf("WHEA",StringComparison.OrdinalIgnoreCase)>=0?"WHEA сообщает аппаратный симптом. Сохрани данные, проверь повторяемость и параметры оборудования.":"Сопоставь источник, код, время и полный текст. Одинаковый Event ID у разных источников означает разное.";string message;try{message=record.FormatDescription()??"Нет описания";}catch{message="Описание провайдера недоступно";}list.Add(new Finding{Title=log+" · "+record.ProviderName+" · Event "+record.Id,Evidence=record.TimeCreated+"\n"+message.Substring(0,Math.Min(1200,message.Length)),Warning=true,Next=next});}}}}catch(Exception error){list.Add(new Finding{Title="Журнал "+log+" недоступен",Evidence=error.Message,Next="Нужны права на чтение; это не подтверждает отсутствие ошибок."});}return list;
    }
}
