using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
partial class Studio {
 void LocalCut(){
  string folder;
  using(var d=new FolderBrowserDialog{Description="选择已旋转、表头朝上的仪表 PNG 文件夹。清除分离像素并紧裁，四边各留 2 px。",ShowNewFolderButton=false}){
   if(d.ShowDialog()!=DialogResult.OK)return;
   folder=d.SelectedPath;
  }
  LocalRun(folder);
 }
 async void LocalRun(string folder){
  localProgress.Value=0; lastLocal=null;var root=AppDomain.CurrentDomain.BaseDirectory;
  Enabled=false;
  try{
   if(!File.Exists(Path.Combine(Root,@"runtime\Scripts\python.exe")))throw new Exception("请按 README.md 说明运行 setup.ps1 初始化环境。");
   var info=new ProcessStartInfo(Path.Combine(root,@"runtime\Scripts\python.exe"),
    "-B -I -u -X utf8 src\\segment.py \""+folder.TrimEnd('\\')+"\\.\""){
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
   }
   localProgress.Value=100;lastLocal=dir; MessageBox.Show(last+"\n"+dir+"\n请检查待确认图片和结果.csv。","本地抠图并摆正");
  }catch(Exception ex){localStatus.Text="本地抠图并摆正异常";MessageBox.Show(ex.Message,"本地抠图并摆正");}
  finally{Enabled=true;}
 }
}



