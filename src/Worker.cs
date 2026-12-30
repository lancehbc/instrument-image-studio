using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
class Worker {
 static void Check(bool value){if(!value)throw new ArgumentException();}
 public static void Run(string[] args){
  Environment.ExitCode=1;
  try{
   string root=AppDomain.CurrentDomain.BaseDirectory;
   Check(args.Length==12&&Regex.IsMatch(args[2],@"\A[a-f0-9]{32}\z"));
   Check(Regex.IsMatch(args[3],@"\A[\p{L}0-9_-]{1,64}\z"));
   string src=Path.Combine(root,"AI输入",args[3]);
   string dest=Path.Combine(root,"AI输出",args[2]);Check(!Directory.Exists(dest));
   var files=Directory.GetFiles(src,"*.png").OrderBy(v=>v).ToArray();Check(files.Length>0);
   if(args[1]=="orient"){Orient.Run(src,dest,null);}
   else if(args[1]=="background"){
    var nums=args.Skip(4).Take(6).Select(v=>double.Parse(v,CultureInfo.InvariantCulture)).ToArray();
    Check(nums.All(v=>v>=0&&v<=10000)&&nums[0]>=1&&nums[1]>=1&&nums[0]*nums[1]<=32000000&&nums[4]>=1&&nums[5]>=1&&nums.Skip(2).All(v=>v<=100));
    var layout=new LayoutSpec{W=(int)nums[0],H=(int)nums[1],X=nums[2],Y=nums[3],BoxW=nums[4],BoxH=nums[5],Single=true,Jpg=args[10]=="jpg"};
    using(var b=new Bitmap(Path.Combine(root,"背景模板","White_1000x667.png"),true))layout.Export(files,b,dest,null);
   }else if(args[1]=="trim"){
    int pad=int.Parse(args[11]);Check(pad>=0&&pad<=200);Directory.CreateDirectory(dest);
    using(var log=new StreamWriter(Path.Combine(dest,"处理记录.txt"))){
     foreach(var f in files){
      try{var p=new Product(f,true);using(var result=p.Render(p.Auto,pad))Product.Save(result,Path.Combine(dest,p.valid?"透明母版":"待确认",Path.GetFileName(f)));}
      catch(Exception ex){log.WriteLine(Path.GetFileName(f)+" "+ex.Message);}
     }
    }
   }else return;
   Environment.ExitCode=0;
  }catch{Environment.ExitCode=1;}
 }
}
