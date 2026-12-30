using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
partial class Studio {
 void BrowsePhotos(){var f=Pictures.Pick(false);if(f!=null)DropPhotos(f);}
 void LocalCut(){var f=Pictures.Pick(true);if(f!=null)DropPhotos(f);}
 void DropPhotos(string[] paths){
  try{
   var files=ImageDropZone.Expand(paths);
   if(files.Length==0){localStatus.Text="未找到支持的图片。请检查文件格式或文件夹第一层。";return;}
   LocalRun(null,files);
  }catch(Exception e){localStatus.Text=e.Message;}
 }
 async void LocalRun(string folder,string[] selected=null){
  string manifest=null;
  localProgress.Value=0; lastLocal=null;var root=AppDomain.CurrentDomain.BaseDirectory;
  Enabled=false;
  try{
   Directory.CreateDirectory(Path.Combine(root,"temp"));
   if(selected!=null){
    manifest=Path.Combine(root,"temp",Guid.NewGuid()+".txt");
    File.WriteAllLines(manifest,selected,Encoding.UTF8);
   }
   if(!File.Exists(Path.Combine(root,@"runtime\Scripts\python.exe"))||!File.Exists(Path.Combine(root,@"models\isnet-general-use.onnx")))
    throw new Exception("本地抠图需要先运行 setup.ps1，详见 README.md。");
   var info=new ProcessStartInfo(Path.Combine(root,@"runtime\Scripts\python.exe"),
    "-B -I -u -X utf8 src\\segment.py \""+(manifest??(folder.TrimEnd('\\')+"\\."))+"\""){
    WorkingDirectory=root,CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,
    RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
   };
   info.EnvironmentVariables["TEMP"]=info.EnvironmentVariables["TMP"]=Path.Combine(root,"temp");
   string dir=null,line,last="";
   localStatus.Text="正在加载本地模型…";
   using(var job=Process.Start(info)){
    var errors=job.StandardError.ReadToEndAsync();
    while((line=await job.StandardOutput.ReadLineAsync())!=null){
     if(dir==null)dir=line;
     localStatus.Text=last=line;var m=System.Text.RegularExpressions.Regex.Match(line,@" (\d+)/(\d+) ");if(m.Success)localProgress.Value=Math.Min(99,100*int.Parse(m.Groups[1].Value)/Math.Max(1,int.Parse(m.Groups[2].Value)));
    }
    await Task.Run(()=>job.WaitForExit());
    string error=await errors;
    if(job.ExitCode!=0&&error.Length>0)throw new Exception(error.Substring(Math.Max(0,error.Length-600)));
    if(job.ExitCode!=0&&dir==null)throw new Exception("未生成结果，请检查图片和模型。");
   }
   localProgress.Value=100;lastLocal=dir; MessageBox.Show(last+"\n"+dir+"\n请检查待确认图片和结果.csv。","本地抠图并摆正");
  }catch(Exception ex){localStatus.Text="处理失败  "+ex.Message;MessageBox.Show(ex.Message,"本地抠图并摆正");}
  finally{Enabled=true;if(manifest!=null)File.Delete(manifest);}
 }
}
