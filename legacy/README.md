# Dedsec Tests Legacy · 0.1.0 Preview

Отдельный проект для **Windows 7 SP1 + .NET Framework 4.8**, x86/x64. Это экспериментальная сборка: запуск, восемь проверок и GPU проверяются на Windows 11 через CLR Framework; **сама Windows 7 ещё не проверена**.

[Скачать Legacy Preview](https://github.com/Dedseckms/Dedsec-Tests/releases/tag/legacy-v0.1.0)

![Legacy на реальном проверочном ПК Windows 11](../docs/screenshots/legacy.png)

Есть CPU single/multi SHA-256, GPU Direct3D 11 FL11 compute с GPU timestamps и проверкой результата, RAM, временный дисковый тест, автотест, отмена, мониторинг CPU/RAM, PnP/системные события и локальный JSON. Шейдер SM5 предварительно скомпилирован, поэтому отдельный runtime-компилятор шейдеров не нужен. Дополнительные драйверы не устанавливаются.

**Первая Legacy имеет ограничения:** нет достоверных CPU/GPU температур и автоматической температурной защиты, управления разделами/EFI, публикации и автообновления. Методика `dedsec-legacy-v1` отделена от рейтинга основной версии. Короткие тесты выполняются после предупреждения и подтверждения пользователя. Подробнее — [README-RU.txt](README-RU.txt).

Setup включает официальный offline .NET Framework 4.8 (проверяются SHA-256 и подпись Microsoft); при отсутствии компонента запрашивает разрешение и UAC. Portable требует установленного .NET Framework 4.8. Основной Dedsec Tests и Legacy устанавливаются рядом с отдельными AppId, именами EXE и папками данных.

## Сборка

```powershell
./legacy/Build.ps1 -Dotnet dotnet -Iscc 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

Используются .NET SDK, reference assemblies net48 и SharpDX 4.2.0 (MIT, архивированный upstream). Необходимые компоненты CLR берутся из установленного Framework; self-contained .NET 10 не используется. Каждый архитектурный вариант принудительно пересобирается и проверяется по PE-заголовку.

Шейдер: `fxc /T cs_5_0 /E main /O3 /Fo compute.cso compute.hlsl`. `compute.cso` включён в исходники и EXE. Источники и лицензии SharpDX сохранены в пакетах; Framework имеет собственные условия Microsoft.

`--self-test <json>` запускает настоящие короткие CPU/RAM/GPU/дисковые проверки и записывает локальные измерения. Дисковая часть пишет и удаляет собственный временный файл. `--capture` — только для offscreen QA; он снимает реальные счётчики текущей машины и не публикует данные.

Основание для выбора платформы: [Microsoft — Framework и версии Windows](https://learn.microsoft.com/en-us/dotnet/framework/install/on-windows-and-server), [официальный offline installer 4.8](https://dotnet.microsoft.com/en-us/download/dotnet-framework/thank-you/net48-offline-installer). Совместимость используемых API не заменяет проверку на физической Windows 7 SP1.
