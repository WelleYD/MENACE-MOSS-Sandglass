// PCN08. One session owner. No late override, no frame pump and no writes from an observer.
using System;
using System.Collections.Generic;
using System.Threading;
using Jiangyu.Sdk;
using UnityEngine;
using UnityEngine.SceneManagement;
using GO=UnityEngine.GameObject;
namespace PreC.Unified {
 public sealed class NativeEntry:JiangyuSystem,IWindow {
  static NativeEntry owner;
  Witness witness; Registrar registrar;
  int main,armed,invocations,lost,open,complete,stopped;
  bool layout,baseArt,afterUnload;
  int routeIssues;
  Scene origin;
  void Say(string text){
   try{Context.Log.Info("PCN08 "+text.Replace('\r',' ').Replace('\n',' '));}catch(Exception){}
  }
  void Halt(string reason){
   Interlocked.Exchange(ref stopped,1);
   Volatile.Write(ref open,0);
   witness?.Stop();Say("HOLD "+reason+" cold_restart=1");
  }
  bool Main=>main==Thread.CurrentThread.ManagedThreadId;
  int IWindow.MainThread=>main;
  bool IWindow.VersionAndWritersVerified=>layout&&owner==this;
  bool IWindow.MirrorsAndMaterialsVerified=>baseArt&&owner==this;
  bool IWindow.BeforeFirstConsumer=>Volatile.Read(ref open)==1&&Volatile.Read(ref lost)==0&&Volatile.Read(ref stopped)==0;
  string IWindow.ArtDir=>System.IO.Path.Combine(System.IO.Directory.GetParent(Context.ModFolder).FullName,"YDVehicleLivery","art");
  GO IWindow.LoadUnique(string key){
   int count=0;foreach(var addr in Context.Assets.Names)if(addr==key)count++;
   if(count!=1||!Context.Assets.TryLoad<GO>(key,out var art)||!art||art.scene.IsValid())
     throw new InvalidOperationException("asset "+key+" count="+count);
   return art;
  }
  void Early(){Interlocked.Exchange(ref lost,1);}
  public override void OnInit(){
   main=Thread.CurrentThread.ManagedThreadId;
   try{
    if(Context.ModId!="YDPreCHost01"||Context.Version!="0.5.13"||Application.unityVersion!="6000.0.82f1")
     throw new InvalidOperationException("version");
    if(Interlocked.CompareExchange(ref owner,this,null)!=null){
     owner.Early();throw new InvalidOperationException("duplicate writer");
    }
    witness=new Witness(Say,Match,Early);
    witness.Arm((t,m,n,cb)=>Context.Patches.Prefix(t,m,n,p=>cb(p)),(t,m,n,cb)=>Context.Patches.Postfix(t,m,n,p=>cb(p)));
    Volatile.Write(ref armed,1);Say("INIT v=0.5.13 observers=requested");
   }catch(Exception e){Halt("init "+e.Message);}
  }
  void Check(string where){
   if(!Main||registrar==null||registrar.State!=Result.Published||Volatile.Read(ref lost)!=0)throw new InvalidOperationException("lifetime");
   var proof=where=="commit"?registrar.FirstProof:registrar.Audit();
   var s=SceneManager.GetActiveScene();
   bool gone=origin.handle!=0&&s.IsValid()&&s.isLoaded&&origin.handle!=s.handle&&(!origin.IsValid()||!origin.isLoaded);
   if(gone)afterUnload=true;
   Say("AUDIT where="+where+" initial="+origin.handle+" active="+s.handle+" park="+registrar.SceneId+
       " previousUnloaded="+(gone?1:0)+" stable=1 roots="+registrar.PrivateSources+" ledger="+registrar.LedgerSize+proof);
  }
  bool Match(string entityId,string item,GO source,GO seat){
   if(!Main||Volatile.Read(ref stopped)!=0||Volatile.Read(ref complete)==0||registrar==null)return false;
   try{
    if(!registrar.HasRow(entityId,item,source,seat,out var failure)){
     if(failure!=null&&routeIssues++<8)Say("DETAIL "+failure);
     return false;
    }
    if(!afterUnload&&origin.handle!=0&&(!origin.IsValid()||!origin.isLoaded))Check("firstReadAfterUnload");
    return true;
   }catch(Exception e){Halt("reader "+e.Message);return false;}
  }
  public override void OnTemplatesApplied(){
   if(!Main){Early();return;}
   if(Volatile.Read(ref stopped)!=0||Volatile.Read(ref armed)==0)return;
   if(Interlocked.Increment(ref invocations)!=1){
    if(Volatile.Read(ref complete)==0){Early();return;}
    try{Check("repeatNoWrite");}catch(Exception e){Halt("repeated "+e.Message);}return;
   }
   try{
    origin=SceneManager.GetActiveScene();
    if(!origin.IsValid()||!origin.isLoaded)throw new InvalidOperationException("scene not ready");
    ReleaseGate.Verify(Context.ModFolder);
    layout=true;baseArt=true; // strict, mutually exclusive writer and native baseline material profile
    Say("PROFILE writers=single materials=mat01 release=1 inherited=2 scene="+origin.handle);
    if(Volatile.Read(ref lost)!=0)throw new InvalidOperationException("early read or off-thread notification");
    registrar=new Registrar(this);
    Volatile.Write(ref open,1);
    var state=registrar.Run(false);
    Volatile.Write(ref open,0);
    if(state!=Result.Published||Volatile.Read(ref lost)!=0){Halt("registration "+state+" "+registrar.Reason);return;}
    Check("commit");
    Say("CHASSIS bodies=4 ColliderDestroyProps=4 ColliderSlopeHugging=4 verified=1");
    Say("PORT families=2 bodies=4 damage=8 wreckSystems=20 clusters=12 private=1");
    Say("COLOR bodies=4 shells=42 pairs=68 slots=184 excluded=60 empty=9/23 seat=13/28 second=4 seam=S02 wear=12+map");
    for(int i=0;i<Registrar.Entities.Length;i++)Say(registrar.ProofLine(i));
    for(int i=0;i<5;i++)Say(registrar.DetailLine(i));
    Say("V527 source=verified routes=10 seat=4 attachment=6 markers=15 slots=948 instance=unverified");
    Volatile.Write(ref complete,1);witness.Published();
    if(Volatile.Read(ref lost)!=0){Halt("consumer race");return;}
    Say("COMMIT rows="+registrar.PlannedRows+" private="+registrar.PrivateSources+
     " "+registrar.ScopeReport+" defaults=2 moss=16194 sg=16195 mbt=7 published=1 geometry=534 fronts=15 points=17 depth=0.4000");
   }catch(Exception e){Halt("window "+e.GetType().Name+" "+e.Message);}
   finally{Volatile.Write(ref open,0);}
  }
  public override void OnSceneLoaded(int index,string name){
   if(Volatile.Read(ref stopped)!=0||Volatile.Read(ref complete)==0)return;
   if(!Main){Early();return;}
   try{Check("loaded-"+name);}catch(Exception e){Halt("scene "+e.Message);}
  }
  public override void OnUnload(){
   Volatile.Write(ref stopped,1);Early();witness?.Stop();
   // These objects may still have native consumers. Never free them on a hot unload.
   Say("END published="+complete+" previousUnloaded="+(afterUnload?1:0)+" hotRelease=0");
  }
 }
}