using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
class Product {
 public int w,h,l,r,t,b,removed,largestRemoved,rows;
 public double angle,error,span;
 public bool valid,opaque;
 public byte[] p;
 public float dpi;
 public string file;
 public static byte[] Pixels(Bitmap im,bool read,byte[] data){
  var rect=new Rectangle(0,0,im.Width,im.Height);
  var d=im.LockBits(rect,read?ImageLockMode.ReadOnly:ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
  try{
   if(d.Stride!=im.Width*4)throw new Exception("位图行距不支持");
   if(read){data=new byte[d.Stride*im.Height];Marshal.Copy(d.Scan0,data,0,data.Length);}
   else Marshal.Copy(data,0,d.Scan0,data.Length);
   return data;
  }finally{im.UnlockBits(d);}
 }
 public Product(string path,bool clean){
  file=path;
  using(var im=Pictures.Load(path)){
   w=im.Width;h=im.Height;dpi=im.HorizontalResolution;
   if((long)w*h>50000000)throw new Exception("超过 5000 万像素");
   p=Pixels(im,true,null);
  }
  int n=w*h;int[] ids=new int[n],q=new int[n];
  int best=0,max=0,id=0;
  for(int i=0;i<n;i++){
   if(ids[i]!=0||p[i*4+3]==0)continue;
   ids[i]=++id;q[0]=i;int count=1;
   for(int j=0;j<count;j++){
    int a=q[j],x=a%w,y=a/w;
    for(int yy=Math.Max(0,y-1);yy<=Math.Min(h-1,y+1);yy++)
    for(int xx=Math.Max(0,x-1);xx<=Math.Min(w-1,x+1);xx++){
     int k=yy*w+xx;
     if(ids[k]==0&&p[k*4+3]>0){ids[k]=id;q[count++]=k;}
    }
   }
   if(count>max){largestRemoved=max;max=count;best=id;}else largestRemoved=Math.Max(count,largestRemoved);
  }
  if(max==0)throw new Exception("图片完全透明");opaque=max==n;
  l=w;r=-1;t=h;b=-1;
  for(int i=0;i<n;i++){
   if(ids[i]==0)continue;
   if(clean&&ids[i]!=best){removed++;p[i*4+3]=0;continue;}
   int x=i%w,y=i/w;
   l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
  }
  if(!opaque)Fit();
 }
 void Fit(){
  int H=b-t+1;
  var pts=new List<PointF>();var widths=new List<int>();
  for(int y=b-H/40;y>=b-H*15/100;y--){
   int a=l,z=r;
   while(a<=r&&p[(y*w+a)*4+3]<128)a++;
   while(z>=l&&p[(y*w+z)*4+3]<128)z--;
   if(z>a){pts.Add(new PointF((a+z)*.5f,y));widths.Add(z-a+1);}
  }
  if(pts.Count<12)return;
  widths.Sort();double m=widths[widths.Count/2];
  pts.RemoveAll(v=>{int a=l,z=r,y=(int)v.Y;
   while(a<=r&&p[(y*w+a)*4+3]<128)a++;
   while(z>=l&&p[(y*w+z)*4+3]<128)z--;
   return Math.Abs(z-a+1-m)>Math.Max(2,m*.15);});
  for(int pass=0;pass<3;pass++){
   rows=pts.Count;if(rows<12)return;
   double x=pts.Average(v=>(double)v.X),y=pts.Average(v=>(double)v.Y);
   double slope=pts.Sum(v=>(v.X-x)*(v.Y-y))/pts.Sum(v=>(v.Y-y)*(v.Y-y));
   Func<PointF,double> residual=v=>v.X-x-slope*(v.Y-y);
   angle=Math.Atan(slope)*180/Math.PI;
   error=Math.Sqrt(pts.Average(v=>Math.Pow(residual(v),2)));
   span=pts.First().Y-pts.Last().Y;
   if(pass<2)pts.RemoveAll(v=>Math.Abs(residual(v))>Math.Max(1.5,error*1.8));
  }
  valid=rows>=H*.085&&span>=H*.10&&m<H*.09&&error<Math.Max(.85,m*.025)&&Math.Abs(angle)<15;
 }
 static double Weight(double d){
  d=Math.Abs(d);return d<1?1+d*d*(1.5*d-2.5):d<2?2+d*(-4+d*(2.5-.5*d)):0;
 }
 static byte Clamp(double x){return (byte)Math.Max(0,Math.Min(255,x+.5));}
 public Bitmap Render(double degrees,int pad){
  double rad=degrees*Math.PI/180,c=Math.Cos(rad),s=Math.Sin(rad);
  int W=r-l+1,H=b-t+1;
  if(Math.Abs(degrees)<.000001)return Crop(p,w,l,t,r,b,pad);
  int ow=(int)Math.Ceiling(W*Math.Abs(c)+H*Math.Abs(s))+10,oh=(int)Math.Ceiling(W*Math.Abs(s)+H*Math.Abs(c))+10;
  byte[] buf=new byte[checked(ow*oh*4)];
  int L=ow,R=-1,T=oh,B=-1;
  double[] wx=new double[4];
  for(int j=0;j<oh;j++)for(int i=0;i<ow;i++){
   double u=i-(ow-1)*.5,v=j-(oh-1)*.5;
   double X=(r+l)*.5+u*c+v*s,Y=(t+b)*.5-u*s+v*c;
   int x=(int)Math.Floor(X),y=(int)Math.Floor(Y);
   if(x<l-2||x>r+1||y<t-2||y>b+1)continue;
   double a=0,red=0,g=0,blue=0;
   for(int k=0;k<4;k++)wx[k]=Weight(X-x+1-k);
   for(int yy=Math.Max(0,y-1);yy<=Math.Min(h-1,y+2);yy++){
    double wy=Weight(Y-yy);
    for(int xx=Math.Max(0,x-1);xx<=Math.Min(w-1,x+2);xx++){
     int pos=(yy*w+xx)*4;
     double f=wx[xx-x+1]*wy*p[pos+3];
     a+=f;blue+=f*p[pos];g+=f*p[pos+1];red+=f*p[pos+2];
    }
   }
   if(a<.5)continue;
   int o=(j*ow+i)*4;
   buf[o]=Clamp(blue/a);buf[o+1]=Clamp(g/a);buf[o+2]=Clamp(red/a);buf[o+3]=Clamp(a);
   L=Math.Min(i,L);R=Math.Max(i,R);T=Math.Min(T,j);B=Math.Max(B,j);
  }
  if(L==0||T==0||R==ow-1||B==oh-1)throw new Exception("旋转边界异常");
  return Crop(buf,ow,L,T,R,B,pad);
 }
 Bitmap Crop(byte[] buf,int stride,int left,int top,int right,int bottom,int pad){
  int W=right-left+1,H=bottom-top+1;
  var result=new Bitmap(W+2*pad,H+2*pad);
  if(dpi>0)result.SetResolution(dpi,dpi);
  byte[] pixels=new byte[checked(result.Width*result.Height*4)];
  for(int j=0;j<H;j++)Buffer.BlockCopy(buf,4*((top+j)*stride+left),pixels,4*((pad+j)*result.Width+pad),W*4);
  Pixels(result,false,pixels);return result;
 }
 public static void Save(Bitmap result,string path){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))result.Save(stream,ImageFormat.Png);
 }
 public double Auto {get{return valid&&Math.Abs(angle)>.05?angle:0;}}
}
