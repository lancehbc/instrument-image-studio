# 图片裁切摆正 · Instrument Image Studio

[下载 2.1 通用版 ZIP](https://github.com/lancehbc/instrument-image-studio/raw/refs/heads/main/download/instrument-image-studio-2.1-win-x64.zip) · [SHA256](download/instrument-image-studio-2.1-win-x64.zip.sha256) · [English](#english)

把一批工业仪表照片做成方向一致、留白统一的产品图。软件在 Windows 本机完成抠图、探杆摆正和背景合成，保留原图。

![裁切摆正界面，左侧是倾斜的探杆，右侧是自动摆正并裁掉透明空白后的成品](docs/images/straighten.png)

**已有透明图？** 直接拖入「裁切摆正」。上图用示意仪表演示了约 11° 的自动校正，四周保留 2 像素。需要微调时，在左图沿探杆点两下，再看右侧预览。

| 拖入照片，批量抠图 | 框选区域，批量加背景 |
| --- | --- |
| [![本地抠图页面的图片和文件夹拖放区](docs/images/cutout.png)](docs/images/cutout.png) | [![白色画布上的蓝色矩形限定产品摆放位置](docs/images/background.png)](docs/images/background.png) |
| 拖入多张照片或文件夹，自动输出透明 PNG。同名文件会加上编号。 | 拖动蓝框调整位置，拖动边角改变范围。产品等比居中，框外可留给标题或标志。 |

## 快速开始

在 Windows 10 / 11 x64 上完整解压 ZIP 到可写目录，双击 **图片裁切摆正.exe**。需要 .NET Framework 4.8，程序未签名。方向校正、透明裁切和背景合成可直接使用。

1. **方向校正**　横向拍摄的照片先拖到这里。程序按 90° 的整数倍旋转，适合浅背景、单个深绿色表头。无法判断的图片放入「待确认」。
2. **本地抠图**　安装下方组件后，拖入表头朝上的照片。导出后检查探杆尖端和独立附件。已有透明图可以跳过这一步。
3. **裁切摆正**　对照预览调整角度和留边。要保留与主体分开的附件，请关闭「清除游离像素」。确认后点「导出全部」。
4. **批量加背景**　默认使用 1000 × 667 白底。可更换底图、设置画布尺寸和摆放范围，导出 PNG 或 JPG。

文件夹只读取第一层。支持常见 JPG、PNG、BMP、GIF、TIFF。动图和多页文件只取第一帧或第一页。

## 可选组件

准备 64 位 Python 3.12 和 Microsoft Visual C++ 2015–2022 x64 运行库。在解压目录打开 PowerShell，按需选择一条命令。完整安装需要联网并预留至少 6 GB 空间。

| 用途 | PowerShell 命令 |
| --- | --- |
| 本地抠图，含扩展格式和 API | `.\setup.ps1 -Python python` |
| 仅增加 WebP、HEIC、AVIF 等格式 | `.\setup.ps1 -FormatsOnly` |
| 仅启用基础格式的非抠图 API | `.\setup.ps1 -ApiOnly` |

完整安装会创建独立环境，从 [rembg](https://github.com/danielgatis/rembg/releases/tag/v0.0.0) 下载三个 ONNX 模型并校验 SHA256。通用包不含模型。使用前请核对 [DIS](https://github.com/xuebinqin/DIS) 和 [BiRefNet](https://github.com/ZhengPeng7/BiRefNet) 的适用条款。

## 本机 API 与源码构建

在「本机 API」启动服务，供本机 AI 或脚本调用。服务默认关闭，仅监听 `127.0.0.1`，每次启动生成新的 Bearer 密钥。参阅 [接口说明](接口说明.txt)、[OpenAPI](openapi.json) 和 [PowerShell 示例](本机调用示例.ps1)。

从源码构建时，在仓库根目录用 Windows PowerShell 执行 `.\构建.ps1`。脚本调用系统的 64 位 .NET Framework C# 编译器。运行时保留 `src` 和 `背景模板` 目录。

---

## English

**Instrument Image Studio** is a Windows desktop tool for preparing batches of industrial instrument photos. It removes backgrounds, straightens probes, trims transparent margins and places products on a fixed canvas. Photos stay on your computer and the original files remain untouched. The interface is in Simplified Chinese.

[Download v2.1 for Windows x64](https://github.com/lancehbc/instrument-image-studio/raw/refs/heads/main/download/instrument-image-studio-2.1-win-x64.zip) · [SHA256](download/instrument-image-studio-2.1-win-x64.zip.sha256)

Extract the entire ZIP to a writable folder and run **图片裁切摆正.exe**. The unsigned app requires Windows 10 or 11 x64 and .NET Framework 4.8.

### Choose a starting point

| Page | What to do |
| --- | --- |
| 方向校正 · Orientation | Drop sideways photos here to rotate them in 90° steps. Detection works best with a single dark green instrument head on a light background. Check uncertain results in `待确认`. |
| [本地抠图 · Background removal](docs/images/cutout.png) | After full setup, drop upright photos or folders to export transparent PNGs. Duplicate names get a number. Check probe tips and separate accessories. |
| [裁切摆正 · Trim and straighten](docs/images/straighten.png) | Start here for transparent images. Compare the original on the left with the result on the right. Click two points along the probe to adjust the angle. Turn off stray-pixel removal to keep detached parts. |
| [批量加背景 · Background layout](docs/images/background.png) | Drag or resize the blue box to place each product without stretching it. Use the default 1000 × 667 white canvas or load your own background. Export PNG or JPG. |

The screenshots show the actual interface with an illustrated sample instrument. Folder imports read only the top level. JPG, PNG, BMP, GIF and TIFF are supported out of the box. Only the first frame or page is used.

### Optional setup

Install 64-bit Python 3.12 and the Microsoft Visual C++ 2015–2022 x64 runtime. Open PowerShell in the extracted folder and choose one command.

- `.\setup.ps1 -Python python` installs all components. Allow at least 6 GB of free space and an internet connection for setup. The script downloads three ONNX models from [rembg](https://github.com/danielgatis/rembg/releases/tag/v0.0.0) and verifies their SHA256 hashes. Review the terms for [DIS](https://github.com/xuebinqin/DIS) and [BiRefNet](https://github.com/ZhengPeng7/BiRefNet) before use.
- `.\setup.ps1 -FormatsOnly` adds formats such as WebP, HEIC and AVIF without downloading models.
- `.\setup.ps1 -ApiOnly` sets up the API for built-in formats without background removal.

### Local API and source build

The [local API](openapi.json) is off by default. Start it from 本机 API to let local scripts or AI tools submit jobs. It listens only on `127.0.0.1` and issues a new bearer token on every start. See the [PowerShell example](本机调用示例.ps1).

To build the app, run `.\构建.ps1` in Windows PowerShell from the repository root. The script uses the 64-bit .NET Framework C# compiler. Keep the `src` and `背景模板` directories next to the executable.
