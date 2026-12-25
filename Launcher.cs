using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Linq;
using P=System.IO.Path;

static class Core {
 public const string Exe="VotV-Win64-Shipping.exe";
 public const string Win=@"VotV\Binaries\Win64";
 public const string Dll=@"Mods\Multivoid\dlls\main.dll";
 public const string Loader="https://thunderstore.io/package/download/Thunderstore/unreal_shimloader/1.1.7/";
 public const string LoaderHash="8deaf2a7246370f4e30f65af37645cdef481a28cb353d7285c3a62576bcba853";
 public const string Repo="https://github.com/GermaValid/Voices_of_the_void_-community-update-";
 public const string Raw="https://raw.githubusercontent.com/GermaValid/";
 public static string Home=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OnyxVotV");
 public static string Game {get{return P.Combine(Home,"WindowsNoEditor");}}
 public static string Bin {get{return P.Combine(Game,Win);}}
 public static string Mod {get{return P.Combine(Bin,Dll);}}
 public static string Saved {get{return P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VotV","Saved");}}
 public static string Hash(string path){
  using(var f=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
 }
 public static void Check(bool yes,string message){if(!yes)throw new IOException(message);}
 public static void Idle(){Check(Process.GetProcessesByName(P.GetFileNameWithoutExtension(Exe)).Length==0,"Сначала закройте игру.");}
 public static string Download(string url,string hash){
  string dest=P.Combine(Home,hash+".zip"),temp=dest+".tmp";
  if(File.Exists(dest)&&Hash(dest)==hash)return dest;
  using(var wc=new WebClient())wc.DownloadFile(url,temp);
  Check(Hash(temp)==hash,"Контрольная сумма архива не совпала. Установка отменена.");
  File.Delete(dest);File.Move(temp,dest);return dest;
 }
 public static string[] Channel(bool hands){
  string[] a;
  using(var wc=new WebClient())a=wc.DownloadString(Raw+"Voices_of_the_void_-community-update-/main/"+(hands?"hands.txt":"channel.txt")).Trim().Replace("\r","").Split('\n');
  Check(a.Length==(hands?5:4)&&Regex.IsMatch(a[0],@"^[\w.-]{1,48}$")&&Regex.IsMatch(a[1],"^[a-f0-9]{40}$")&&a.Skip(2).All(x=>Regex.IsMatch(x,"^[a-f0-9]{64}$")),"Ошибка канала обновления.");
  return a;
 }
 public static void Extract(string archive,string prefix,string target){
  string root=P.GetFullPath(target)+P.DirectorySeparatorChar;
  using(var zip=ZipFile.OpenRead(archive))foreach(var item in zip.Entries){
   if(!item.FullName.StartsWith(prefix,StringComparison.Ordinal)||item.Name=="")continue;
   string rel=item.FullName.Substring(prefix.Length);
   string file=P.GetFullPath(P.Combine(root,rel));
   Check(!rel.Contains(":")&&file.StartsWith(root,StringComparison.OrdinalIgnoreCase),"Недопустимый путь ZIP");
   Directory.CreateDirectory(P.GetDirectoryName(file));item.ExtractToFile(file);
  }
 }
 public static void Copy(string from,string to){
  Directory.CreateDirectory(to);
  foreach(var f in new DirectoryInfo(from).GetFileSystemInfos()){
   Check((f.Attributes&FileAttributes.ReparsePoint)==0,"Ссылка в папке игры: "+f.Name);
   string dst=P.Combine(to,f.Name);
   if(f is DirectoryInfo)Copy(f.FullName,dst);else File.Copy(f.FullName,dst);
  }
 }
 public static void Install(string source,Action<string> say,bool hands=false){
  Idle();
  bool fresh=!Directory.Exists(Game);
  if(fresh){
   source=P.GetFullPath(source).TrimEnd('\\');
   Extras.CheckSource(source);
   string bin=P.Combine(source,Win);
   Check(File.Exists(P.Combine(bin,Exe))&&Directory.Exists(P.Combine(source,@"VotV\Content\Paks")),"Укажите WindowsNoEditor версии 0.9.0n.");
   Check(!Directory.Exists(P.Combine(bin,"Mods"))&&!File.Exists(P.Combine(bin,"dwmapi.dll"))&&!File.Exists(P.Combine(bin,"UE4SS.dll")),"Нужна чистая распакованная игра без загрузчиков.");
  }
  say("Проверка канала GitHub…");
  var a=Channel(hands);
  if(!fresh&&File.Exists(Mod)&&Hash(Mod)==a[3]&&!hands){say("Уже установлена "+a[0]);return;}
  say("Загрузка Multivoid "+a[0]+"…");
  string pkg=Download(Raw+"Multivoid-Enchanced/"+a[1]+"/multivoid.zip",a[2]);
  string tmp=Directory.CreateDirectory(P.Combine(Home,Guid.NewGuid().ToString("N"))).FullName;
  try{
   string unpack=P.Combine(tmp,"bundle");Extract(pkg,"",unpack);
   string dll=P.Combine(unpack,@"mod\dlls\main.dll");
   Check(Hash(dll)==a[3],"Ошибка проверки DLL");
   Hands.Cache(unpack,a);
   if(!fresh&&File.Exists(Mod)&&Hash(Mod)==a[3]){say("Уже установлена "+a[0]);return;}
   File.WriteAllText(P.Combine(Home,a[3]+".version"),a[0]);
   foreach(string n in new[]{"LICENSE","THIRD-PARTY-NOTICES.md","build-info.txt"})File.Copy(P.Combine(unpack,n),P.Combine(Home,n),true);
   if(fresh){
    say("Получение UE4SS…");string loader=Download(Loader,LoaderHash);
    string game=P.Combine(tmp,"game"),bin=P.Combine(game,Win);
    say("Копирование игры в отдельную папку…");Copy(source,game);
    Extract(loader,"UE4SS/",bin);
    Check(File.Exists(P.Combine(bin,"UE4SS.dll"))&&File.Exists(P.Combine(bin,"dwmapi.dll")),"Нет UE4SS");
    Directory.Move(P.Combine(unpack,"mod"),P.Combine(bin,@"Mods\Multivoid"));
    Directory.Move(game,Game);
   }else{
    Idle();Check(File.Exists(Mod),"Файлы установки повреждены. Проверьте папку лаунчера.");
    File.Replace(dll,Mod,Mod+".prev");
   }
   if(!hands)Hands.Remove();
   say("Установлена "+a[0]);
  }finally{Directory.Delete(tmp,true);}
 }
 public static void Rollback(){
  Idle();string old=Mod+".prev";
  Check(File.Exists(old)&&File.Exists(P.Combine(Home,Hash(old)+".version")),"Нет проверенной предыдущей версии.");
  File.Replace(old,Mod,null);
  if(!Hands.Installed())Hands.Remove();
 }
 public static string Version(){
  if(!File.Exists(Mod))return "Игра не установлена";
  string key=P.Combine(Home,Hash(Mod)+".version");
  return File.Exists(key)?"Multivoid  "+File.ReadAllText(key):"DLL изменена • обновите мод";
 }
 public static void Backup(){
  Idle();var dir=P.Combine(Saved,"SaveGames");
  Check(Directory.Exists(dir),"Сохранения VotV не найдены.");
  var path=Directory.CreateDirectory(P.Combine(Home,"Backups")).FullName;
  ZipFile.CreateFromDirectory(dir,P.Combine(path,DateTime.Now.ToString("yyyyMMdd-HHmmss")+".zip"));
 }
 public static void Graphics(string file,bool enable){
  Idle();string bak=file+".onyx-original",stamp=file+".onyx-hash";
  if(!enable){
   Check(File.Exists(stamp)&&File.Exists(bak)&&Hash(file)==File.ReadAllText(stamp),"Нет активного профиля или Engine.ini изменился. Проверьте резервную копию вручную.");
   File.Replace(bak,file,null);File.Delete(stamp);return;
  }
  Check(File.Exists(file)&&!File.Exists(bak)&&!File.Exists(stamp),"Сначала запустите и закройте игру. Если профиль уже включён, сначала восстановите настройки.");
  string text=File.ReadAllText(file);
  Check(!text.Contains("[SystemSettings]"),"В Engine.ini уже есть SystemSettings. Файл сохранён без изменений.");
  string temp=file+".onyx-new";
  File.WriteAllText(temp,text+"\r\n[SystemSettings]\r\nr.MotionBlurQuality=0\r\nr.DepthOfFieldQuality=0\r\nr.SSR.Quality=0\r\nr.Shadow.MaxResolution=1024\r\nr.BloomQuality=2\r\n");
  File.WriteAllText(stamp,Hash(temp));File.Replace(temp,file,bak);
 }
}
class Launcher:Form {
 Color ink=Color.FromArgb(14,22,28),sea=Color.FromArgb(106,234,201),muted=Color.FromArgb(165,188,198);
 Label version,status;
 MonitorSession monitor;
 Panel panel=new Panel();
 bool busy;
 string ini=P.Combine(Core.Saved,@"Config\WindowsNoEditor\Engine.ini");
 Label Line(string t,int y,int size,Color c,int height=30){
  var l=new Label{Text=t,Location=new Point(28,y),Size=new Size(538,height),Font=new Font("Segoe UI",size),ForeColor=c};
  Controls.Add(l);return l;
 }
 void ButtonAt(string t,int x,int y,int w,Action action,bool primary=false){
  var b=new Button{Text=t,Left=x,Top=y,Width=w,Height=46,BackColor=primary?sea:Color.FromArgb(32,48,59),ForeColor=primary?ink:Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;
  b.Click+=(o,e)=>{try{action();}catch(Exception ex){Say(ex.Message);}};panel.Controls.Add(b);
 }
 void Say(string t){if(InvokeRequired){BeginInvoke(new Action<string>(Say),t);return;}status.Text=t;}
 async void Run(Action a){
  busy=true;panel.Enabled=false;Say("Выполняется…");
  try{await Task.Run(a);version.Text=Core.Version();}catch(Exception ex){Say(ex.Message);}
  finally{busy=false;panel.Enabled=true;}
 }
 void Install(bool hands){
  string path=null;
  if(!Directory.Exists(Core.Game)){
   using(var d=new FolderBrowserDialog{Description="Выберите чистую папку WindowsNoEditor игры 0.9.0n. Для копии потребуется место на системном диске.",ShowNewFolderButton=false}){
    if(d.ShowDialog()!=DialogResult.OK)return;path=d.SelectedPath;
   }
  }
  Run(()=>Core.Install(path,Say,hands));
 }
 void Play(bool vr){
  Core.Idle();Core.Check(File.Exists(Core.Mod)&&File.Exists(P.Combine(Core.Home,Core.Hash(Core.Mod)+".version")),"Сначала установите или обновите мод.");
  if(vr){
   if(Hands.Installed())Hands.Enable();
   string cfg=P.Combine(Core.Home,"uevr.txt");
   string path=File.Exists(cfg)?File.ReadAllText(cfg):"";
   if(!File.Exists(path)){
    var answer=MessageBox.Show("Скачать UEVR 1.05 с GitHub praydog? Выберите «Нет», если UEVR уже установлен. После загрузки нажмите «Играть в VR» ещё раз.","UEVR",MessageBoxButtons.YesNoCancel);
    if(answer==DialogResult.Cancel)return;
    if(answer==DialogResult.Yes){
     Run(()=>{Say("Загрузка и проверка UEVR…");File.WriteAllText(cfg,Extras.Uevr());Say("UEVR готов. Нажмите «Играть в VR».");});
     return;
    }
    using(var dlg=new OpenFileDialog{Title="Выберите UEVRInjector.exe",Filter="UEVR|UEVRInjector.exe"}){
     if(dlg.ShowDialog()!=DialogResult.OK)return;
     path=dlg.FileName;File.WriteAllText(cfg,path);
    }
   }
   if(Process.GetProcessesByName("UEVRInjector").Length==0)
    Process.Start(new ProcessStartInfo(path){WorkingDirectory=P.GetDirectoryName(path)});
  }
  var game=Process.Start(new ProcessStartInfo(P.Combine(Core.Bin,Core.Exe)){WorkingDirectory=Core.Bin,UseShellExecute=false});
  monitor.Start(game);
  Say(vr?"В UEVR выберите VotV-Win64-Shipping и нажмите Inject.":"Игра запущена. Сверьте номер сборки с напарником.");
 }
 void Script(){
  using(var dlg=new FolderBrowserDialog{Description="Выберите папку профиля VotV из UEVR → Open Global Dir → VotV-Win64-Shipping"}){
   if(dlg.ShowDialog()!=DialogResult.OK)return;
   Core.Check(P.GetFileName(dlg.SelectedPath).Equals("VotV-Win64-Shipping",StringComparison.OrdinalIgnoreCase),"Выберите профиль VotV-Win64-Shipping.");
   string path=P.Combine(Directory.CreateDirectory(P.Combine(dlg.SelectedPath,"scripts")).FullName,"onyx-precision.lua");
   using(var stream=typeof(Launcher).Assembly.GetManifestResourceStream("precision.lua"))
   using(var output=File.Open(path,FileMode.CreateNew))stream.CopyTo(output);
   Say("Скрипт установлен. Перезагрузите Lua в UEVR. Удерживайте LT для точного управления.");
  }
 }
 public Launcher(){
  Text="Multivoid  /  Community Launcher";Font=new Font("Segoe UI",10);BackColor=ink;
  StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  ClientSize=new Size(590,625);
  Line("V O T V     /     0.9.0n                                     COMMUNITY   •   01",22,10,sea);
  Line("Multivoid",47,27,Color.White,56);
  version=Line(Core.Version(),111,12,muted);
  panel.SetBounds(28,155,536,341);Controls.Add(panel);
  ButtonAt("Играть на ПК",0,0,260,()=>Play(false),true);
  ButtonAt("Играть в VR",272,0,260,()=>Play(true),true);
  ButtonAt("Обычная версия",0,60,260,()=>Install(false));
  ButtonAt("VR-руки • установить",0,284,260,()=>Install(true),true);
  ButtonAt("Папка UEVR",272,284,260,()=>Process.Start(Directory.CreateDirectory(Hands.Profile).FullName));
  ButtonAt("Откатить мод",272,60,260,()=>Run(()=>{Core.Rollback();Say("Восстановлена предыдущая DLL.");}));
  ButtonAt("Профиль RTX 2060",0,116,260,()=>{if(MessageBox.Show("Уменьшить эффекты во всех запусках VotV? Будет сохранена копия Engine.ini.","Профиль графики",MessageBoxButtons.YesNo)==DialogResult.Yes)Run(()=>{Core.Graphics(ini,true);Say("Профиль включён. Проверьте FPS в игре.");});});
  ButtonAt("Вернуть графику",272,116,260,()=>Run(()=>{Core.Graphics(ini,false);Say("Графика восстановлена.");}));
  ButtonAt("Копия сохранений",0,172,260,()=>Run(()=>{Core.Backup();Say("Архив сохранён в папке Backups.");}));
  ButtonAt("Папка лаунчера",272,172,260,()=>Process.Start(Core.Home));
  ButtonAt("Скрипт UEVR",0,228,170,Script);
  ButtonAt("Скачать игру",181,228,170,()=>Process.Start("https://mrdrnose.itch.io/votv"));
  ButtonAt("Инструкция",362,228,170,()=>Process.Start(Core.Repo));
  status=Line(File.Exists(Core.Mod)?"Готово к запуску. Для проверки обновлений нажмите кнопку нужной версии.":"Нажмите «Обычная версия» или «VR-руки • установить». Нужна чистая VotV 0.9.0n.",512,10,sea,65);
  var stats=Line("Мониторинг CPU и памяти начнётся при запуске игры.",583,9,muted);
  monitor=new MonitorSession(t=>stats.Text=t);
  FormClosing+=(o,e)=>{e.Cancel=busy;};
 }
 [STAThread] static int Main(string[] args){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  if(args.Length==1&&args[0]=="--test"){try{Tests.Run();return 0;}catch(Exception ex){Console.WriteLine(ex);return 2;}}
  using(var mutex=new System.Threading.Mutex(false,"Local\\OnyxVotVLauncher")){
   if(!mutex.WaitOne(0))return 1;
   try{Directory.CreateDirectory(Core.Home);Application.EnableVisualStyles();Application.Run(new Launcher());}
   catch(Exception e){MessageBox.Show(e.Message);return 1;}
   finally{mutex.ReleaseMutex();}
  }
  return 0;
 }
}
