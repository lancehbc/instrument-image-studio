# 图片裁切摆正 · Instrument Image Studio

Windows 10 / 11 x64 桌面工具。为工业仪表 PNG 批量校正方向，去除背景，沿探杆摆正，并在指定区域合成产品图。照片在本机处理，原图保留。

## 下载和使用

[下载 2.0 通用版 ZIP](https://github.com/lancehbc/instrument-image-studio/raw/refs/heads/main/download/instrument-image-studio-2.0-win-x64.zip) · [SHA256](download/instrument-image-studio-2.0-win-x64.zip.sha256)

完整解压到可写目录，运行「图片裁切摆正.exe」。需要 .NET Framework 4.8，程序未签名。方向校正、透明 PNG 裁切、手动设轴和批量加背景可直接使用。内置 1000 × 667 白色模板，也可载入自己的 JPG 或 PNG，拖框限定产品位置。

## 可选的本地抠图

安装 64 位 Python 3.12 和 Microsoft Visual C++ 2015–2022 x64 运行库。在解压目录打开 PowerShell，执行以下命令。首次安装需要联网并预留至少 6 GB 空间。

```powershell
.\setup.ps1 -Python python
```

安装脚本创建独立环境，安装锁定的依赖，从 [rembg](https://github.com/danielgatis/rembg/releases/tag/v0.0.0) 下载三个 ONNX 文件并检查 SHA256。权重未随包分发。使用前请核对 [DIS](https://github.com/xuebinqin/DIS) 和 [BiRefNet](https://github.com/ZhengPeng7/BiRefNet) 的适用条款。

方向识别针对浅背景、单个深绿色表头。其他照片先确认表头向上。抠图后请检查探杆尖端和分离附件。已有透明图可跳过抠图，需保留附件时关闭游离像素清理。每次读取所选目录第一层。

## 供本机 AI 调用

只需非抠图接口时可执行 `.\setup.ps1 -ApiOnly`。服务默认关闭，在「本机 API」启动，仅监听 127.0.0.1。每次启动更换 Bearer 密钥。参阅 [接口说明](接口说明.txt)、[OpenAPI](openapi.json) 和 [调用示例](本机调用示例.ps1)。

## 从源码构建

在仓库根目录用 Windows PowerShell 执行 `.\构建.ps1`，通过系统 .NET Framework 64 位 C# 编译器生成桌面程序。保留 src 和背景模板目录。可选组件安装方式同上。
