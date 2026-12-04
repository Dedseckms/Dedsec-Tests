param([string]$Dotnet='dotnet',[string]$Iscc='ISCC.exe',[switch]$SkipInstaller)
$ErrorActionPreference='Stop';$root=Split-Path $PSScriptRoot -Parent
$framework=Join-Path $root '.tools/legacy/ndp48-offline.exe';$frameworkHash='0A3A390C47E639D0F7FC65B21195FEE6B7F65B066F80F70C60FAB191D14B7E40'
if(!$SkipInstaller){if(!(Test-Path -LiteralPath $framework)){New-Item -ItemType Directory -Force (Split-Path $framework -Parent)|Out-Null;Invoke-WebRequest -Uri 'https://go.microsoft.com/fwlink/?linkid=2088631' -OutFile $framework};if((Get-FileHash -LiteralPath $framework -Algorithm SHA256).Hash -ne $frameworkHash){throw 'Unexpected .NET Framework installer bytes'};$signature=Get-AuthenticodeSignature -LiteralPath $framework;if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'Microsoft Corporation'){throw 'Microsoft installer signature is not valid'}}
$build=Join-Path $root ('artifacts/legacy-build-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+[guid]::NewGuid().ToString('N').Substring(0,6));$release=Join-Path $build 'release';New-Item -ItemType Directory -Path $release|Out-Null
foreach($arch in @('x64','x86')){
 $target=Join-Path $build $arch
 & $Dotnet build (Join-Path $PSScriptRoot 'Dedsec.Tests.Legacy') -t:Rebuild -c Release "-p:PlatformTarget=$arch" -p:DebugType=None -p:DebugSymbols=false -o $target
 if($LASTEXITCODE -ne 0){throw "Legacy $arch failed"}
 $stream=[IO.File]::OpenRead((Join-Path $target 'Dedsec.Tests.Legacy.exe'));$reader=[IO.BinaryReader]::new($stream);try{$stream.Position=0x3c;$pe=$reader.ReadInt32();$stream.Position=$pe+4;$machine=$reader.ReadUInt16();$expected=if($arch -eq 'x64'){0x8664}else{0x14c};if($machine -ne $expected){throw "Wrong executable architecture for $arch"}}finally{$reader.Dispose()}
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README-RU.txt') -Destination $target
 New-Item -ItemType Directory -Path (Join-Path $target 'licenses')|Out-Null
 Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $target 'licenses/DEDSEC-LICENSE.txt')
 foreach($package in @('sharpdx','sharpdx.dxgi','sharpdx.direct3d11')){$packageRoot=Join-Path $env:USERPROFILE ".nuget/packages/$package/4.2.0";Copy-Item -LiteralPath (Join-Path $packageRoot "$package.nuspec") -Destination (Join-Path $target "licenses/$package.nuspec")}
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'SharpDX-LICENSE.txt') -Destination (Join-Path $target 'licenses/SharpDX-LICENSE.txt')
 [IO.Compression.ZipFile]::CreateFromDirectory($target,(Join-Path $release "DedsecTests-Legacy-0.1.0-Portable-$arch.zip"))
 if(!$SkipInstaller){& $Iscc /Q "/O$release" "/DArchitecture=$arch" "/DPayloadDir=$target" "/DNet48Installer=$framework" (Join-Path $PSScriptRoot 'Legacy.iss');if($LASTEXITCODE -ne 0){throw 'Legacy Setup failed'}}
}
$lines=Get-ChildItem -LiteralPath $release -File|Sort-Object Name|ForEach-Object {"$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)"};[IO.File]::WriteAllLines((Join-Path $release 'SHA256SUMS.txt'),[string[]]$lines,[Text.UTF8Encoding]::new($false));[IO.File]::WriteAllText((Join-Path $root '.local/legacy-release-path.txt'),$release);Write-Output "LEGACY_RELEASE=$release"
