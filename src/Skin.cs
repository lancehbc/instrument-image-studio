using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;

static class UI {
 public static Color Ink=Color.FromArgb(28,30,35),Muted=Color.FromArgb(97,104,116),Blue=Color.FromArgb(0,104,222),Paper=Color.FromArgb(245,246,249),Hair=Color.FromArgb(221,225,231),Side=Color.FromArgb(235,238,243);
 public static Font FontOf(float pt=10,bool bold=false){return new Font("Microsoft YaHei UI",pt,bold?FontStyle.Bold:FontStyle.Regular);}
 public static Label Text(string text,float pt=10,bool bold=false,int height=34){
  return new Label{Text=text,Font=FontOf(pt,bold),ForeColor=bold?Ink:Muted,AutoSize=false,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Height=height,Width=206,Margin=new Padding(0)};
 }
 public static Label Header(string t){var l=Text(t,16,true,54);l.AutoSize=true;l.Margin=new Padding(0,8,16,0);return l;}
 public static Control Space(int h){return new Panel{Height=h,Width=1,Margin=Padding.Empty};}
 public static FlowLayoutPanel Stack(int pad=16){
  return new FlowLayoutPanel{Dock=DockStyle.Fill,BackColor=Color.White,Padding=new Padding(pad),WrapContents=false,FlowDirection=FlowDirection.TopDown,AutoScroll=true,Margin=Padding.Empty};
 }
 public static FlowLayoutPanel Bar(){
  return new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true,Padding=new Padding(16,8,0,0),BackColor=Color.White,Margin=Padding.Empty};
 }
 public static Panel Row(string title,Control v){
  var p=new Panel{Width=204,Height=37,Margin=Padding.Empty};
  var l=Text(title);l.Width=108;p.Controls.Add(l);v.Width=92;v.Location=new Point(110,4);p.Controls.Add(v);return p;
 }
 public static TableLayoutPanel Grid(float[] cols,float[] rows){
  var t=new TableLayoutPanel{Dock=DockStyle.Fill,BackColor=Paper,ColumnCount=cols.Length,RowCount=rows.Length,Margin=Padding.Empty};
  foreach(float c in cols)t.ColumnStyles.Add(new ColumnStyle(c>0?SizeType.Absolute:SizeType.Percent,c>0?c:-c));
  foreach(float h in rows)t.RowStyles.Add(new RowStyle(h>0?SizeType.Absolute:SizeType.Percent,h>0?h:-h));
  return t;
 }
 public static void List(ListBox box){
  box.BorderStyle=BorderStyle.None;box.DrawMode=DrawMode.OwnerDrawFixed;box.ItemHeight=34;box.BackColor=Color.White;
  box.DrawItem+=(o,e)=>{
   if(e.Index<0||e.Index>=box.Items.Count)return;
   bool pick=(e.State&DrawItemState.Selected)!=0;
   using(var fill=new SolidBrush(pick?Color.FromArgb(220,235,255):Color.White))e.Graphics.FillRectangle(fill,e.Bounds);
   var r=Rectangle.Inflate(e.Bounds,-8,0);
   TextRenderer.DrawText(e.Graphics,box.GetItemText(box.Items[e.Index]),box.Font,r,pick?Blue:Ink,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
  };
 }
 public static GraphicsPath Round(Rectangle r,int d=16){
  var p=new GraphicsPath();p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 public static SoftButton B(string text,Action act,bool primary=false,int width=0){
  var b=new SoftButton{Text=text,Primary=primary,Width=width>0?width:Math.Max(78,TextRenderer.MeasureText(text,Default).Width+26)};
  b.Click+=(o,e)=>act();return b;
 }
 public static readonly Font Default=FontOf();
 public static void Status(Label l){
  l.AutoSize=false;l.Dock=DockStyle.Fill;l.AutoEllipsis=true;l.TextAlign=ContentAlignment.MiddleLeft;l.ForeColor=Muted;l.Padding=new Padding(14,0,0,0);l.Margin=Padding.Empty;l.BackColor=Color.White;
 }
 public static void Base(Form f){
  f.AutoScaleMode=AutoScaleMode.None;f.BackColor=Paper;f.ForeColor=Ink;f.Font=Default;
 }
 public static void Empty(Graphics g,int x,int y){
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var fill=new SolidBrush(Color.FromArgb(224,235,252)))
  using(var pen=new Pen(Blue,2.6f))
  using(var rr=Round(new Rectangle(x-41,y-36,82,72),34)){
   g.FillPath(fill,rr);
   g.DrawLine(pen,x-15,y-22,x-15,y+14);g.DrawLine(pen,x-15,y+14,x+22,y+14);
   g.DrawLine(pen,x-22,y-14,x+15,y-14);g.DrawLine(pen,x+15,y-14,x+15,y+22);
   g.DrawLines(pen,new[]{new Point(x-10,y+7),new Point(x-3,y),new Point(x+1,y+4),new Point(x+10,y-5)});
  }
 }
}
class SoftButton:Button {
 public bool Primary,Selected;
 public int Nav=-1;
 bool over,down;
 public SoftButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Height=36;Cursor=Cursors.Hand;Margin=new Padding(3,3,4,3);Font=UI.Default;DoubleBuffered=true;}
 protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){over=down=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent==null?Color.White:Parent.BackColor);
  Color bg=Primary?UI.Blue:Nav<0?Color.FromArgb(237,239,243):Selected?Color.FromArgb(206,224,249):UI.Side;
  if(!Enabled)bg=UI.Hair;else if(over||down)bg=ControlPaint.Dark(bg,down?.12f:.025f);
  Color ink=!Enabled?UI.Muted:Primary?Color.White:Selected?Color.FromArgb(0,83,188):UI.Ink;
  using(var rr=UI.Round(new Rectangle(1,1,Width-3,Height-3),16))
  using(var fill=new SolidBrush(bg)){g.FillPath(fill,rr);if(Focused&&ShowFocusCues)g.DrawPath(Pens.DodgerBlue,rr);}
  var r=ClientRectangle;
  if(Nav>=0){
   r.X+=43;r.Width-=46;
   using(var p=new Pen(UI.Blue,1.7f)){
    p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;
    g.TranslateTransform(13,Height/2-10);
    if(Nav==0){g.DrawArc(p,2,2,16,16,225,270);g.DrawLines(p,new[]{new Point(2,1),new Point(2,6),new Point(7,6)});}
    if(Nav==1){g.DrawPolygon(p,new[]{new Point(9,1),new Point(11,7),new Point(17,10),new Point(11,12),new Point(9,19),new Point(7,12),new Point(1,10),new Point(7,7)});g.DrawLine(p,16,1,16,5);g.DrawLine(p,14,3,18,3);}
    if(Nav==2){g.DrawLine(p,4,1,4,16);g.DrawLine(p,4,16,19,16);g.DrawLine(p,1,4,16,4);g.DrawLine(p,16,4,16,19);}
    if(Nav==3){g.DrawRectangle(p,1,3,18,14);g.DrawEllipse(p,5,6,3,3);g.DrawLines(p,new[]{new Point(3,15),new Point(9,11),new Point(11,13),new Point(16,8),new Point(19,11)});}
    if(Nav==4){g.DrawLines(p,new[]{new Point(6,5),new Point(1,10),new Point(6,15)});g.DrawLines(p,new[]{new Point(14,5),new Point(19,10),new Point(14,15)});g.DrawLine(p,12,2,8,18);}
    g.ResetTransform();
   }
  }
  TextRenderer.DrawText(g,Text,Font,r,ink,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|(Nav<0?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
 }
}
class Toggle:CheckBox {
 public Toggle(){Cursor=Cursors.Hand;DoubleBuffered=true;Margin=new Padding(0,2,0,2);}
 public override Size GetPreferredSize(Size s){return new Size(Math.Max(145,TextRenderer.MeasureText(Text,Font).Width+46),31);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
  int y=(Height-18)/2;
  using(var track=UI.Round(new Rectangle(1,y,32,18),18))
  using(var brush=new SolidBrush(Checked?UI.Blue:Color.FromArgb(184,190,200)))g.FillPath(brush,track);
  g.FillEllipse(Brushes.White,Checked?17:3,y+2,14,14);
  TextRenderer.DrawText(g,Text,Font,new Rectangle(41,0,Width-40,Height),Enabled?UI.Ink:UI.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
  if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
 }
}
