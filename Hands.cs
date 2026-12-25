using System;
using System.IO;

static class Hands {
 public static string Profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"UnrealVRMod","VotV-Win64-Shipping","plugins");
 public static string Target {get{return Path.Combine(Profile,"OnyxHands.dll");}}
 static string Receipt(string mod){return Path.Combine(Core.Home,mod+".bridge");}
 public static bool Installed(){return File.Exists(Core.Mod)&&File.Exists(Receipt(Core.Hash(Core.Mod)));}
 public static void Cache(string unpack,string[] channel){
  if(channel.Length!=5)return;
  string dll=Path.Combine(unpack,"OnyxHands.dll"),sha=channel[4];
  Core.Check(Core.Hash(dll)==sha,"Повреждён плагин UEVR.");
  File.Copy(dll,Path.Combine(Core.Home,sha+".plugin"),true);
  File.Copy(Path.Combine(unpack,"UEVR-API-LICENSE.txt"),Path.Combine(Core.Home,"UEVR-API-LICENSE.txt"),true);
  File.WriteAllText(Receipt(channel[3]),sha);
 }
 public static void Enable(){
  Core.Idle();
  string sha=File.ReadAllText(Receipt(Core.Hash(Core.Mod)));
  string src=Path.Combine(Core.Home,sha+".plugin");
  Core.Check(Core.Hash(src)==sha,"Переустановите тестовый мод.");
  Directory.CreateDirectory(Profile);
  if(File.Exists(Target)){
   string old=Core.Hash(Target);
   if(old==sha)return;
   Core.Check(File.Exists(Path.Combine(Core.Home,old+".plugin")),"В профиле уже есть другой OnyxHands.dll. Сохраните его в отдельной папке.");
  }
  string temp=Path.Combine(Profile,Guid.NewGuid().ToString("N")+".tmp");
  File.Copy(src,temp);
  if(File.Exists(Target))File.Replace(temp,Target,null);else File.Move(temp,Target);
 }
 public static void Remove(){
  Core.Idle();
  if(!File.Exists(Target))return;
  string old=Core.Hash(Target);
  if(File.Exists(Path.Combine(Core.Home,old+".plugin")))File.Delete(Target);
 }
}
