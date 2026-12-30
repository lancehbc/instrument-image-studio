using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
class PreWindow:Form {
 TextBox path=new TextBox{Dock=DockStyle.Fill,ReadOnly=true};
 TextBox log=new TextBox{Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical};
 ImageDropZone zone;
 Button once,watch,choose;
 Timer poll=new Timer{Interval=3000};
 Dictionary<string,string> seen=new Dictionary<string,string>(),pending=new Dictionary<string,string>();
 string[] selection;
 bool busy;
 public bool Processing {get{return busy;}} public PreWindow(){
  UI.Base(this);
  Text="方向校正";Size=new Size(900,560);StartPosition=FormStartPosition.CenterParent;
  choose=UI.B("选择图片或目录",()=>{});
  once=UI.B("处理整个文件夹",()=>{},true,146);watch=UI.B("监控新增图片",()=>{},false,132);
  log.BorderStyle=BorderStyle.None;log.BackColor=Color.White;log.ForeColor=UI.Muted;log.Font=UI.Default;
  path.BorderStyle=BorderStyle.None;path.BackColor=Color.White;path.ForeColor=UI.Blue;path.Text="尚未选择图片或目录";
  var grid=UI.Grid(new float[]{-1},new float[]{62,-1,48});Controls.Add(grid);
  var bar=UI.Bar();bar.Controls.AddRange(new Control[]{UI.Header("方向校正"),choose,once,watch,UI.B("打开结果目录",()=>{Directory.CreateDirectory(Orient.Root);System.Diagnostics.Process.Start("explorer.exe","\""+Orient.Root+"\"");})});
  grid.Controls.Add(bar,0,0);
  var body=UI.Grid(new float[]{-1},new float[]{-1,42,32,90});
  body.Margin=new Padding(22);body.Padding=new Padding(24);body.BackColor=Color.White;
  zone=new ImageDropZone(()=>Prepare(Pictures.Pick(false),true),p=>Prepare(p,true),"松开即可校正方向");
  body.Controls.Add(zone,0,0);
  var subtitle=UI.Text("自动识别浅色背景的深绿色表头，按 90° 的整数倍旋转。无法判断的图片放入「待确认」。");
  subtitle.Dock=DockStyle.Fill;body.Controls.Add(subtitle,0,1);
  body.Controls.Add(path,0,2);body.Controls.Add(log,0,3);grid.Controls.Add(body,0,1);
  log.Text="等待处理";var hint=UI.Text("监控仅处理开启后新增或修改的图片，退出程序即停止。");UI.Status(hint);grid.Controls.Add(hint,0,2);

  once.Enabled=watch.Enabled=false;
  choose.Click+=(o,e)=>Prepare(Pictures.Pick(true),false);
  once.Click+=async(o,e)=>{
   string source=path.Text;SetBusy(true);
   try{
    IProgress<string> progress=new Progress<string>(s=>Write(s));
    string result=await Task.Run(()=>Orient.Run(selection??Pictures.Files(source),Orient.NewDir(),progress));
    Write(result);
   }catch(Exception ex){Write(ex.Message);}finally{SetBusy(false);Text="抠图前旋转";}
  };
  watch.Click+=(o,e)=>Toggle();
  poll.Tick+=async(o,e)=>await Scan();
  FormClosing+=(o,e)=>{if(busy){e.Cancel=true;Write("请等当前处理完成后关闭");}else poll.Dispose();};
 }
 void Prepare(string[] paths,bool start){
  if(paths==null||paths.Length==0||busy||poll.Enabled)return;
  try{
   bool folder=paths.Length==1&&Directory.Exists(paths[0]);
   var files=folder?null:ImageDropZone.Expand(paths);
   if(!folder&&files.Length==0){Write("未找到支持的图片。");return;}
   selection=files;
   path.Text=folder?paths[0]:"已选择 "+files.Length+" 张图片    "+files[0];
   once.Text=folder?"处理整个文件夹":"处理所选图片";
   once.Enabled=true;watch.Enabled=folder;
   if(start)once.PerformClick();
  }catch(Exception ex){Write(ex.Message);}
 }
 void Write(string s){if(log.Text=="等待处理")log.Clear();log.AppendText(s.Replace("\n","\r\n")+"\r\n");}
 void SetBusy(bool value){
  busy=value;zone.Enabled=choose.Enabled=once.Enabled=!busy&&!poll.Enabled;watch.Enabled=!busy&&selection==null;
 }
 static string Stamp(string f){var info=new FileInfo(f);return info.Length+"_"+info.LastWriteTimeUtc.Ticks;}
 void Toggle(){
  if(poll.Enabled){poll.Stop();watch.Text="监控新增图片";SetBusy(false);Write("已停止监控");return;}
  try{
   seen.Clear();pending.Clear();
   foreach(string f in Pictures.Files(path.Text))seen[f]=Stamp(f);
   poll.Start();watch.Text="停止监控";SetBusy(false);Write("监控已启动，跳过现有 "+seen.Count+" 张");
  }catch(Exception ex){Write(ex.Message);}
 }
 async Task Scan(){
  if(busy)return;SetBusy(true);
  try{
   string dir=Orient.NewDir();
   foreach(string f in Pictures.Files(path.Text)){
    string stamp=Stamp(f),old;
    if(seen.TryGetValue(f,out old)&&old==stamp)continue;
    if(!pending.TryGetValue(f,out old)||old!=stamp){pending[f]=stamp;continue;}
    try{
     using(var locked=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read)){
      if(Stamp(f)!=stamp)continue;
      string msg=await Task.Run(()=>Orient.Process(f,dir));
      seen[f]=stamp;pending.Remove(f);Write(Path.GetFileName(f)+"  "+msg+"\n"+dir);
     }
    }catch(IOException){Write("文件占用或读写失败，下次重试  "+f);}
    catch(Exception ex){Write(f+"  "+ex.Message);seen[f]=stamp;}
   }
  }catch(Exception ex){Write(ex.Message);Toggle();}finally{SetBusy(false);}
 }
}
