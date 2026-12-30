using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

sealed class ImageDropZone : Panel {
 bool active; readonly string hover;
 public ImageDropZone(Action browse,Action<string[]> run,string hover){
  this.hover=hover;AllowDrop=true;DoubleBuffered=true;ResizeRedraw=true;
  Cursor=Cursors.Hand;BackColor=Color.White;Margin=Padding.Empty;Dock=DockStyle.Fill;
  AccessibleName="拖入图片或文件夹，或单击选择图片";AccessibleRole=AccessibleRole.PushButton;
  Click+=(s,e)=>browse();
  DragEnter+=(s,e)=>{
   active=e.Data.GetDataPresent(DataFormats.FileDrop);
   e.Effect=active?DragDropEffects.Copy:DragDropEffects.None;Invalidate();
  };
  DragLeave+=(s,e)=>{active=false;Invalidate();};
  DragDrop+=(s,e)=>{
   active=false;Invalidate();
   var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
   if(paths!=null)BeginInvoke(new Action(()=>run(paths)));
  };
 }
 public static string[] Expand(string[] paths){
  return paths.SelectMany(x=>Directory.Exists(x)?Pictures.Files(x):new[]{x})
   .Where(f=>File.Exists(f)&&Pictures.Accept(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);if(Width<50||Height<50)return;
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  int x=Width/2,y=Height/2;
  using(var rect=UI.Round(new Rectangle(2,2,Width-5,Height-5),34))
  using(var fill=new SolidBrush(active?Color.FromArgb(223,237,255):Color.FromArgb(246,249,254)))
  using(var edge=new Pen(active?UI.Blue:Color.FromArgb(162,193,233),1.5f)){
   edge.DashPattern=new float[]{5,4};g.FillPath(fill,rect);g.DrawPath(edge,rect);
  }
  if(Height>=158)using(var p=new Pen(UI.Blue,2.6f)){
   p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
   g.DrawLine(p,x,y-64,x,y-40);
   g.DrawLines(p,new[]{new Point(x-10,y-54),new Point(x,y-64),new Point(x+10,y-54)});
   g.DrawLines(p,new[]{new Point(x-19,y-43),new Point(x-19,y-31),new Point(x+19,y-31),new Point(x+19,y-43)});
  }
  var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine;
  using(var title=UI.FontOf(15,true))TextRenderer.DrawText(g,active?hover:"拖入图片或文件夹",title,new Rectangle(8,y-21,Width-16,40),UI.Ink,flags);
  TextRenderer.DrawText(g,"或点击此处选择图片，支持多选",UI.Default,new Rectangle(8,y+16,Width-16,29),UI.Blue,flags);
  if(Height>=158)using(var small=UI.FontOf(9))TextRenderer.DrawText(g,"JPG  ·  PNG  ·  WebP  ·  HEIC  ·  TIFF  ·  AVIF  等",small,new Rectangle(8,y+44,Width-16,28),UI.Muted,flags);
 }
}
