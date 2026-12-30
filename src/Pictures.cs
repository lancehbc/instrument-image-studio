using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;

static class Pictures {
 public const string Formats="png jpg jpeg jpe jfif webp bmp dib gif tif tiff heic heif avif apng ico icns psd tga dds jp2 j2k jpf jpx pcx ppm pgm pbm pnm qoi mpo xbm xpm";
 static readonly string[] suffix=Formats.Split(' ').Select(x=>"."+x).ToArray();
 static string last;
 const string All="导入当前文件夹";
 public static bool Accept(string file){return suffix.Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase);}
 public static string[] Files(string dir){return Directory.GetFiles(dir).Where(Accept).OrderBy(x=>x).ToArray();}
 public static string Output(string file){
  string n=Path.GetFileName(file);
  return n.EndsWith(".png",StringComparison.OrdinalIgnoreCase)?n:n+".png";
 }
 public static string[] Pick(bool folder,bool single=false){
  using(var d=new OpenFileDialog()){
   d.AutoUpgradeEnabled=true;d.RestoreDirectory=true;d.Multiselect=!single;
   d.Filter="图片|"+String.Join(";",suffix.Select(x=>"*"+x))+"|所有文件|*.*";
   if(Directory.Exists(last))d.InitialDirectory=last;
   d.Title=single?"选择背景图片":folder?"打开目录后直接点「打开」导入全部，或多选图片":"选择图片（支持多选）";
   if(folder){d.CheckFileExists=false;d.AddExtension=false;d.FileName=All;}
   if(d.ShowDialog()!=DialogResult.OK)return null;
   last=Path.GetDirectoryName(d.FileName);
   if(folder&&d.FileNames.Length==1&&Path.GetFileName(d.FileName)==All)return new[]{last};
   if(d.FileNames.Any(f=>!Accept(f)||!File.Exists(f))){MessageBox.Show("请选择支持的图片文件。");return null;}
   return d.FileNames;
  }
 }
 public static void Import(bool folder,Action<string[]> put){
  try{var f=Pick(folder);if(f!=null)put(Directory.Exists(f[0])?Files(f[0]):f);}
  catch(Exception e){MessageBox.Show(e.Message);}
 }
 public static Bitmap Load(string file){
  string ext=Path.GetExtension(file).ToLowerInvariant();
  if(new[]{".png",".jpg",".jpeg",".jpe",".jfif",".bmp",".gif",".tif",".tiff"}.Contains(ext)){
   try{
    using(var src=new Bitmap(file,true)){
     if((long)src.Width*src.Height>50000000)throw new Exception("超过 5000 万像素");
     if(src.PropertyIdList.Contains(274)){
      int n=src.GetPropertyItem(274).Value[0];
      if(n>=2&&n<=8)src.RotateFlip((RotateFlipType)new[]{0,0,4,2,6,5,1,7,3}[n]);
     }
     if((int)src.PixelFormat!=0x200f)return src.Clone(new Rectangle(0,0,src.Width,src.Height),PixelFormat.Format32bppArgb);
    }
   }catch(ArgumentException){}catch(OutOfMemoryException){}
  }
  string root=AppDomain.CurrentDomain.BaseDirectory;
  var psi=new ProcessStartInfo(Path.Combine(root,@"runtime\Scripts\python.exe"),"-B -I -X utf8 src\\pictures.py \""+file+"\""){
   WorkingDirectory=root,CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true
  };
  if(!File.Exists(psi.FileName))throw new Exception("请先运行 setup.ps1 -FormatsOnly 安装图片解码组件。");
  using(var proc=Process.Start(psi))using(var data=new MemoryStream()){
   proc.StandardError.ReadToEndAsync();
   proc.StandardOutput.BaseStream.CopyTo(data);proc.WaitForExit();
   if(proc.ExitCode!=0)throw new Exception("无法解码图片，请检查格式和文件完整性。");
   data.Position=0;
   using(var b=new Bitmap(data))return new Bitmap(b);
  }
 }
 public static byte[] Photo(string file){
  if(Path.GetExtension(file).ToLowerInvariant()==".png"){
   byte[] raw=File.ReadAllBytes(file);
   if(raw.Length>26&&raw[0]==137&&raw[24]==8&&(raw[25]==2||raw[25]==6)&&Orient.Standard(raw))return raw;
  }
  using(var b=Load(file))using(var ms=new MemoryStream()){b.Save(ms,ImageFormat.Png);return ms.ToArray();}
 }
}
