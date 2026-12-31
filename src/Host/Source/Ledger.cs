// Only unconsumed template sources are fingerprinted. Never write to a visible instance.
using System;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;
using GO=UnityEngine.GameObject;
using U=UnityEngine.Object;
namespace PreC.Unified {
 public sealed partial class Registrar {
  int persistentScene;
  readonly List<GO> evidenceAssets=new();
  int[] original;
  internal int SceneId=>persistentScene;
  internal int LedgerSize=>original?.Length??0;
  void CaptureDisplay(){
   persistentScene=parking.scene.handle;
   Need(persistentScene!=0 && parking.scene.IsValid(),"no persistent scene");
   Need(evidenceAssets.Count==11,"expected eight inputs and three vanilla sources");
   original=Ledger();
  }
  int[] Ledger(){
   var ids=new List<int>(16384);
   foreach(var source in evidenceAssets){
    Need(source&&!source.scene.IsValid()&&!source.transform.parent,"asset lost");
    DisplayRecord.Add(source,ids);
   }
   foreach(var g in privateSources.Values){
    Need(g&&g.scene.IsValid()&&g.scene.handle==persistentScene,"source scene changed");
    DisplayRecord.Add(g,ids);
   }
   colors.Audit(ids);seam.Audit(ids);
   for(int i=0;i<4;i++)DisplayRecord.Add(colors.BodyAt(i),ids);
   return ids.ToArray();
  }
  void CheckDisplay(){
   Need(parking&&parking.scene.handle==persistentScene,"persistent handle");
   var next=Ledger();
   Need(original.Length==next.Length,"renderer inventory changed");
   for(int i=0;i<next.Length;i++)Need(next[i]==original[i],"source reference changed");
  }
  // Wrapper objects are transient. Every identity check uses live Unity objects and the IL2CPP handle.
  static bool SameLive(GO x,GO y)=>x&&y&&Ref(x,y)&&x==y&&x.GetInstanceID()!=0&&x.GetInstanceID()==y.GetInstanceID();
  // These labels explain managed equality only. They never grant ownership.
  static string Wrapper(GO saved,GO read){
   if(ReferenceEquals(saved,read))return "same";
   try{return EqualityComparer<GO>.Default.Equals(saved,read)?"equal":"rewrapped";}
   catch(Exception){return "unknown";}
  }
  struct RouteCheck {
   internal string stage,owner,item,role,vehicle,step,error,wrapper;
   internal int key;
   internal string Failure=>"route stage="+stage+" vehicle="+vehicle+" role="+role+" owner="+owner+
     " key="+key+" item="+item+" check="+step+" fault="+(error??"mismatch");
  }
  bool Guard(string name,string what,ref RouteCheck r){
   r.step=what+"Lookup";
   Cell found=null;
   foreach(var cell in updates)if(cell.Name==name){
    if(found!=null){r.step=what+"Duplicate";return false;}
    found=cell;
   }
   if(found==null)return false;
   r.step=what+"Applied";if(!found.Applied)return false;
   r.step=what+"Readback";return found.After();
  }
  // Called inside the open transaction or from the published read-only interface below.
  // Only the former can request the complete cross-owner audit without a caller-supplied source.
  bool Inspect(string stage,string id,string item,GO source,GO seat,bool audit,out RouteCheck r){
   r=new RouteCheck{stage=stage,owner=id,item=item,role="unknown",vehicle="unknown",step="thread"};
   try{
    if(Thread.CurrentThread.ManagedThreadId!=window.MainThread)return false;
    r.step="ownerIndex";
    int i=Array.IndexOf(Entities,id);
    if(i<0)return false;
    r.role="player";
    r.vehicle=i==0?"MOSS":i==1?"SG":"MBT";
    int k=r.key=i==0?Moss:i==1?NewSG:7;
    r.step="entity";if(!world.entities.TryGetValue(id,out var entity)||!entity)return false;
    r.step="model";if(!world.models.TryGetValue(Models[i],out var model)||!model)return false;
    r.step="ownerModel";var linked=entity.ModularVehicle;
    if(!linked||linked!=model||!Ref(linked,model))return false;
    r.step="type";if((int)model.Type!=k)return false;
    r.step="item";if(!world.items.TryGetValue(item,out var data)||!data)return false;
    if(!Guard(item,"table",ref r))return false;
    r.step="row";var row=At(data.Setups,k);
    r.step="source";var s=row.StandaloneModel;if(!s)return false;
    if(audit)source=s;
    r.step="sourceMatch";if(!SameLive(s,source))return false;
    r.step="seat";var o=row.OverrideChassisModel;
    if(!o||row.BarrelOnlyModel)return false;
    if(!ReferenceEquals(seat,null)){r.step="seatMatch";if(!SameLive(o,seat))return false;}
    r.step="empty";var roots=entity.Prefabs;
    if(roots==null||roots.Count!=1||!roots[0]||roots[0]==o)return false;
    if(i>=2){
     r.step="stockRoot";return !s.scene.IsValid()&&protectedRoots.TrueForAll(test=>test());
    }
    r.step="bodyPair";if(!colors.Matches(i,roots[0],o))return false;
    if(!Guard(id,"root",ref r))return false;
    r.step="instance";int sid=source.GetInstanceID();
    if(sid==0||!privateSources.TryGetValue(sid,out var saved))return false;
    r.step="live";if(!saved||saved.GetInstanceID()!=sid)return false;
    r.step="pointer";if(!Ref(saved,source))return false;
    r.step="unity";if(saved!=source)return false;
    r.step="parking";if(!parking||parking.activeSelf||parking.scene.handle!=persistentScene)return false;
    r.step="parent";if(source.transform.parent!=parking.transform)return false;
    r.step="active";if(!source.activeSelf||source.activeInHierarchy)return false;
    r.step="scene";if(source.scene.handle!=persistentScene)return false;
    if(audit)r.wrapper=Wrapper(saved,source);
    return true;
   }catch(Exception ex){r.error=ex.GetType().Name;return false;}
  }
  string AuditRoutes(string stage){
   string report=" proof=2";
   string Probe(string id){
    if(!Inspect(stage,id,Long,null,null,true,out var result))throw new InvalidOperationException(result.Failure);
    return result.wrapper;
   }
   report+=" mPlayer="+Probe(Entities[0]);
   report+=" sgPlayer="+Probe(Entities[1]);
   Probe(Entities[2]);
   return report;
  }
  internal string FirstProof {get;private set;}
  internal string Audit(){
   Need(State==Result.Published&&Thread.CurrentThread.ManagedThreadId==window.MainThread,"audit outside lifetime");
   Verify(true);return AuditRoutes("scene");
  }
  public bool MatchesSource(string ownerId,string itemId,GO candidate){
   if(State!=Result.Published||Array.IndexOf(Entities,ownerId) is <0 or >=2)return false;
   return Inspect("source",ownerId,itemId,candidate,null,false,out _);
  }
  internal bool HasRow(string id,string item,GO source,GO seat,out string failure){
   failure=null;
   if(State!=Result.Published||item!=Long)return false;
   if(Inspect("read",id,item,source,seat,false,out var result))return true;
   // An attachment with no seat is a broad probe and may be an unrelated visual.
   if(!ReferenceEquals(seat,null)||result.error!=null)failure=result.Failure;
   return false;
  }
  internal string DetailLine(int i){
   int k=i switch{0=>Moss,1=>NewSG,2=>0,3=>2,4=>7,_=>throw new ArgumentOutOfRangeException(nameof(i))};
   var a=At(world.items[M75].Setups,k);
   var b=At(world.items[AT88].Setups,k);
   return (i<2?"DETAILROUTE":"STOCKDETAIL")+" key="+k+" m75="+a.StandaloneModel.GetInstanceID()+" at88="+b.StandaloneModel.GetInstanceID();
  }
  internal string ProofLine(int i){
   var e=world.entities[Entities[i]];int k=(int)e.ModularVehicle.Type;
   var r=At(world.items[Long].Setups,k);
   return "ROUTE owner="+Entities[i]+" key="+k+" E="+e.Prefabs[0].GetInstanceID()+
    " O="+r.OverrideChassisModel.GetInstanceID()+" S="+r.StandaloneModel.GetInstanceID()+" B=0";
  }
 }
}