using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
partial class Studio {
 readonly Panel work=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
 readonly Form[] children=new Form[5];
 readonly SoftButton[] navigation=new SoftButton[5];
 Control editor,comparison;
 int generation,transferred=-1;
 int active=2;
 static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
 static void OpenDir(string path){try{Directory.CreateDirectory(path);Process.Start("explorer.exe","\""+path+"\"");}catch(Exception e){MessageBox.Show(e.Message);}}
 void BuildDesk(){
  UI.Base(this);Text="图片裁切摆正";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Size=new Size(1320,840);MinimumSize=new Size(1040,625);StartPosition=FormStartPosition.CenterScreen;
  var area=Screen.PrimaryScreen.WorkingArea;Width=Math.Min(Width,area.Width);Height=Math.Min(Height,area.Height);
  Directory.CreateDirectory(Path.Combine(Root,"temp"));
  var outer=UI.Grid(new float[]{186,-1},new float[]{-1});Controls.Add(outer);
  var rail=UI.Stack(12);rail.BackColor=UI.Side;outer.Controls.Add(rail,0,0);outer.Controls.Add(work,1,0);
  var brand=UI.Text("  图像工作室",14,true,56);brand.Width=158;rail.Controls.Add(brand);
  var label=UI.Text("   处理工具",9,false,38);label.Width=150;rail.Controls.Add(label);
  string[] nav={"方向校正","本地抠图","裁切摆正","批量加背景","本机 API"};
  for(int i=0;i<nav.Length;i++){
   if(i==4){rail.Controls.Add(UI.Space(22));var hint=UI.Text("   连接",9,false,32);hint.Width=150;rail.Controls.Add(hint);}
   int index=i;var b=UI.B(nav[i],()=>SwitchTo(index),false,156);b.Height=41;b.Nav=i;navigation[i]=b;rail.Controls.Add(b);
  }
  rail.Controls.Add(UI.Space(36));
  var open=UI.B("打开工作目录",()=>OpenDir(Root),false,156);rail.Controls.Add(open);
  var foot=UI.Text("   本地处理    ·    2.0",9,false,44);foot.Width=150;rail.Controls.Add(foot);
  editor=BuildEditor();work.Controls.Add(editor);
  navigation[2].Selected=true;Shown+=(s,e)=>navigation[2].Focus();
  FormClosing+=(s,e)=>{
   if(!Enabled||children.Any(c=>c!=null&&!c.Enabled)||children.OfType<PreWindow>().Any(c=>c.Processing)){
    e.Cancel=true;MessageBox.Show("请等待当前处理结束后再关闭。");return;
   }
   StopApi();foreach(var c in children)if(c!=null)c.Close();
  };
  KeyPreview=true;KeyDown+=(s,e)=>{if(active==3&&e.KeyCode==Keys.Escape)((BackgroundDialog)children[3]).CancelSelection();};
 }
 void SwitchTo(int index){
  if(index==active)return;
  if(active==2)editor.Hide();else children[active].Hide();
  if(index==2)editor.Show();
  else{
   if(children[index]==null){
    Form f=index==0?(Form)new PreWindow():index==1?BuildLocal():index==3?(Form)new BackgroundDialog(new string[0]):BuildApi();
    f.TopLevel=false;f.FormBorderStyle=FormBorderStyle.None;f.MinimumSize=Size.Empty;f.Dock=DockStyle.Fill;
    children[index]=f;work.Controls.Add(f);
   }
   if(index==3&&list.Items.Count>0&&transferred!=generation){((BackgroundDialog)children[3]).Sync(Inputs());transferred=generation;}
   children[index].Show();children[index].BringToFront();
  }
  active=index;for(int i=0;i<5;i++){navigation[i].Selected=i==index;navigation[i].Invalidate();}
 }
 string[] Inputs(){return list.Items.Cast<FileInfo>().Select(v=>v.FullName).ToArray();}
 Panel empty;
 Control BuildEditor(){
  var t=UI.Grid(new float[]{-1,256},new float[]{62,-1,44});
  var bar=UI.Bar();bar.Controls.AddRange(new Control[]{UI.Header("裁切摆正"),Btn("添加图片",Pick),Btn("导入文件夹",Folder),Btn("打开导出目录",()=>OpenDir(Path.Combine(Root,"导出")))});
  t.Controls.Add(bar,0,0);
  var export=UI.Bar();export.Controls.Add(UI.B("导出全部",Export,true,216));t.Controls.Add(export,1,0);
  var shelf=UI.Stack(16);t.Controls.Add(shelf,1,1);
  clean.Text="清除游离像素";auto.Text="自动摆正探杆";square.Text="另存透明方图与白底 JPG";
  square.CheckedChanged+=(o,e)=>size.Enabled=ratio.Enabled=square.Checked;size.Enabled=ratio.Enabled=false;
  shelf.Controls.AddRange(new Control[]{UI.Text("主体",11,true,40),clean,auto,UI.Space(9),UI.Row("顺时针 °",deg),UI.Row("留边 px",pad),Btn("重置本张",ResetOne),UI.Space(14),UI.Text("额外导出",11,true,34),square,UI.Space(6),UI.Row("边长 px",size),UI.Row("占比 %",ratio),UI.Space(12),UI.Text("文件列表",11,true,36)});
  UI.List(list);list.Size=new Size(205,155);shelf.Controls.Add(list);
  shelf.Resize+=(o,e)=>list.Height=Math.Max(135,shelf.ClientSize.Height-530);
  var canvas=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};t.Controls.Add(canvas,0,1);
  var boxes=UI.Grid(new float[]{-1,-1},new float[]{44,-1,42});boxes.Padding=new Padding(16,0,16,0);canvas.Controls.Add(boxes);comparison=boxes;boxes.Visible=false;
  int j=0;foreach(var pic in new[]{left,right}){
   var caption=UI.Text(j==0?"原图":"透明母版",10,true,42);caption.Dock=DockStyle.Fill;caption.TextAlign=ContentAlignment.MiddleCenter;
   boxes.Controls.Add(caption,j,0);pic.Dock=DockStyle.Fill;pic.SizeMode=PictureBoxSizeMode.Zoom;pic.BackColor=Color.FromArgb(49,54,63);pic.Margin=new Padding(5,0,5,0);
   var frame=new Panel{Dock=DockStyle.Fill,BackColor=pic.BackColor,Padding=new Padding(12),Margin=new Padding(5,0,5,0)};frame.Controls.Add(pic);boxes.Controls.Add(frame,j++,1);
  }
  var tip=UI.Text("在左图的探杆上依次点两处，即可手动摆正。");tip.Dock=DockStyle.Fill;tip.TextAlign=ContentAlignment.MiddleCenter;
  boxes.Controls.Add(tip,0,2);boxes.SetColumnSpan(tip,2);
  empty=new Panel{Dock=DockStyle.Fill,BackColor=UI.Paper};canvas.Controls.Add(empty);empty.BringToFront();
  empty.Paint+=(s,e)=>{
   int x=empty.Width/2,y=empty.Height/2-76;UI.Empty(e.Graphics,x,y);
   using(var h=UI.FontOf(16,true))TextRenderer.DrawText(e.Graphics,"拖入透明 PNG",h,new Rectangle(0,y+52,empty.Width,40),UI.Ink,TextFormatFlags.HorizontalCenter);
   TextRenderer.DrawText(e.Graphics,"按探杆方向摆正，自动裁去多余透明边缘",UI.Default,new Rectangle(0,y+96,empty.Width,34),UI.Muted,TextFormatFlags.HorizontalCenter);
  };
  var add=UI.B("选择图片",Pick,true,126);empty.Controls.Add(add);
  empty.Resize+=(s,e)=>{add.Location=new Point((empty.Width-126)/2,empty.Height/2+61);empty.Invalidate();};
  foreach(Control drop in new Control[]{empty,left,right,canvas,list}){
   drop.AllowDrop=true;drop.DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
   drop.DragDrop+=(s,e)=>{try{Import(((string[])e.Data.GetData(DataFormats.FileDrop)).SelectMany(x=>Directory.Exists(x)?Directory.GetFiles(x,"*.png"):new[]{x}).Where(x=>x.EndsWith(".png",StringComparison.OrdinalIgnoreCase)).Distinct().ToArray());}catch(Exception ex){status.Text=ex.Message;}};
  }
  UI.Status(status);status.Text="原图只读    ·    导出时保留原始像素尺度";t.Controls.Add(status,0,2);t.SetColumnSpan(status,2);
  return t;
 }
 Form BuildLocal(){
  var f=new Form();UI.Base(f);
  var layout=UI.Grid(new float[]{-1},new float[]{62,-1,52});f.Controls.Add(layout);
  var bar=UI.Bar();bar.Controls.AddRange(new Control[]{UI.Header("本地抠图"),UI.B("选择文件夹并处理",LocalCut,true),Btn("打开结果目录",()=>OpenDir(Path.Combine(Root,"本地抠图")))});
  layout.Controls.Add(bar,0,0);
  var panel=UI.Stack(30);panel.Margin=new Padding(24);
  var heading=UI.Text("从原始照片到透明成品",15,true,48);heading.Width=620;
  var help=UI.Text("选择表头朝上的仪表 PNG。横放的图片请先用「方向校正」。",10,false,42);help.Width=660;
  var explain=UI.Text("先用 IS-Net 检查主体、探杆和尖端。检测异常时，依次尝试两种 BiRefNet 模型。\\n完成后自动摆正，清理游离像素，四周各留 2 px。异常结果单独放入「待确认」。".Replace("\\n","\n"),10,false,66);explain.Width=680;
  var take=UI.B("查看透明成品",()=>{
    string dir=Path.Combine(lastLocal??"","透明PNG");
    if(lastLocal==null||!Directory.Exists(dir)){localStatus.Text="请先完成一批本地抠图。";return;}
    Import(Directory.GetFiles(dir,"*.png"));SwitchTo(2);
  },false,222);
  var progress=new ProgressBar{Width=510,Height=6,Style=ProgressBarStyle.Continuous};localProgress=progress;
  var toBg=UI.B("用成品加背景",()=>{
    string dir=Path.Combine(lastLocal??"","透明PNG");
    if(lastLocal==null||!Directory.Exists(dir)){localStatus.Text="请先完成一批本地抠图。";return;}
    SwitchTo(3);((BackgroundDialog)children[3]).Sync(Directory.GetFiles(dir,"*.png"));
  },false,174);
  var actions=UI.Bar();actions.Dock=DockStyle.None;actions.Size=new Size(530,58);actions.Padding=Padding.Empty;actions.Controls.AddRange(new Control[]{take,toBg});
  var previous=UI.B("使用上次方向校正结果",()=>{
   var dir=Directory.Exists(Orient.Root)?Directory.GetDirectories(Orient.Root).OrderByDescending(v=>v).Select(v=>Path.Combine(v,"已旋转")).FirstOrDefault(v=>Directory.Exists(v)):null;
   if(dir==null){localStatus.Text="还没有已旋转的图片。";return;}
   LocalRun(dir);
  },false,180);bar.Controls.Add(previous);
  panel.Controls.AddRange(new Control[]{heading,help,explain,UI.Space(24),UI.Text("处理进度",11,true),localStatus,progress,UI.Space(28),actions});
  layout.Controls.Add(panel,0,1);
  var msg=UI.Text("    仅处理文件夹第一层    ·    不联网");UI.Status(msg);layout.Controls.Add(msg,0,2);
  return f;
 }
 ProgressBar localProgress;
 string lastLocal;
 Label localStatus=new Label{AutoSize=false,Size=new Size(650,60),ForeColor=UI.Blue,Text="等待选择文件夹",TextAlign=ContentAlignment.MiddleLeft};
}

