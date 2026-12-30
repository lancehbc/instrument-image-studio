using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;

internal sealed class LayoutSpec {
 public int W,H;
 public double X,Y,BoxW,BoxH;
 public bool Jpg,Single;
 public Rectangle Area(){
  int w=Math.Max(1,Math.Min(W,(int)Math.Round(W*BoxW/100)));
  int h=Math.Max(1,Math.Min(H,(int)Math.Round(H*BoxH/100)));
  return new Rectangle(Math.Max(0,Math.Min(W-w,(int)Math.Round(W*X/100-w*.5))),
                       Math.Max(0,Math.Min(H-h,(int)Math.Round(H*Y/100-h*.5))),w,h);
 }
 public Rectangle Place(Size size){
  var a=Area();
  double k=Math.Min((double)a.Width/size.Width,(double)a.Height/size.Height);
  int w=Math.Max(1,Math.Min(a.Width,(int)Math.Round(size.Width*k)));
  int h=Math.Max(1,Math.Min(a.Height,(int)Math.Round(size.Height*k)));
  return new Rectangle(a.X+(a.Width-w)/2,a.Y+(a.Height-h)/2,w,h);
 }
 public static Bitmap Read(string file,bool clean){
  var product=new Product(file,clean);
  return product.Render(0,0);
 }
 static void Scale(Graphics g,Bitmap img,Rectangle dest,Rectangle src){
  using(var attr=new ImageAttributes()){
   attr.SetWrapMode(WrapMode.TileFlipXY);
   g.DrawImage(img,dest,src.X,src.Y,src.Width,src.Height,GraphicsUnit.Pixel,attr);
  }
 }
 public Bitmap Compose(Bitmap bg,Bitmap fg){
  if((long)W*H>32000000)throw new Exception("画布上限为 3200 万像素");
  var canvas=new Bitmap(W,H,PixelFormat.Format24bppRgb);
  try{
   using(var g=Graphics.FromImage(canvas)){
    g.Clear(Color.White);
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.PixelOffsetMode=PixelOffsetMode.Half;
    g.CompositingQuality=CompositingQuality.HighQuality;
    // Fit the complete background. Extend only its outside edge on a wider or taller canvas.
    double k=Math.Min((double)W/bg.Width,(double)H/bg.Height);
    int w=Math.Max(1,(int)Math.Round(bg.Width*k)),h=Math.Max(1,(int)Math.Round(bg.Height*k));
    int x=(W-w)/2,y=(H-h)/2;
    if(w==bg.Width&&h==bg.Height)g.DrawImage(bg,new Rectangle(x,y,w,h),new Rectangle(0,0,w,h),GraphicsUnit.Pixel);
    else Scale(g,bg,new Rectangle(x,y,w,h),new Rectangle(Point.Empty,bg.Size));
    if(w<W||h<H){
     g.InterpolationMode=InterpolationMode.NearestNeighbor;
     if(x>0)g.DrawImage(bg,new Rectangle(0,0,x,H),new Rectangle(0,0,1,bg.Height),GraphicsUnit.Pixel);
     if(x+w<W)g.DrawImage(bg,new Rectangle(x+w,0,W-w-x,H),new Rectangle(bg.Width-1,0,1,bg.Height),GraphicsUnit.Pixel);
     if(y>0)g.DrawImage(bg,new Rectangle(0,0,W,y),new Rectangle(0,0,bg.Width,1),GraphicsUnit.Pixel);
     if(y+h<H)g.DrawImage(bg,new Rectangle(0,y+h,W,H-y-h),new Rectangle(0,bg.Height-1,bg.Width,1),GraphicsUnit.Pixel);
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    }
    if(fg!=null)Scale(g,fg,Place(fg.Size),new Rectangle(Point.Empty,fg.Size));
   }
   return canvas;
  }catch{canvas.Dispose();throw;}
 }
 public int Export(string[] files,Bitmap bg,string dir,IProgress<string> progress){
  Directory.CreateDirectory(dir);
  var jpeg=ImageCodecInfo.GetImageEncoders().First(e=>e.MimeType=="image/jpeg");
  int count=0;
  using(var log=new StreamWriter(new FileStream(Path.Combine(dir,"处理记录.txt"),FileMode.CreateNew),System.Text.Encoding.UTF8)){
   log.WriteLine("画布 {0}×{1}   中心 {2}% {3}%   上限 {4}% × {5}%   清理分离区域 {6}",W,H,X,Y,BoxW,BoxH,Single);
   for(int i=0;i<files.Length;i++){
    string file=files[i],name=Path.GetFileNameWithoutExtension(file);
    if(progress!=null)progress.Report((i+1)+" / "+files.Length+"   "+name);
    string dest=Path.Combine(dir,name+(Jpg?".jpg":".png"));
    string tmp=dest+"."+Guid.NewGuid()+".tmp";
    try{
     using(var fg=Read(file,Single))
     using(var result=Compose(bg,fg)){
      if(Jpg){
       using(var ep=new EncoderParameters(1)){
        ep.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,96L);
        result.Save(tmp,jpeg,ep);
       }
      }else Product.Save(result,tmp);
      File.Move(tmp,dest);
      count++;log.WriteLine(name+"   完成   "+Place(fg.Size));
     }
    }catch(Exception ex){log.WriteLine(name+"   跳过   "+ex.Message);}
    finally{if(File.Exists(tmp))File.Delete(tmp);}
   }
  }
  return count;
 }
}
partial class Studio {
 void BackgroundBatch(){
  using(var win=new BackgroundDialog(list.Items.Cast<FileInfo>().Select(v=>v.FullName).ToArray()))win.ShowDialog(this);
 }
 sealed partial class BackgroundDialog:Form {
  readonly string root=AppDomain.CurrentDomain.BaseDirectory;
  readonly ListBox names=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,DisplayMember="Name"};
  readonly PictureBox preview=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(39,54,68)};
  readonly Label info=Cap(""),title=Cap("");
  readonly NumericUpDown width=Number(1,10000,1000,0),height=Number(1,10000,667,0),
    px=Number(0,100,50,1),py=Number(0,100,58,1),bw=Number(1,100,88,1),bh=Number(1,100,72,1);
  readonly CheckBox cleanOnly=new Toggle{Text="去游离像素",AutoSize=true,Checked=true};
  readonly ComboBox format=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=78};
  Bitmap bg,fg;
  bool busy,setting;
  public BackgroundDialog(string[] files){
   UI.Base(this);Text="批量加背景";Size=new Size(1220,790);
   var table=UI.Grid(new float[]{-1,256},new float[]{62,50,-1,46});Controls.Add(table);
   var bar=UI.Bar();bar.Controls.AddRange(new Control[]{UI.Header("批量加背景"),Btn("添加图片",Choose),Btn("产品文件夹",ChooseFolder),Btn("更换底图",Template),Btn("纯白底图",DefaultTemplate)});
   table.Controls.Add(bar,0,0);
   var save=UI.Bar();save.Controls.Add(UI.B("导出全部",SaveAll,true,216));table.Controls.Add(save,1,0);
   SetupArea(table);
   preview.BackColor=Color.FromArgb(228,231,237);preview.Margin=new Padding(16,0,16,16);
   table.Controls.Add(preview,0,2);
   var panel=UI.Stack(15);
   format.Items.AddRange(new object[]{"PNG","JPG"});format.SelectedIndex=0;
   UI.List(names);names.Size=new Size(204,145);
   title.Width=210;title.Height=32;title.AutoSize=false;title.AutoEllipsis=true;
   panel.Controls.AddRange(new Control[]{UI.Text("背景画布",11,true),title,UI.Row("宽度 px",width),UI.Row("高度 px",height),UI.Row("格式",format),UI.Space(6),UI.Text("放置区域",11,true),Btn("居中布局",()=>Preset(50,58,88,72)),Btn("参考图布局",()=>Preset(42,52.7m,52,58)),UI.Space(5),UI.Row("中心 X %",px),UI.Row("中心 Y %",py),UI.Row("区域宽 %",bw),UI.Row("区域高 %",bh),cleanOnly,UI.Text("产品列表",11,true),names});
   table.Controls.Add(panel,1,1);table.SetRowSpan(panel,2);
   UI.Status(info);table.Controls.Add(info,0,3);table.SetColumnSpan(info,2);

   foreach(var c in new[]{width,height,px,py,bw,bh})c.ValueChanged+=(o,e)=>ShowPreview();
   names.SelectedIndexChanged+=(o,e)=>ReadSelected();cleanOnly.CheckedChanged+=(o,e)=>ReadSelected();
   FormClosing+=(o,e)=>{if(busy)e.Cancel=true;};
   DefaultTemplate();if(files.Length>0)ImportFiles(files);
  }
  public void CancelSelection(){CancelArea();} public void Sync(string[] files){if(!busy)ImportFiles(files);}
  void DefaultTemplate(){LoadTemplate(Path.Combine(root,"背景模板","White_1000x667.png"));Preset(50,58,88,72);}
  void Preset(decimal x,decimal y,decimal w,decimal h){
   setting=true;px.Value=x;py.Value=y;bw.Value=w;bh.Value=h;setting=false;ShowPreview();
  }
  void LoadTemplate(string path){
   try{
    using(var source=new Bitmap(path,true)){
     if(source.Width>10000||source.Height>10000||(long)source.Width*source.Height>32000000)throw new Exception("底图尺寸过大");
     var copy=(Bitmap)source.Clone();
     if(bg!=null)bg.Dispose();bg=copy;
     setting=true;width.Value=bg.Width;height.Value=bg.Height;setting=false;
     title.Text=Path.GetFileName(path);
    }
    ShowPreview();
   }catch(Exception e){info.Text=e.Message;}
  }
  void Template(){using(var d=new OpenFileDialog{Filter="背景图片|*.jpg;*.jpeg;*.png",RestoreDirectory=true})if(d.ShowDialog()==DialogResult.OK)LoadTemplate(d.FileName);}
  void Choose(){using(var d=new OpenFileDialog{Filter="透明产品|*.png",Multiselect=true,RestoreDirectory=true})if(d.ShowDialog()==DialogResult.OK)ImportFiles(d.FileNames);}
  void ChooseFolder(){using(var d=new FolderBrowserDialog{Description="选择透明产品 PNG 所在文件夹",ShowNewFolderButton=false})if(d.ShowDialog()==DialogResult.OK){
   try{ImportFiles(Directory.GetFiles(d.SelectedPath,"*.png"));}catch(Exception e){info.Text=e.Message;}
  }}
  void ImportFiles(string[] files){
   names.Items.Clear();foreach(var f in files.OrderBy(v=>v))names.Items.Add(new FileInfo(f));
   if(files.Length>0)names.SelectedIndex=0;else{ReadSelected();info.Text="当前文件夹没有 PNG";}
  }
  void ReadSelected(){
   if(fg!=null)fg.Dispose();fg=null;
   try{if(names.SelectedIndex>=0)fg=LayoutSpec.Read(((FileInfo)names.SelectedItem).FullName,cleanOnly.Checked);ShowPreview();}
   catch(Exception e){Swap(preview,null);info.Text=e.Message;}
  }
  LayoutSpec Settings(){return new LayoutSpec{W=(int)width.Value,H=(int)height.Value,X=(double)px.Value,Y=(double)py.Value,BoxW=(double)bw.Value,BoxH=(double)bh.Value,Jpg=format.SelectedIndex==1,Single=cleanOnly.Checked};}
  void ShowPreview(){
   if(setting||bg==null)return;UpdateHint();
   try{
    var opt=Settings();
    if(fg==null){Swap(preview,opt.Compose(bg,null));info.Text="请选择透明产品 PNG，或导入整个文件夹。";return;}
    Swap(preview,opt.Compose(bg,fg));
    var r=opt.Place(fg.Size);
    info.Text=String.Format("共 {0} 张    成品 {1} × {2} px    产品 {3} × {4} px    左 {5} px    上 {6} px",names.Items.Count,opt.W,opt.H,r.Width,r.Height,r.X,r.Y);
   }catch(Exception e){Swap(preview,null);info.Text=e.Message;}
  }
  async void SaveAll(){
   if(bg==null||names.Items.Count==0){info.Text="请先选择底图及产品";return;}
   var files=names.Items.Cast<FileInfo>().Select(v=>v.FullName).ToArray();var opt=Settings();
   if((long)opt.W*opt.H>32000000){info.Text="画布上限为 3200 万像素";return;}
   var dir=Path.Combine(root,"背景成品",DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
   busy=true;Enabled=false;
   try{
    IProgress<string> progress=new Progress<string>(s=>info.Text=s);
    int done=await Task.Run(()=>opt.Export(files,bg,dir,progress));
    info.Text="完成 "+done+" 张，跳过 "+(files.Length-done)+" 张";
    MessageBox.Show(info.Text+"\n"+dir+"\n详情见处理记录.txt","批量加背景");
   }catch(Exception e){info.Text=e.Message;}finally{busy=false;Enabled=true;}
  }
  protected override void Dispose(bool disposing){
   if(disposing){Swap(preview,null);if(bg!=null)bg.Dispose();if(fg!=null)fg.Dispose();}
   base.Dispose(disposing);
  }
 }
}




