using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
partial class Studio {
 Process api;
 NumericUpDown port=Number(1024,65535,18762,0);
 TextBox token=new TextBox{Width=490,ReadOnly=true,UseSystemPasswordChar=true,BorderStyle=BorderStyle.FixedSingle};
 Label apiStatus=UI.Text("服务已关闭",11,true,48);
 SoftButton apiSwitch,copy;
 Form BuildApi(){
  var page=new Form();UI.Base(page);
  var grid=UI.Grid(new float[]{-1},new float[]{62,-1});page.Controls.Add(grid);
  var bar=UI.Bar();bar.Controls.AddRange(new Control[]{UI.Header("本机 API"),Btn("输入目录",()=>OpenDir(Path.Combine(Root,"AI输入"))),Btn("输出目录",()=>OpenDir(Path.Combine(Root,"AI输出"))),Btn("接口说明",()=>Process.Start("notepad.exe","\""+Path.Combine(Root,"接口说明.txt")+"\""))});
  grid.Controls.Add(bar,0,0);
  var panel=UI.Stack(28);panel.Margin=new Padding(22);
  apiStatus.Width=650;
  apiSwitch=UI.B("启动服务",ToggleApi,true,140);
  copy=UI.B("复制密钥",()=>{if(token.TextLength>0)try{Clipboard.SetText(token.Text);}catch(Exception ex){MessageBox.Show(ex.Message);}});
  copy.Enabled=false;
  var help=UI.Text("仅监听 127.0.0.1。启动时生成临时密钥，关闭后失效。\n将图片放进 AI输入 的独立子文件夹，再由本机 AI 提交任务。",10,false,70);help.Width=650;
  panel.Controls.AddRange(new Control[]{UI.Text("本地连接",15,true,44),help,UI.Row("端口",port),apiStatus,apiSwitch,UI.Space(22),UI.Text("会话密钥",11,true),token,copy,UI.Space(14),UI.Text("关闭服务后，已接收的任务会继续完成。",10,false,40)});
  panel.Controls[panel.Controls.Count-1].Width=590;grid.Controls.Add(panel,0,1);return page;
 }
 void StopApi(){
  if(apiSwitch==null)return;
  if(api!=null){
   try{api.StandardInput.Close();}catch{}api.Dispose();api=null;
  }
  port.Enabled=true;copy.Enabled=false;token.Clear();apiSwitch.Text="启动服务";apiStatus.Text="服务已关闭";
 }
 async void ToggleApi(){
  if(api!=null){StopApi();return;}
  apiSwitch.Enabled=false;port.Enabled=false;
  try{
   if(!File.Exists(Path.Combine(Root,@"runtime\Scripts\python.exe")))throw new Exception("请按 README.md 说明运行 setup.ps1 初始化环境。");
   var info=new ProcessStartInfo(Path.Combine(Root,@"runtime\Scripts\python.exe"),"-B -I -X utf8 src\\local_api.py "+(int)port.Value){
    WorkingDirectory=Root,CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true
   };
   info.EnvironmentVariables["TEMP"]=info.EnvironmentVariables["TMP"]=Path.Combine(Root,"temp");
   api=Process.Start(info);
   var instance=api;
   string key=await instance.StandardOutput.ReadLineAsync();
   if(instance!=api)return;
   if(key==null||key.Length!=64)throw new Exception("启动失败，请检查端口占用和运行环境。");
   token.Text=key;copy.Enabled=true;apiSwitch.Text="停止服务";
   apiStatus.Text="运行中    http://127.0.0.1:"+(int)port.Value+"/v1";
   instance.Exited+=(o,e)=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke(new Action(()=>{if(api==instance)StopApi();}));};
   instance.EnableRaisingEvents=true;
  }catch(Exception ex){if(!IsDisposed){StopApi();apiStatus.Text=ex.Message;}}
  finally{if(!IsDisposed)apiSwitch.Enabled=true;}
 }
}
