using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Globalization;
using System.Text.RegularExpressions;

static class Extras {
 public static string Uevr(){
  const string url="https://github.com/praydog/UEVR/releases/download/1.05/UEVR.zip";
  string sha;
  using(var wc=new WebClient()){
   var matches=Regex.Matches(wc.DownloadString(url+".sha256").Replace("\0",""),@"(?i)\b[a-f0-9]{64}\b");
   Core.Check(matches.Count==1,"UEVR: не удалось проверить SHA-256.");
   sha=matches[0].Value.ToLowerInvariant();
  }
  string zip=Core.Download(url,sha);
  var dest=Path.Combine(Core.Home,"UEVR-1.05");
  var temp=Path.Combine(Core.Home,Guid.NewGuid().ToString("N"));
  try{
   Core.Extract(zip,"",temp);
   var exe=Directory.GetFiles(temp,"UEVRInjector.exe",SearchOption.AllDirectories).Single();
   string relative=exe.Substring(temp.Length+1);
   if(Directory.Exists(dest)){
    Core.Check(File.Exists(Path.Combine(dest,relative))&&Core.Hash(exe)==Core.Hash(Path.Combine(dest,relative)),"Проверьте папку UEVR-1.05.");
   }else Directory.Move(temp,dest);
   return Path.Combine(dest,relative);
  }finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
 }
 public static void CheckSource(string source){
  Core.Check(!string.Equals(source,Core.Home,StringComparison.OrdinalIgnoreCase)&&
   !Core.Home.StartsWith(source+"\\",StringComparison.OrdinalIgnoreCase),"Выберите только папку игры.");
 }
}
class MonitorSession {
 Timer timer=new Timer{Interval=2000};
 TimeSpan cpu;
 Stopwatch clock=new Stopwatch();
 long previous;
 string log;
 Action<string> show;
 Process process;
 public MonitorSession(Action<string> update){show=update;timer.Tick+=(s,e)=>Tick();}
 public void Start(Process p){
  if(process!=null)process.Dispose();
  process=p;previous=0;cpu=TimeSpan.Zero;
  log=Path.Combine(Core.Home,"session-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".csv");
  File.WriteAllText(log,"elapsed_s,cpu_percent,working_set_mib,private_mib\r\n");
  clock.Restart();timer.Start();
 }
 void Tick(){
  try{
   process.Refresh();
   if(process.HasExited){timer.Stop();show("Отчёт  /  "+Path.GetFileName(log));process.Dispose();process=null;return;}
   var now=clock.ElapsedMilliseconds;
   var used=process.TotalProcessorTime;
   double load=100*(used-cpu).TotalMilliseconds/Math.Max(1L,now-previous)/Environment.ProcessorCount;
   previous=now;cpu=used;
   long rss=process.WorkingSet64/1048576;
   File.AppendAllText(log,string.Format(CultureInfo.InvariantCulture,"{0:F1},{1:F1},{2},{3}\r\n",now/1000.0,load,rss,process.PrivateMemorySize64/1048576));
   show(string.Format("CPU   {0:F1}%      /      RAM   {1} МБ      /      {2:mm\\:ss}",load,rss,clock.Elapsed));
  }catch(Exception){timer.Stop();show("Сбор показателей остановлен.");}
 }
}
