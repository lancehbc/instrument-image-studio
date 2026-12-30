using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;
partial class Studio:Form {
 ListBox list=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,BorderStyle=BorderStyle.None};
 PictureBox left=new PictureBox(),right=new PictureBox();
 NumericUpDown deg=Number(-90,90,0,3),pad=Number(0,200,2,0),size=Number(300,5000,1200,0),ratio=Number(30,100,85,0);
 CheckBox clean=new Toggle{Text="只保留最大连通主体",Checked=true,AutoSize=true},auto=new Toggle{Text="探杆垂直",Checked=true,AutoSize=true},square=new Toggle{Text="另存方图 PNG + 白底 JPG",AutoSize=true};
 Label status=new Label{AutoSize=true,Padding=new Padding(8)};
 Dictionary<string,double> edits=new Dictionary<string,double>();
 Product current;Point? start;
 Timer timer=new Timer{Interval=160};
 static NumericUpDown Number(int min,int max,int value,int places){
  return new NumericUpDown{Minimum=min,Maximum=max,Value=value,DecimalPlaces=places,Increment=places>0?.1m:1,Width=85};
 }
 static Button Btn(string title,Action action){
  return UI.B(title,action);
 }
 static Label Cap(string s){return new Label{Text=s,AutoSize=true,Padding=new Padding(3,5,0,0)};}
 static void Swap(PictureBox v,Image next){var old=v.Image;v.Image=next;if(old!=null)old.Dispose();}
 public Studio(){
  BuildDesk();
  list.SelectedIndexChanged+=(o,e)=>OpenCurrent();clean.CheckedChanged+=(o,e)=>OpenCurrent();auto.CheckedChanged+=(o,e)=>OpenCurrent();
  timer.Tick+=(o,e)=>{timer.Stop();Preview();};
  deg.ValueChanged+=(o,e)=>{if(current!=null){edits[current.file]=(double)deg.Value;RefreshSoon();}};
  pad.ValueChanged+=(o,e)=>RefreshSoon();
  left.Cursor=Cursors.Cross;left.MouseClick+=(o,e)=>{
   if(current==null)return;
   if(!start.HasValue){start=e.Location;status.Text="请点击轴线另一端";left.Invalidate();return;}
   Point a=start.Value;start=null;left.Invalidate();
   if(Math.Abs(e.Y-a.Y)<10){status.Text="请重新选择两个垂直距离更远的点";return;}
   deg.Value=(decimal)(Math.Atan((e.X-a.X)/(double)(e.Y-a.Y))*180/Math.PI);RefreshSoon();
  };
  left.Paint+=(o,e)=>{if(start.HasValue)e.Graphics.DrawEllipse(Pens.Cyan,start.Value.X-4,start.Value.Y-4,8,8);};
 }
 void RefreshSoon(){timer.Stop();timer.Start();}
 void ResetOne(){if(current!=null){edits.Remove(current.file);OpenCurrent();}}
 void Pick(){using(var d=new OpenFileDialog{Filter="透明图片|*.png",Multiselect=true,RestoreDirectory=true})if(d.ShowDialog()==DialogResult.OK)Import(d.FileNames);}
 void Folder(){using(var d=new FolderBrowserDialog{Description="选择 PNG 文件夹（仅本层）",ShowNewFolderButton=false})if(d.ShowDialog()==DialogResult.OK)Import(Directory.GetFiles(d.SelectedPath,"*.png"));}
 void Import(string[] names){
  if(names.Length==0){status.Text="没有 PNG";return;}
  generation++;empty.Hide();comparison.Show();list.Items.Clear();edits.Clear();list.DisplayMember="Name";
  foreach(var name in names.OrderBy(n=>n))list.Items.Add(new FileInfo(name));
  list.SelectedIndex=0;
 }
 double Rotation(Product a){double d;return edits.TryGetValue(a.file,out d)?d:auto.Checked?a.Auto:0;}
 void OpenCurrent(){
  timer.Stop();start=null;current=null;Swap(left,null);Swap(right,null);
  if(list.SelectedItem==null)return;
  try{
   string f=((FileInfo)list.SelectedItem).FullName;
   var a=new Product(f,clean.Checked);
   using(var im=new Bitmap(f))Swap(left,new Bitmap(im));
   deg.Value=(decimal)Rotation(a);current=a;Preview();
  }catch(Exception ex){status.Text=ex.Message;}
 }
 void Preview(){
  if(current==null)return;
  try{
   var a=current;var pic=a.Render(Rotation(a),(int)pad.Value);Swap(right,pic);
   status.Text=String.Format("{0}/{1}     {2} × {3} px    {4}    去除分离像素 {5}",list.SelectedIndex+1,list.Items.Count,pic.Width,pic.Height,edits.ContainsKey(a.file)?"手动":!auto.Checked?"仅裁切":a.valid?"已拟合探杆":"待确认，暂不旋转",a.removed);
  }catch(Exception ex){Swap(right,null);status.Text=ex.Message;}
 }
 static void Square(Bitmap im,string dir,string name,int side,int pct){
  using(var canvas=new Bitmap(side,side)){
   using(var g=Graphics.FromImage(canvas)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    double k=side*pct/100.0/Math.Max(im.Width,im.Height);
    int w=(int)Math.Round(im.Width*k),h=(int)Math.Round(im.Height*k);
    g.DrawImage(im,new Rectangle((side-w)/2,(side-h)/2,w,h));
   }
   Product.Save(canvas,Path.Combine(dir,"透明方图",name));
   using(var white=new Bitmap(side,side)){
    using(var g=Graphics.FromImage(white)){g.Clear(Color.White);g.DrawImageUnscaled(canvas,0,0);}
    Directory.CreateDirectory(Path.Combine(dir,"白底"));
    using(var stream=new FileStream(Path.Combine(dir,"白底",Path.ChangeExtension(name,".jpg")),FileMode.CreateNew))white.Save(stream,ImageFormat.Jpeg);
   }
  }
 }
 async void Export(){
  if(list.Items.Count==0)return;
  string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"导出",DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
  bool isolate=clean.Checked,vertical=auto.Checked,extra=square.Checked;int margin=(int)pad.Value,side=(int)size.Value,pct=(int)ratio.Value;
  Enabled=false;timer.Stop();int done=0,review=0;
  try{
   Directory.CreateDirectory(dir);
   using(var log=new StreamWriter(Path.Combine(dir,"处理记录.txt"),false,System.Text.Encoding.UTF8)){
    foreach(FileInfo f in list.Items){
     status.Text="正在处理 "+f.Name;
     try{
      double d;bool manual=edits.TryGetValue(f.FullName,out d);
      string note=await Task.Run(()=>{
       var a=new Product(f.FullName,isolate);
       double rot=manual?d:vertical?a.Auto:0;bool check=vertical&&!manual&&!a.valid;
       using(var im=a.Render(rot,margin)){
        Product.Save(im,Path.Combine(dir,check?"待确认":"透明母版",f.Name));
        if(extra&&!check)Square(im,dir,f.Name,side,pct);
       }
       return (check?"待确认":"完成")+"  "+rot.ToString("F4")+"°  分离像素清理 "+a.removed;
      });
      if(note.StartsWith("待确认"))review++;else done++;
      log.WriteLine(f.Name+"  "+note);
     }catch(Exception ex){log.WriteLine(f.Name+"  失败  "+ex.Message);}
    }
   }
   status.Text=String.Format("完成 {0}   待确认 {1}   失败 {2}",done,review,list.Items.Count-done-review);
   MessageBox.Show(status.Text+"\n"+dir,"导出结果");
  }catch(Exception ex){status.Text=ex.Message;}finally{Enabled=true;}
 }
 [STAThread] static void Main(string[] args){
  if(args.Length>0&&args[0]=="--worker"){Worker.Run(args);return;}Application.EnableVisualStyles();var s=new Studio();if(args.Length==1&&args[0]=="--pre"){Application.Run(new PreWindow());return;}
  if(args.Length==2&&args[0]=="--test"){
   s.Import(new[]{args[1]});if(s.right.Image==null)throw new Exception(s.status.Text);
   s.deg.Value=1;s.Preview();s.ResetOne();if(s.edits.Count!=0)throw new Exception();
   Square((Bitmap)s.right.Image,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tests",Guid.NewGuid().ToString()),"test.png",1200,85);
   s.Dispose();return;
  }
  Application.Run(s);
 }
}










