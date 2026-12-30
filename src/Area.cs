using System;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;

partial class Studio {
 sealed partial class BackgroundDialog {
  readonly CheckBox showArea=new Toggle{Text="显示区域",AutoSize=true,Checked=true};
  readonly Label sizeHint=Cap("");
  Button draw;
  Rectangle initial,draft;
  Point anchor;
  bool armed;
  const int LeftEdge=1,RightEdge=2,TopEdge=4,BottomEdge=8,MoveBox=16,NewBox=32;
  int drag;
  void SetupArea(TableLayoutPanel table){
   draw=Btn("框选区域",()=>{
    armed=!armed;showArea.Checked=true;UpdateMode();
   });
   var strip=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};
   strip.Controls.AddRange(new Control[]{draw,showArea,sizeHint,Cap("拖框内移动，拖边角缩放")});
   strip.Padding=new Padding(12,3,0,0);table.Controls.Add(strip,0,1);
   showArea.CheckedChanged+=(s,e)=>{if(!showArea.Checked)armed=false;UpdateMode();};
   preview.Paint+=PaintArea;
   preview.MouseDown+=BeginArea;
   preview.MouseMove+=MoveArea;
   preview.MouseUp+=EndArea;
   preview.MouseCaptureChanged+=(s,e)=>{if(!preview.Capture&&drag!=0)CancelArea();};
   KeyPreview=true;
   KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape&&(armed||drag!=0)){CancelArea();e.Handled=true;}};
  }
  void UpdateMode(){
   draw.Text=armed?"取消框选":"框选区域";
   preview.Cursor=armed?Cursors.Cross:Cursors.Default;
   preview.Invalidate();
  }
  void CancelArea(){drag=0;armed=false;preview.Capture=false;UpdateMode();UpdateHint();}
  void UpdateHint(){
   Rectangle a=drag==0?Settings().Area():draft;
   sizeHint.Text=String.Format("左 {0}   上 {1}   区域 {2} × {3} px",a.Left,a.Top,a.Width,a.Height);
  }
  Rectangle Viewport(){
   var im=preview.Image;
   if(im==null)return Rectangle.Empty;
   var s=preview.ClientSize;
   float k=Math.Min((float)s.Width/im.Width,(float)s.Height/im.Height);
   int w=(int)(im.Width*k),h=(int)(im.Height*k);
   return new Rectangle((s.Width-w)/2,(s.Height-h)/2,w,h);
  }
  static int Bound(int n,int low,int high){return Math.Max(low,Math.Min(high,n));}
  Point Canvas(Point pt){
   var v=Viewport();var im=preview.Image;
   return new Point(Bound((int)Math.Round((pt.X-v.X)*(double)im.Width/Math.Max(1,v.Width)),0,im.Width),
                    Bound((int)Math.Round((pt.Y-v.Y)*(double)im.Height/Math.Max(1,v.Height)),0,im.Height));
  }
  Rectangle ScreenArea(Rectangle a){
   var v=Viewport();double kx=(double)v.Width/preview.Image.Width,ky=(double)v.Height/preview.Image.Height;
   return Rectangle.FromLTRB(v.X+(int)Math.Round(a.Left*kx),v.Y+(int)Math.Round(a.Top*ky),
                             v.X+(int)Math.Round(a.Right*kx),v.Y+(int)Math.Round(a.Bottom*ky));
  }
  int Hit(Point p){
   if(preview.Image==null||!showArea.Checked)return 0;
   var a=ScreenArea(Settings().Area());
   if(armed)return Viewport().Contains(p)?NewBox:0;
   if(!Rectangle.Inflate(a,6,6).Contains(p))return Viewport().Contains(p)?NewBox:0;
   int hit=0;
   if(Math.Abs(p.X-a.Left)<=5)hit|=LeftEdge;else if(Math.Abs(p.X-a.Right)<=5)hit|=RightEdge;
   if(Math.Abs(p.Y-a.Top)<=5)hit|=TopEdge;else if(Math.Abs(p.Y-a.Bottom)<=5)hit|=BottomEdge;
   return hit==0?MoveBox:hit;
  }
  void BeginArea(object sender,MouseEventArgs e){
   if(e.Button!=MouseButtons.Left||busy)return;
   drag=Hit(e.Location);if(drag==0)return;
   initial=draft=Settings().Area();anchor=Canvas(e.Location);
   if(drag==NewBox)draft=new Rectangle(anchor,Size.Empty);
   preview.Capture=true;
  }
  void MoveArea(object sender,MouseEventArgs e){
   if(drag==0){
    int h=Hit(e.Location);
    preview.Cursor=h==NewBox?Cursors.Cross:h==MoveBox?Cursors.SizeAll:h==0?Cursors.Default:
      h==1||h==2?Cursors.SizeWE:h==4||h==8?Cursors.SizeNS:h==5||h==10?Cursors.SizeNWSE:Cursors.SizeNESW;
    return;
   }
   Point p=Canvas(e.Location);int dx=p.X-anchor.X,dy=p.Y-anchor.Y;
   int w=preview.Image.Width,hgt=preview.Image.Height;
   if(drag==NewBox)draft=Rectangle.FromLTRB(Math.Min(anchor.X,p.X),Math.Min(anchor.Y,p.Y),Math.Max(anchor.X,p.X),Math.Max(anchor.Y,p.Y));
   else if(drag==MoveBox)draft=new Rectangle(Bound(initial.X+dx,0,w-initial.Width),Bound(initial.Y+dy,0,hgt-initial.Height),initial.Width,initial.Height);
   else{
    int l=initial.Left,t=initial.Top,r=initial.Right,b=initial.Bottom;
    if((drag&LeftEdge)!=0)l=Bound(l+dx,0,r-1);
    if((drag&RightEdge)!=0)r=Bound(r+dx,l+1,w);
    if((drag&TopEdge)!=0)t=Bound(t+dy,0,b-1);
    if((drag&BottomEdge)!=0)b=Bound(b+dy,t+1,hgt);
    draft=Rectangle.FromLTRB(l,t,r,b);
   }
   UpdateHint();preview.Invalidate();
  }
  void EndArea(object sender,MouseEventArgs e){
   if(drag==0||e.Button!=MouseButtons.Left)return;
   MoveArea(sender,e);
   var a=draft;var opt=Settings();
   CancelArea();
   if(a.Width<Math.Ceiling(opt.W*.01)||a.Height<Math.Ceiling(opt.H*.01))return;
   Preset((a.Left+a.Right)*50m/opt.W,(a.Top+a.Bottom)*50m/opt.H,a.Width*100m/opt.W,a.Height*100m/opt.H);
  }
  void PaintArea(object sender,PaintEventArgs e){
   if(preview.Image==null||!showArea.Checked)return;
   var a=ScreenArea(drag==0?Settings().Area():draft);
   var g=e.Graphics;
   using(var outside=new Region(Viewport()))
   using(var shade=new SolidBrush(Color.FromArgb(52,12,30,43)))
   using(var line=new Pen(UI.Blue,2)){
    outside.Exclude(a);g.FillRegion(shade,outside);
    g.DrawRectangle(Pens.White,Rectangle.Inflate(a,1,1));
    line.DashStyle=drag==0?DashStyle.Solid:DashStyle.Dash;g.DrawRectangle(line,a);
    line.DashStyle=DashStyle.Solid;
    for(int i=0;i<3;i++)for(int j=0;j<3;j++){
     if(i==1&&j==1)continue;
     var knob=new Rectangle(a.X+i*a.Width/2-4,a.Y+j*a.Height/2-4,8,8);
     g.FillRectangle(Brushes.White,knob);g.DrawRectangle(line,knob);
    }
   }
  }
 }
}


