using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using F=System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
partial class Widget {
 const string Repo="DarkRafas/codex-weekly-widget";
 const string Releases="https://github.com/"+Repo+"/releases/";
 static readonly Version Current=Version.Parse(typeof(Widget).Assembly.GetName().Version.ToString(3));
 static bool checking,closed;
 public class Asset {
  public string name, browser_download_url, digest;
  public long size;
 }
 public class Release {
  public string tag_name;
  public bool draft,prerelease;
  public Asset[] assets;
 }
 static byte[] Fetch(string url,int limit) {
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  for(int i=0;i<5;i++){
   var uri=new Uri(url);
   if(uri.Scheme!="https" || !uri.IsDefaultPort ||
      !(uri.Host=="api.github.com" || uri.Host=="github.com" || uri.Host=="release-assets.githubusercontent.com"))
    throw new InvalidDataException("Unexpected download host.");
   var req=(HttpWebRequest)WebRequest.Create(uri);
   req.UserAgent="CodexWeeklyWidget/"+Current;
   req.AllowAutoRedirect=false;
   req.Timeout=12000;req.ReadWriteTimeout=12000;
   using(var res=(HttpWebResponse)req.GetResponse()){
    int code=(int)res.StatusCode;
    if(code>=300 && code<400){url=new Uri(uri,res.Headers["Location"]).AbsoluteUri;continue;}
    if(code!=200 || res.ContentLength>limit)throw new InvalidDataException("Invalid response.");
    using(var input=res.GetResponseStream())
    using(var output=new MemoryStream()){
     byte[] buf=new byte[16384];int n;
     while((n=input.Read(buf,0,buf.Length))>0){
      if(output.Length+n>limit)throw new InvalidDataException("Response too large.");
      output.Write(buf,0,n);
     }
     return output.ToArray();
    }
   }
  }
  throw new InvalidDataException("Too many redirects.");
 }
 static Asset Candidate(Release r){
  if(r==null || r.draft || r.prerelease || !Regex.IsMatch(r.tag_name??"",@"\Av[0-9]+\.[0-9]+\.[0-9]+\z") ||
     Version.Parse(r.tag_name.Substring(1))<=Current)return null;
  var a=(r.assets??new Asset[0]).SingleOrDefault(x=>x.name=="CodexWidget.exe");
  if(a==null || a.browser_download_url!=Releases+"download/"+r.tag_name+"/CodexWidget.exe" ||
     a.size<1 || a.size>16777216 || !Regex.IsMatch(a.digest??"",@"\Asha256:[a-fA-F0-9]{64}\z"))
   throw new InvalidDataException("Missing or invalid release metadata.");
  return a;
 }
 static bool Matches(byte[] bytes,Asset a){
  using(var sha=SHA256.Create()){
   string digest="sha256:"+BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
   return bytes.Length==a.size && digest.Equals(a.digest,StringComparison.OrdinalIgnoreCase);
  }
 }
 static void ReplaceAndLaunch(string path,byte[] bytes,Action launch){
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  string backup=path+".previous-"+Guid.NewGuid().ToString("N")+".bak";
  using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   file.Write(bytes,0,bytes.Length);file.Flush(true);
  }
  try{
   File.Move(path,backup);
   try{File.Move(tmp,path);launch();}
   catch{
    if(File.Exists(path) && !File.Exists(tmp))File.Move(path,tmp);
    File.Move(backup,path);throw;
   }
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static void UpdateCheck(bool manual){
  if(checking||closed)return;
  checking=true;
  Task.Run(()=>{
   var bytes=Fetch("https://api.github.com/repos/"+Repo+"/releases/latest",1048576);
   var r=new JavaScriptSerializer().Deserialize<Release>(System.Text.Encoding.UTF8.GetString(bytes));
   return Tuple.Create(r,Candidate(r));
  }).ContinueWith(task=>w.Dispatcher.BeginInvoke(new Action(()=>{
   checking=false;if(closed)return;
   if(task.IsFaulted){
    var err=task.Exception;
    if(manual)MessageBox.Show("Could not verify release details. Try again later.\n"+Releases+"latest","Codex Weekly");
    return;
   }
   var asset=task.Result.Item2;
   if(asset==null){if(manual)MessageBox.Show("No newer stable release found.","Codex Weekly");return;}
   checking=true;
   string tag=task.Result.Item1.tag_name;
   var answer=MessageBox.Show("Download and install "+tag+" from "+Repo+" on GitHub?\n\nInstalled version: "+Current+"\nThe widget will check GitHub's SHA-256 digest, keep a backup and restart. The publisher is not verified by this check.\n\nOnly continue if you trust this repository.","Codex Weekly update",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No);
   if(answer!=MessageBoxResult.Yes||closed){checking=false;return;}
   Task.Run(()=>{
    var data=Fetch(asset.browser_download_url,(int)asset.size);
    if(!Matches(data,asset))throw new InvalidDataException("Checksum mismatch.");
    return data;
   }).ContinueWith(download=>w.Dispatcher.BeginInvoke(new Action(()=>{
    checking=false;if(closed)return;
    try{
     string path=F.Application.ExecutablePath;
     ReplaceAndLaunch(path,download.Result,()=>{
      var embedded=System.Reflection.AssemblyName.GetAssemblyName(path).Version;
      if("v"+embedded.ToString(3)!=tag)throw new InvalidDataException("Version mismatch.");
      if(Process.Start(new ProcessStartInfo(path,"--updated"){UseShellExecute=false})==null)
       throw new IOException("Restart failed.");
     });
     w.Close();
    }catch{MessageBox.Show("Update failed. Check your connection and folder permissions, or download manually from\n"+Releases+"tag/"+tag,"Codex Weekly");}
   })));
  })));
 }
 static bool TestUpdates(){
  var r=new Release{tag_name="v1.0.0"};
  if(Candidate(r)!=null)return false;
  r.tag_name="v"+Current;if(Candidate(r)!=null)return false;
  r.tag_name="v99.0.0";r.prerelease=true;if(Candidate(r)!=null)return false;
  r.prerelease=false;r.draft=true;if(Candidate(r)!=null)return false;
  r.draft=false;
  var a=new Asset{name="CodexWidget.exe",browser_download_url=Releases+"download/"+r.tag_name+"/CodexWidget.exe",size=3,digest="sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"};
  r.assets=new[]{a};
  var data=System.Text.Encoding.ASCII.GetBytes("abc");
  if(Candidate(r)!=a||!Matches(data,a)||Matches(new byte[3],a))return false;
  a.browser_download_url="https://example.org/";
  try{Candidate(r);return false;}catch(InvalidDataException){}
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")));
  string path=Path.Combine(dir.FullName,"test.bin");
  File.WriteAllText(path,"old");
  try{ReplaceAndLaunch(path,data,()=>{throw new IOException();});return false;}catch(IOException){}
  if(File.ReadAllText(path)!="old")return false;
  ReplaceAndLaunch(path,data,()=>{});
  bool ok=File.ReadAllText(path)=="abc"&&File.ReadAllText(dir.GetFiles("*.bak").Single().FullName)=="old";
  foreach(var file in dir.GetFiles())file.Delete();
  dir.Delete();return ok;
 }
}
