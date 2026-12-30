Set-Location -LiteralPath $PSScriptRoot
New-Item -ItemType Directory -Force -Path temp|Out-Null
$env:TEMP=$env:TMP=Join-Path $PSScriptRoot 'temp'
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /optimize+ /win32icon:src\Studio.ico /platform:x64 /target:winexe /out:图片裁切摆正.exe src\Core.cs src\Studio.cs src\Orient.cs src\PreWindow.cs src\LocalCut.cs src\Background.cs src\Area.cs src\Desk.cs src\Skin.cs src\Api.cs src\Worker.cs src\Pictures.cs src\CutDrop.cs
if($LASTEXITCODE -ne 0){throw '编译失败'}








