param([string]$PluginPath=(Join-Path $PSScriptRoot 'dist/CairnTogether.dll'),[Parameter(Mandatory=$true)][string]$RegressionLog)
$ErrorActionPreference='Stop'
$plugin=(Resolve-Path -LiteralPath $PluginPath).Path
if([IO.Path]::GetFileName($plugin) -cne 'CairnTogether.dll'){throw '只允许打包 CairnTogether.dll。'}
$bytes=[IO.File]::ReadAllBytes($plugin)
$ascii=[Text.Encoding]::ASCII.GetString($bytes)
if($ascii -notmatch 'local\.cairn\.together.{1,4}Cairn Together \+ Team Chat.{1,4}0\.8\.0'){throw '插件版本不是 0.8.0。'}
if($ascii -match 'CT_LAB|LAB072|local\.cairn\.lab|LabVisualSample|CT_MANUAL_ROOM'){throw '插件包含隔离测试入口。'}
$passes=@(Get-Content -LiteralPath $RegressionLog | Where-Object {$_ -match '^PASS '}).Count
if($passes -ne 198){throw '缺少198条自动回归通过记录。'}
$hash=(Get-FileHash -LiteralPath $plugin -Algorithm SHA256).Hash
$dist=Join-Path $PSScriptRoot 'dist'
$stage=Join-Path $dist ('preview-stage-'+[Guid]::NewGuid().ToString('N'))
$target=Join-Path $stage 'BepInEx/plugins'
New-Item -ItemType Directory -Path $target -Force | Out-Null
Copy-Item -LiteralPath $plugin -Destination (Join-Path $target 'CairnTogether.dll')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'installer/Install-CairnTogether.cmd') -Destination $stage
$guide=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'installer/安装说明.txt'))
if(!$guide.Contains('__PLUGIN_SHA256__')){throw '中文安装说明缺少本次DLL哈希占位符'}
[IO.File]::WriteAllText((Join-Path $stage '安装说明.txt'),$guide.Replace('__PLUGIN_SHA256__',$hash),[Text.UTF8Encoding]::new($true))
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE') -Destination $stage
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'RELEASE_NOTES_0.8.0.md') -Destination $stage
$installer=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'installer/Install-CairnTogether.ps1'))
if(!$installer.Contains('__PLUGIN_SHA256__')){throw '安装脚本模板缺少校验占位符。'}
[IO.File]::WriteAllText((Join-Path $stage 'Install-CairnTogether.ps1'),$installer.Replace('__PLUGIN_SHA256__',$hash),[Text.UTF8Encoding]::new($true))
$out=Join-Path $dist 'CairnTogether-0.8.0-preview-Windows-x64.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$out)
$zip=[IO.Compression.ZipFile]::OpenRead($out)
try{
 $entry=$zip.GetEntry('BepInEx/plugins/CairnTogether.dll')
 if(!$entry){throw '压缩包不含插件。'}
 $stream=$entry.Open()
 try{
  $sha=[Security.Cryptography.SHA256]::Create()
  try{$actual=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')}finally{$sha.Dispose()}
 }finally{$stream.Dispose()}
 if($actual -ne $hash){throw '压缩包内插件校验失败。'}
}finally{$zip.Dispose()}
Write-Host ('安装包：'+$out)
Write-Host ('插件 SHA256：'+$hash)
Write-Host '仅生成公开预发行安装 ZIP，不启动或安装游戏。真实跨两台电脑、公网/FRP与实体手柄仍需验收。'
