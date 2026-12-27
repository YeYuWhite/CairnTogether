param(
 [Parameter(Mandatory=$true)][string]$GamePath,
 [string]$DotnetPath='dotnet',
 [string]$LabSource=''
)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GamePath).Path
$sdk = & $DotnetPath --list-sdks | Where-Object { $_ -match '^8\.' } | Select-Object -Last 1
if(!$sdk -or $sdk -notmatch '^([^ ]+) \[(.+)\]$'){throw '需要 .NET 8 SDK，请安装后重试。'}
$csc=Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
$required=@('BepInEx/core','BepInEx/interop','dotnet')
foreach($dir in $required){if(!(Test-Path -LiteralPath (Join-Path $game $dir))){throw "缺少 $dir；请先安装 BepInEx IL2CPP 并启动游戏一次。"}}
$patterns=@('BepInEx/interop/TheGameBakers.TGBTools.*.dll','dotnet/Microsoft.Win32.Primitives.dll','BepInEx/core/0Harmony.dll','dotnet/System*.dll','dotnet/netstandard.dll','BepInEx/core/BepInEx*.dll','BepInEx/core/Il2CppInterop.Runtime.dll','BepInEx/interop/UnityEngine.*Module.dll','BepInEx/interop/Il2Cppmscorlib.dll','BepInEx/interop/TheGameBakers.Cairn.*.dll','BepInEx/interop/Unity.InputSystem.dll','BepInEx/interop/UnityEngine.UI.dll','BepInEx/interop/Unity.TextMeshPro.dll')
$refs=foreach($pattern in $patterns){$files=Get-ChildItem -Path (Join-Path $game $pattern) -File -ErrorAction Stop;if(!$files){throw "缺少引用 $pattern"};$files | Where-Object Name -NotLike '*Native.dll' | ForEach-Object {'/r:'+$_.FullName}}
$sources=Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter *.cs -File | ForEach-Object FullName
$dist=Join-Path $PSScriptRoot 'dist';New-Item -ItemType Directory -Path $dist -Force | Out-Null
$out=Join-Path $dist 'CairnTogether.dll'
$extra=@()
if($LabSource){$extra=@('/define:CT_TEST',(Resolve-Path -LiteralPath $LabSource).Path);$out=Join-Path $dist 'CairnTogether.lab.dll'}
$rsp=Join-Path $dist 'build.rsp'
@($refs + $sources + $extra) | ForEach-Object { '"'+$_+'"' } | Set-Content -LiteralPath $rsp -Encoding UTF8
& $DotnetPath $csc /nologo /define:CAIRN /unsafe /nostdlib /target:library /optimize+ /utf8output "/out:$out" "@$rsp"
if($LASTEXITCODE -ne 0){throw '编译失败。'}
Write-Host "编译成功：$out"