param([string]$Python='python',[switch]$ApiOnly,[switch]$FormatsOnly)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
foreach($name in 'temp','models'){New-Item -ItemType Directory -Force -Path $name|Out-Null}
$env:TEMP=$env:TMP=Join-Path $PSScriptRoot 'temp'
$env:PYTHONDONTWRITEBYTECODE='1'
& $Python -c "import sys,struct;sys.exit(0 if sys.version_info[:2]==(3,12) and struct.calcsize('P')==8 else 1)"
if($LASTEXITCODE){throw '请指定 64 位 Python 3.12 的 python.exe'}
if(!(Test-Path '.\runtime\Scripts\python.exe')){
 & $Python -m venv runtime
 if($LASTEXITCODE){throw '创建运行环境失败'}
}
if($FormatsOnly){
 & .\runtime\Scripts\python.exe -m pip install --disable-pip-version-check --no-cache-dir --only-binary=:all: pillow==13.0.0 pillow-heif==1.9.0
 if($LASTEXITCODE){throw '解码组件安装失败'}
 Write-Output '扩展图片格式就绪'
 return
}
if($ApiOnly){Write-Output 'API 环境就绪，cutout 仍需完整安装。';return}
& .\runtime\Scripts\python.exe -m pip install --disable-pip-version-check --no-cache-dir --only-binary=:all: -r requirements.txt
if($LASTEXITCODE){throw '依赖安装失败'}
& .\runtime\Scripts\python.exe -I -B src\download_models.py
if($LASTEXITCODE){throw '模型下载或校验失败'}
Write-Output '本地抠图环境就绪'
