param([string]$DotnetPath='dotnet')
$ErrorActionPreference='Stop'
$sdk=& $DotnetPath --list-sdks | Where-Object { $_ -match '^8\.' } | Select-Object -Last 1
if(!$sdk -or $sdk -notmatch '^([^ ]+) \[(.+)\]$'){throw '需要 .NET 8 SDK。'}
$root=Split-Path $Matches[2] -Parent
$csc=Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
$pack=Get-ChildItem -LiteralPath (Join-Path $root 'packs/Microsoft.NETCore.App.Ref') -Directory | Where-Object Name -Like '8.*' | Sort-Object Name | Select-Object -Last 1
$refs=Get-ChildItem -LiteralPath (Join-Path $pack.FullName 'ref/net8.0') -Filter *.dll | ForEach-Object {'/r:'+$_.FullName}
$dist=Join-Path $PSScriptRoot 'dist/tests';New-Item -ItemType Directory -Path $dist -Force | Out-Null
$cases=@{HudRegression=@("RescuePromptModel","SharedAnchorProtocol","RopeControls","WorldWire");AnchorRegression=@("SharedAnchorProtocol","RopeControls");ChatCheck=@('ChatLog','ChatChannel','AuthWire','WorldWire');AuthCheck=@('AuthWire','WorldWire');WorldCheck=@('WorldWire');MotionCheck=@('Motion');RoomFlowCheck=@('RoomFlow');RopeCheck=@('RopeControls');RopeVisualCheck=@('RopeVisualWire','AuthWire','WorldWire');RescueRegression=@('RopeControls','TetherGeometry','RescueEligibility');ReceiverRegression=@('RopeControls','TetherGeometry','RescueEligibility','ReceiverDrive');PresenceRegression=@('PeerPresence','ChatLog','WorldWire','AuthWire');LinkRegression=@('LinkWire','ChatChannel','ChatLog','AuthWire','WorldWire')}
foreach($name in $cases.Keys){
 $out=Join-Path $dist "$name.dll"
 $src=@($cases[$name] | ForEach-Object {Join-Path $PSScriptRoot "src/$_.cs"})
 & $DotnetPath $csc /nologo /nostdlib /target:exe "/out:$out" @refs @src (Join-Path $PSScriptRoot "tests/$name.cs")
 if($LASTEXITCODE -ne 0){throw "$name 编译失败"}
 [IO.File]::WriteAllText((Join-Path $dist "$name.runtimeconfig.json"),'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
 & $DotnetPath $out
 if($LASTEXITCODE -ne 0){throw "$name 测试失败"}
}
$menu=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'src/NativeMenu.cs'))
$identity=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'src/Identity.cs'))
if(($menu+$identity) -match '地址|另填|房主|客机|主机|asHost\?"A":"B"'){throw '菜单旧文本仍然存在。'}
Write-Host '全部测试通过；菜单旧标识检查通过。'
$hud=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'src/RescuePromptHud.cs'))
$hudChecks=[ordered]@{
 'rescue HUD never borrows stock graphics or fonts'=($hud -notmatch '\bSprite\b|\.sprite\b|\.textureRect\b|sourceFontFile|RememberNativeCue|nativeCueSprites')
 'rescue HUD cannot call the unsafe atlas UV texture bridge'=($hud -notmatch 'DrawTextureWithTexCoords')
 'only locally generated textures go through a single guarded draw'=((([regex]::Matches($hud,'GUI\.DrawTexture\(')).Count -eq 1) -and $hud.Contains('DrawOwnedTexture') -and $hud.Contains('GC.KeepAlive(texture)') -and $hud.Contains('new Texture2D('))
 'owned HUD assets persist across scenes and are explicitly released'=($hud.Contains('HideFlags.HideAndDontSave') -and $hud.Contains('ReleaseOwnedTextures') -and $hud.Contains('ReleaseRescueCueArt'))
 'original prompt geometry measurement and centered row remain active'=($hud.Contains('RefreshNativePromptBounds') -and $hud.Contains('GetWorldCorners') -and $hud.Contains('BottomReserve') -and $hud.Contains('DrawCenteredHudRow'))
 'no persistent own or remote device-status HUD row'=($hud -notmatch 'RescuePromptModel\.PeerStatus\(' -and $hud.Contains('if(rows.Count==0)'))
 'managed HUD drawing failure cannot stop the co-op session'=($hud.Contains('try{RenderOwnedRescueHud();}catch(Exception e)') -and $hud -notmatch 'StopLink\s*\(' -and $hud.Contains('finally{GUI.color=old;}'))
}
foreach($check in $hudChecks.Keys){if(!$hudChecks[$check]){throw $check};Write-Output ('PASS '+$check)}

$plugin=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'src/Plugin.cs'))
if(!$plugin.Contains('if(!preservePresence&&connected&&udp!=null&&peer!=null)try{LinkWire.SendDeparture')){throw 'automatic reconnect must not emit deliberate exit'}
Write-Output 'PASS only deliberate room teardown sends explicit authenticated departure'
