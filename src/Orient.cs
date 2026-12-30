using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;

static class Orient {
 // Largest dark green area in a light studio photograph, evaluated at preview resolution.
 public static int Detect(Bitmap original,out string note){
  int w=320,h=320;
  using(var small=new Bitmap(w,h)){
   using(var g=Graphics.FromImage(small))g.DrawImage(original,0,0,w,h);
   var p=Product.Pixels(small,true,null);
   var mask=new bool[w*h];var q=new int[w*h];
   var regions=new List<Tuple<int,double,double>>();int first=0,second=0;double x=0,y=0;
   for(int i=0;i<mask.Length;i++){
    int b=p[4*i],green=p[4*i+1],r=p[4*i+2];
    mask[i]=p[4*i+3]>200&&green<155&&green>r+5&&green>=b-6;
   }
   for(int i=0;i<mask.Length;i++){
    if(!mask[i])continue;
    int count=1,sx=0,sy=0;q[0]=i;mask[i]=false;
    for(int j=0;j<count;j++){
     int a=q[j]%w,b=q[j]/w;sx+=a;sy+=b;
     for(int v=Math.Max(0,b-1);v<=Math.Min(h-1,b+1);v++)
     for(int u=Math.Max(0,a-1);u<=Math.Min(w-1,a+1);u++){
      int k=v*w+u;if(mask[k]){q[count++]=k;mask[k]=false;}
     }
    }
    if(count>=30)regions.Add(Tuple.Create(count,(sx/(double)count+.5)/w-.5,(sy/(double)count+.5)/h-.5));
    if(count>first){second=first;first=count;x=(sx/(double)count+.5)/w-.5;y=(sy/(double)count+.5)/h-.5;}
    else second=Math.Max(second,count);
   }
   var near=regions.Where(z=>Math.Abs(z.Item2-x)<.22&&Math.Abs(z.Item3-y)<.22).ToList();
   if(near.Count>0){
    first=near.Sum(z=>z.Item1);second=regions.Except(near).Sum(z=>z.Item1);
    x=near.Sum(z=>z.Item2*z.Item1)/first;y=near.Sum(z=>z.Item3*z.Item1)/first;
   }
   note=String.Format("区域 {0}/{1}  中心 {2:F3} {3:F3}",first,second,x+.5,y+.5);
   if(first>2000&&Math.Abs(x)<.11&&Math.Abs(y)<.11){
    // Close-up: look for a continuous darker stem leaving the head toward an edge.
    int[] score=new int[4];
    for(int d=0;d<4;d++)for(int j=90;j<158;j++){
     int dark=0;
     for(int k=-19;k<=19;k++){
      int a=160+(d==1?j:d==3?-j:k),b=160+(d==0?j:d==2?-j:k);
      int off=(b*w+a)*4;
      if(p[off]+p[off+1]+p[off+2]<3*195)dark++;
     }
     if(dark>=3)score[d]++;
    }
    note+="  延伸 "+String.Join("/",score);
    if(score.Max()>50&&score.Count(v=>v>20)==1&&second<first*.35)return 90*Array.IndexOf(score,score.Max());
   }
   if(first<110||second>first*.65||Math.Max(Math.Abs(x),Math.Abs(y))<.11||
     Math.Abs(Math.Abs(x)-Math.Abs(y))<.075)return -1;
   return Math.Abs(x)>Math.Abs(y)?(x<0?90:270):(y<0?0:180);
  }
 }
 // Keep the source colour profile, resolution and descriptive XMP without re-encoding them.
 static IEnumerable<ArraySegment<byte>> Chunks(byte[] bytes){
  for(int i=8;i+12<=bytes.Length;){
   int n=checked(12+bytes[i]*16777216+bytes[i+1]*65536+bytes[i+2]*256+bytes[i+3]);
   yield return new ArraySegment<byte>(bytes,i,n);i+=n;
  }
 }
 static string Tag(ArraySegment<byte> chunk){return Encoding.ASCII.GetString(chunk.Array,chunk.Offset+4,4);}
 static void SavePhoto(Bitmap im,byte[] source,string path,int rotation){
  if(rotation<=0){using(var f=new FileStream(path,FileMode.CreateNew))f.Write(source,0,source.Length);return;}
  im.RotateFlip((RotateFlipType)(rotation/90));
  using(var encoded=new MemoryStream()){
   im.Save(encoded,ImageFormat.Png);
   byte[] data=encoded.ToArray();
   using(var output=new FileStream(path,FileMode.CreateNew)){
    output.Write(data,0,8);
    foreach(var chunk in Chunks(data)){
     string tag=Tag(chunk);
     if(tag!="IHDR"&&tag!="IDAT"&&tag!="IEND")continue;
     output.Write(data,chunk.Offset,chunk.Count);
     if(tag=="IHDR")foreach(var old in Chunks(source)){
      switch(Tag(old)){
       case "iCCP":case "pHYs":case "sRGB":case "gAMA":case "cHRM":case "iTXt":case "tEXt":
        output.Write(source,old.Offset,old.Count);break;
      }
     }
    }
   }
  }
 }
 public static string Root {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"抠图前导出");}}
 public static string NewDir(){return Path.Combine(Root,DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));}
 public static string Process(string file,string dir){
  byte[] bytes=Pictures.Photo(file);string note;int angle;
  using(var input=new MemoryStream(bytes))
  using(var im=new Bitmap(input)){
   if(im.RawFormat.Guid!=ImageFormat.Png.Guid||bytes[24]!=8||(bytes[25]!=2&&bytes[25]!=6)||Chunks(bytes).Any(z=>Tag(z)=="acTL"||Tag(z)=="eXIf"||Tag(z)=="tRNS")){
    angle=-1;note="不支持的格式或含方向元数据";
   }else angle=Detect(im,out note);
   string folder=Path.Combine(dir,angle<0?"待确认":"已旋转");
   Directory.CreateDirectory(folder);
   string path=Path.Combine(folder,Pictures.Output(file));
   string basePath=path;
   for(int serial=2;File.Exists(path);serial++)
    path=Path.Combine(folder,Path.GetFileNameWithoutExtension(basePath)+" ("+serial+").png");
   string tmp=path+"."+Guid.NewGuid()+".tmp";
   try{SavePhoto(im,bytes,tmp,angle);File.Move(tmp,path);}
   finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  return (angle<0?"待确认":"完成")+"\t"+angle+"\t"+note;
 }
 public static string Run(string folder,string dir,IProgress<string> progress){
  return Run(Pictures.Files(folder),dir,progress);
 }
 public static bool Standard(byte[] raw){return !Chunks(raw).Any(z=>Tag(z)=="acTL"||Tag(z)=="eXIf"||Tag(z)=="tRNS");}
 public static string Run(string[] files,string dir,IProgress<string> progress){
  if(files.Length==0)return "所选文件夹没有支持的图片";
  int done=0,review=0,failed=0;
  Directory.CreateDirectory(dir);
  using(var log=new StreamWriter(new FileStream(Path.Combine(dir,"记录.tsv"),FileMode.CreateNew),Encoding.UTF8)){
   log.WriteLine("文件名\t结果\t顺时针度数\t说明");
   foreach(var file in files){
    string name=Path.GetFileName(file);
    if(progress!=null)progress.Report(String.Format("抠图前旋转   {0}/{1}   {2}",done+review+failed+1,files.Length,name));
    string result;
    try{result=Process(file,dir);if(result.StartsWith("完成"))done++;else review++;}
    catch(Exception e){failed++;result="失败\t\t"+e.Message;}
    log.WriteLine(name+"\t"+result);log.Flush();
   }
  }
  return String.Format("完成 {0}   待确认 {1}   失败 {2}\n{3}",done,review,failed,dir);
 }
}
