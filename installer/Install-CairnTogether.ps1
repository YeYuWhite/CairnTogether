param([string]$GamePath=$PSScriptRoot,[string]$LoaderZip='')
$ErrorActionPreference='Stop'
try {
 $game=(Resolve-Path -LiteralPath $GamePath).Path
 $exe=Join-Path $game 'Cairn.exe'
 if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw '请把压缩包解压至 Cairn.exe 所在的游戏根目录，再运行本安装程序。'}
 foreach($proc in Get-Process -Name Cairn -ErrorAction SilentlyContinue){
  if(!$proc.Path -or $proc.Path -ieq $exe){throw '请正常退出 Cairn 后再安装。'}
 }
 $plugin=Join-Path $game 'BepInEx/plugins/CairnTogether.dll'
 if(!(Test-Path -LiteralPath $plugin -PathType Leaf)){throw '找不到联机模组 DLL，请确认完整解压了压缩包。'}
 $expected='C2CC9478C376F599CDC3D3A53B0A747B2786E836CDDAE4A9189B9885B4D3BA5C'
 if((Get-FileHash -LiteralPath $plugin -Algorithm SHA256).Hash -ne $expected){throw '联机模组 DLL 校验不通过，请重新下载并解压此版本的完整压缩包。'}
 $required=@('winhttp.dll','doorstop_config.ini','BepInEx/core/BepInEx.Unity.IL2CPP.dll','dotnet/coreclr.dll')
 $present=@($required | Where-Object {Test-Path -LiteralPath (Join-Path $game $_) -PathType Leaf})
 if($present.Count -eq $required.Count){
  Write-Host '已检测到 BepInEx，无需安装或覆盖。模组文件已准备好，直接启动游戏即可。' -ForegroundColor Green
  exit 0
 }
 # 不覆盖现有第三方加载器、运行时、插件或配置。
 $targets=@('winhttp.dll','doorstop_config.ini','.doorstop_version','BepInEx/core','dotnet')
 foreach($item in $targets){if(Test-Path -LiteralPath (Join-Path $game $item)){throw "检测到现有或不完整的 BepInEx 安装（$item），为保护原文件，自动安装已停止。请先备份并检查已有安装。"}}
 $file='BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794+54792c7.zip'
 $url='https://builds.bepinex.dev/projects/bepinex_be/794/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794%2B54792c7.zip'
 $loaderHash='0DB23E255F957D8C8E1EB5FA4C3A02487B14B9440EB2864ABF30E9EC76CA1F60'
 $tempRoot=[IO.Path]::GetFullPath([IO.Path]::GetTempPath())
 $temp=Join-Path $tempRoot ('CairnTogether-install-'+[Guid]::NewGuid().ToString('N'))
 New-Item -ItemType Directory -Path $temp | Out-Null
 try {
  if(!$LoaderZip){$local=Join-Path $game $file;if(Test-Path -LiteralPath $local -PathType Leaf){$LoaderZip=$local}}
  if(!$LoaderZip){
   $LoaderZip=Join-Path $temp $file
   Write-Host '正在从 BepInEx 官网下载兼容的加载器（约 40 MB）……'
   [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
   Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $LoaderZip -TimeoutSec 180
  }
  $LoaderZip=(Resolve-Path -LiteralPath $LoaderZip).Path
  if((Get-FileHash -LiteralPath $LoaderZip -Algorithm SHA256).Hash -ne $loaderHash){throw '官方加载器压缩包校验失败。未写入加载器，请重新下载后再试。'}
  $stage=Join-Path $temp 'loader';Expand-Archive -LiteralPath $LoaderZip -DestinationPath $stage
  foreach($item in $required){if(!(Test-Path -LiteralPath (Join-Path $stage $item) -PathType Leaf)){throw "加载器包缺少 $item"}}
  # 校验期间若用户又启动了游戏，不进行写入。
  foreach($proc in Get-Process -Name Cairn -ErrorAction SilentlyContinue){if(!$proc.Path -or $proc.Path -ieq $exe){throw '游戏已运行，请退出后重试。'}}
  foreach($item in $targets){if(Test-Path -LiteralPath (Join-Path $game $item)){throw "文件在安装过程中出现冲突：$item"}}
  $created=New-Object 'System.Collections.Generic.List[string]'
  try {
   foreach($item in $targets){
    $dest=Join-Path $game $item
    # 只复制固定的官方加载器路径，不复制其他插件、存档或生成的游戏程序集。
    $created.Add($dest)
    Copy-Item -LiteralPath (Join-Path $stage $item) -Destination $dest -Recurse -ErrorAction Stop
   }
   foreach($item in $required){if(!(Test-Path -LiteralPath (Join-Path $game $item) -PathType Leaf)){throw "安装验证失败：$item"}}
  } catch {
   # 回滚仅本次创建的明确路径，保留原本的插件文件与存档。
   foreach($file in $created){
    $full=[IO.Path]::GetFullPath($file)
    $prefix=$game.TrimEnd('\')+'\'
    if($full.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase) -and (Test-Path -LiteralPath $full)){Remove-Item -LiteralPath $full -Recurse -Force}
   }
   throw
  }
  Write-Host '安装成功！现在直接启动 Cairn，进入存档后按 ESC → 联机。首次启动可能较慢。' -ForegroundColor Green
 } finally {
  $resolved=[IO.Path]::GetFullPath($temp)
  if($resolved.StartsWith($tempRoot.TrimEnd('\')+'\CairnTogether-install-',[StringComparison]::OrdinalIgnoreCase) -and (Test-Path -LiteralPath $resolved)){Remove-Item -LiteralPath $resolved -Recurse -Force}
 }
 exit 0
} catch {
 Write-Host ('安装未完成：'+$_.Exception.Message) -ForegroundColor Red
 exit 1
}