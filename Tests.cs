using System;
using System.IO;
using System.Linq;
class Tests {
 public static void Run(){
  Core.Home=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
  Hands.Profile=Path.Combine(Core.Home,"mock-profile");
  string src=Path.Combine(Core.Home,"fixture"),bin=Path.Combine(src,Core.Win);
  Directory.CreateDirectory(bin);Directory.CreateDirectory(Path.Combine(src,@"VotV\Content\Paks"));
  File.WriteAllText(Path.Combine(bin,Core.Exe),"fixture");
  Core.Install(src,Console.WriteLine);
  Core.Check(!File.Exists(Path.Combine(bin,Core.Dll))&&File.Exists(Core.Mod),"source modified");
  string version=Core.Version();
  Core.Check(File.Exists(Extras.Uevr()),"UEVR missing");
  Core.Install(null,Console.WriteLine);
  File.WriteAllText(Core.Mod+".prev","mock");
  File.WriteAllText(Path.Combine(Core.Home,Core.Hash(Core.Mod+".prev")+".version"),"mock");
  Core.Install(null,Console.WriteLine);
  Core.Rollback();
  Core.Check(Core.Version().EndsWith("mock"),"rollback");
  Core.Install(null,Console.WriteLine);
  Core.Check(Core.Version()==version,"update");
  Core.Install(null,Console.WriteLine,true);
  Core.Check(Hands.Installed(),"VR channel missing");
  Hands.Enable();Hands.Enable();
  Core.Check(File.Exists(Hands.Target),"plugin");
  Core.Install(null,Console.WriteLine,true);
  Core.Rollback();
  Core.Check(!File.Exists(Hands.Target)&&Core.Version()==version,"VR rollback");
  var ini=Path.Combine(Core.Home,"Engine.ini");File.WriteAllText(ini,"[Test]");
  Core.Graphics(ini,true);Core.Graphics(ini,false);
  Core.Check(File.ReadAllText(ini)=="[Test]","ini");
  using(var window=new Launcher()){var handle=window.Handle;}
  Console.WriteLine("PASS "+version);
  Directory.Delete(Core.Home,true);
 }
}
