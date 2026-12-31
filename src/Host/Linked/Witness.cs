// PCNW01. Passive, session-local evidence. No strong Unity object references are retained, no patch result is written.
using System;
using System.Threading;
using Jiangyu.Sdk;
using UnityEngine;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppMenace.Strategy;
using Box=Il2CppMenace.Items.ItemContainer;
using Entity=Il2CppMenace.Tactical.EntityTemplate;
using Visual=Il2CppMenace.Tactical.EntityVisuals;
using Armory=Il2CppUI.PrefabControllers.ArmoryElement;
using Element=Il2CppMenace.Tactical.Element;
using Item=Il2CppMenace.Strategy.ModularVehicleWeaponTemplate;
using Model=Il2CppMenace.Strategy.ModularVehicleTemplate;
using Row=Il2CppMenace.Strategy.ModularVehicleWeaponSetup;
using GO=UnityEngine.GameObject;
using U=UnityEngine.Object;

namespace PreC.Unified {
 internal sealed class Witness {
  const string Long="mod_weapon.heavy.cannon_long",Socket="chassis_mount_01";
  static readonly string[] E={"player_vehicle.ydmoss_mbt","player_vehicle.ydsandglassg07_mbt","player_vehicle.modular_mbt_battle_tank"};
  static readonly string[] M={"modular_vehicle_ydmoss_display","modular_vehicle_ydsandglassg07_display","modular_vehicle_battle_tank"};
  static readonly string[] Tag={"MOSS","SG","MBT"};
  static readonly int[] K={16194,16195,7};
  readonly Action<string> log;
  readonly Func<string,string,GO,GO,bool> match;
  readonly Action early;
  // 0 unarmed, 1 registration not yet committed, 2 observing, 3 closed.
  int phase,main,sequence,threadFault;
  int topDepth,bodyDepth;
  struct Stamp {
   internal int id,family,entity,model,frame,input,look,src,seat,result;
   internal IntPtr box;
   internal bool valid;
  }
  Stamp body,top,prior,candidate;
  WeakReference<GO> pendingResult,topResult;
  readonly bool[] pairedSeen=new bool[3];
  readonly bool[] seen=new bool[3],full=new bool[3],lookSeen=new bool[3],bodySeen=new bool[3],topSeen=new bool[3];
  int fault;
  internal Witness(Action<string> log,Func<string,string,GO,GO,bool> match,Action early){
   this.log=log??throw new ArgumentNullException(nameof(log));
   this.match=match??throw new ArgumentNullException(nameof(match));
   this.early=early??throw new ArgumentNullException(nameof(early));
  }
  static int Id(U o)=>o?o.GetInstanceID():0;
  static T As<T>(object o)where T:Il2CppObjectBase=>o as T??(o as Il2CppObjectBase)?.TryCast<T>();
  static int Family(Model m)=>m?Array.IndexOf(M,m.GetID()):-1;
  static Entity From(Box c)=>c?.m_ModularVehicle?.m_Template;
  // The original MBT root and its existing rows remain available. Calls on those
  // rows do not consume a pending edit. A lookup of a rebuilt custom row still does.
  static bool Target(Entity e)=>e&&(Array.IndexOf(E,e.GetID()) is 0 or 1||Family(e.ModularVehicle) is 0 or 1);
  void Note(string text){
   try{log("NW n="+(++sequence)+" f="+Time.frameCount+" "+text);}catch(Exception){}
  }
  void Issue(string text){if(fault++<12)Note("HOLD "+text);}
  void Signal(){try{early();}catch(Exception){Interlocked.Exchange(ref threadFault,1);}}
  internal void Arm(Action<string,string,int,Action<PatchInfo>> prefix,Action<string,string,int,Action<PatchInfo>> postfix){
   if(prefix==null||postfix==null||Interlocked.CompareExchange(ref phase,1,0)!=0)throw new InvalidOperationException("NW registration");
   main=Thread.CurrentThread.ManagedThreadId;
   try{
    string a=typeof(Item).FullName,b=typeof(Visual).FullName,c=typeof(ModularVehicleSystem).FullName;
    prefix(a,nameof(Item.GetSetup),1,p=>Observe(0,p));prefix(b,nameof(Visual.DetermineArmorPrefab),7,p=>Observe(1,p));
    prefix(c,nameof(ModularVehicleSystem.VisuallyMountWeapons),2,p=>Observe(2,p));
    postfix(a,nameof(Item.GetSetup),1,p=>Observe(3,p));postfix(b,nameof(Visual.DetermineArmorPrefab),7,p=>Observe(4,p));
    postfix(c,nameof(ModularVehicleSystem.VisuallyMountWeapons),2,p=>Observe(5,p));
    postfix(c,nameof(ModularVehicleSystem.AttachPrefab),3,p=>Observe(6,p));
   }catch{Stop();throw;}
  }
  internal void Published(){
   if(Thread.CurrentThread.ManagedThreadId!=main||Interlocked.CompareExchange(ref phase,2,1)!=1)
    throw new InvalidOperationException("NW phase");
   Note("PUBLISHED");
  }
  internal void Stop(){Interlocked.Exchange(ref phase,3);body=top=prior=candidate=default;pendingResult=topResult=null;topDepth=bodyDepth=0;}
  bool Relevant(int channel,PatchInfo p){
   if(channel==0){
    var m=As<Model>(p.Args[0]);var item=As<Item>(p.Instance);
    if(!m)return false;
    return Family(m) is 0 or 1||!item||Registrar.ReplacesInput(item.GetID(),(int)m.Type);
   }
   return Target(channel==1?As<Entity>(p.Args[0]):From(As<Box>(p.Args[0])));
  }
  void Observe(int channel,PatchInfo p){
   int state=Volatile.Read(ref phase);
   if(state!=1&&state!=2)return;
   // Never inspect a Unity or IL2CPP object off the owner's thread.
   if(Thread.CurrentThread.ManagedThreadId!=main){
    if(state==1&&channel<3)Signal();
    else if(state==2)Interlocked.Exchange(ref threadFault,1);
    return;
   }
   if(state==1){
    if(channel<3){
     bool relevant=true;
     try{relevant=Relevant(channel,p);}catch(Exception){}
     if(relevant){Signal();if(fault++<3)Note("EARLY "+(channel==0?"LOOK":channel==1?"BODY":"TOP"));}
    }
    return;
   }
   if(Interlocked.Exchange(ref threadFault,0)!=0)Issue("thread gap");
   try{
    switch(channel){
     case 0:break; // The actual row is observable at the return boundary.
     case 1:Enter(p,false);break;
     case 2:Enter(p,true);break;
     case 3:Look(p);break;
     case 4:Leave(p,false);break;
     case 5:Leave(p,true);break;
     case 6:Attached(p);break;
    }
   }catch(Exception e){
    top.valid=body.valid=prior.valid=candidate.valid=false;pendingResult=topResult=null;Issue("tap="+channel+" "+e.GetType().Name);
   }
  }
  void Enter(PatchInfo p,bool isTop){
   if(isTop){
    if(++topDepth!=1){top.valid=candidate.valid=prior.valid=false;topResult=pendingResult=null;Issue("nested TOP");return;}
    // A completed BODY can be consumed by one TOP call only, including an unrelated or failed one.
    top=default;candidate=prior;topResult=pendingResult;prior=default;pendingResult=null;
   }else{
    prior=default;pendingResult=null;
    if(topDepth>0){candidate=default;topResult=null;}
    if(++bodyDepth!=1){body.valid=false;Issue("nested BODY");return;}
    body=default;
   }
   var box=As<Box>(p.Args[isTop?0:4]);
   var e=isTop?From(box):As<Entity>(p.Args[0]);if(!e)return;
   int i=Array.IndexOf(E,e.GetID());if(i<0)return;
   var m=e.ModularVehicle;
   if(Family(m)!=i||(int)m.Type!=K[i]){Issue(Tag[i]+" model mismatch");return;}
   var s=new Stamp{id=++sequence,family=i,entity=Id(e),model=Id(m),frame=Time.frameCount,
    box=box==null?IntPtr.Zero:box.Pointer,valid=true};
   if(isTop){
    s.input=Id(As<Transform>(p.Args[1]));top=s;
    if(!topSeen[i]){topSeen[i]=true;Note("TOP "+Tag[i]+" call="+s.id+" input="+s.input+" e="+s.entity);}
   }else body=s;
  }
  void Look(PatchInfo p){
   var item=As<Item>(p.Instance);if(!item||item.GetID()!=Long)return;
   var model=As<Model>(p.Args[0]);int i=Family(model);if(i<0)return;
   var r=As<Row>(p.Result);
   if(p.IsResultOverridden||r==null||(int)model.Type!=K[i]||(int)r.Vehicle!=K[i]||!r.StandaloneModel||
      !r.OverrideChassisModel||r.BarrelOnlyModel||!match(E[i],Long,r.StandaloneModel,r.OverrideChassisModel)){
    body.valid=false;Issue(Tag[i]+" LOOK mismatch");return;
   }
   int s=Id(r.StandaloneModel),o=Id(r.OverrideChassisModel);
   if(bodyDepth==1&&body.valid&&body.family==i&&body.model==Id(model)){
    if(body.look!=0&&(s!=body.src||o!=body.seat)){body.valid=false;Issue("ambiguous LOOK");return;}
    body.look++;body.src=s;body.seat=o;
   }
   if(!lookSeen[i]){lookSeen[i]=true;Note("LOOK "+Tag[i]+" key="+K[i]+" item="+Long+" S="+s+" O="+o);}
  }
  void Leave(PatchInfo p,bool isTop){
   if(isTop){
    if(topDepth>0&&--topDepth==0){top=prior=candidate=default;topResult=pendingResult=null;}
    return;
   }
   if(bodyDepth==0||--bodyDepth!=0)return;
   var b=body;body=prior=default;pendingResult=null;
   if(!b.valid||p.IsResultOverridden||b.entity!=Id(As<Entity>(p.Args[0])))return;
   var result=As<GO>(p.Result);b.result=Id(result);
   if(b.result==0||b.frame!=Time.frameCount||b.box==IntPtr.Zero)return;
   if(b.look!=0&&b.seat!=b.result){Issue(Tag[b.family]+" BODY result mismatch");return;}
   prior=b;pendingResult=new WeakReference<GO>(result);
   if(b.look!=0&&!bodySeen[b.family]){bodySeen[b.family]=true;Note("BODY "+Tag[b.family]+" call="+b.id+" O="+b.result+" S="+b.src);}
  }
  static Transform Unique(Transform t,string path){
   foreach(string name in path.Split('/')){
    Transform child=null;
    for(int j=0;j<t.childCount;j++){var c=t.GetChild(j);if(c.name!=name)continue;if(child)return null;child=c;}
    if(!child)return null;t=child;
   }
   return t;
  }
  static Transform Owner(Transform input,int id,out string scene){
   scene="armory";
   var arms=input.GetComponentsInParent<Armory>(true);var maps=input.GetComponentsInParent<Element>(true);
   if(arms.Length+maps.Length!=1)return null;
   if(arms.Length==1)return Id(arms[0].m_Template)==id?arms[0].transform:null;
   scene="map";var obj=maps[0].GetEntity();
   return obj!=null&&Id(obj.GetTemplate())==id?maps[0].transform:null;
  }
  void Attached(PatchInfo p){
   if(topDepth!=1||!top.valid||top.frame!=Time.frameCount)return;
   int i=top.family;
   var s=As<GO>(p.Args[1]);if(!s||!match(E[i],Long,s,null))return;
   if(p.Args[2] is not string point||point!=Socket){Issue(Tag[i]+" socket argument expected="+Socket);return;}
   var input=As<Transform>(p.Args[0]);var result=As<Transform>(p.Result);
   if(!input||!result||p.IsResultOverridden||Id(input)!=top.input||result==s.transform){
    Issue(Tag[i]+" source or input mismatch");return;
   }
   var owner=Owner(input,top.entity,out string context);
   string path=i==1?"rotator/mesh/"+Socket:"rotator/mesh/pv_mbt_chassis/Root/Chassis/"+Socket;
   var socket=Unique(input,path);
   string broken=!owner?"owner":!socket?"socket="+path:!owner.gameObject.scene.IsValid()?"scene":
     !input.IsChildOf(owner)?"owner/input":result.parent!=socket?"socket/parent":
     result.gameObject.scene.handle!=owner.gameObject.scene.handle?"scene/owner":
     socket.childCount!=1||socket.GetChild(0)!=result?"socket/child":null;
   if(broken!=null){Issue(Tag[i]+" tree="+broken+" input="+Id(input)+" src="+Id(s)+" top="+Id(result));return;}
   var evidence=candidate;
   bool same=evidence.valid&&evidence.family==i&&evidence.entity==top.entity&&evidence.model==top.model&&evidence.box==top.box&&evidence.frame==top.frame;
   bool linked=same&&evidence.look>0&&evidence.src==Id(s)&&evidence.result==evidence.seat;
   bool paired=linked||(same&&evidence.look==0&&topResult!=null&&topResult.TryGetTarget(out var o)&&o&&
     Id(o)==evidence.result&&match(E[i],Long,s,o));
   if(seen[i]&&(!linked||full[i])&&(!paired||pairedSeen[i]))return;
   var frame=Unique(result,"pf_turret_mbt_dummy/pv_turret_mbt/Root/Yaw");
   if(!frame){Issue(Tag[i]+" upper=pf_turret_mbt_dummy/pv_turret_mbt/Root/Yaw");return;}
   int a=0,b=0;
   for(int j=0;j<frame.childCount;j++){
    var x=frame.GetChild(j);var n=x.name;
    if(n=="V3_MOSS_Shell"||n=="V3_MOSS_Shell(Clone)")a++;
    if(n=="V3_SG_Shell"||n=="V3_SG_Shell(Clone)")b++;
   }
   var views=result.GetComponentsInChildren<Renderer>(true);int on=0;
   for(int k=0;k<views.Length;k++)if(views[k].enabled)on++;
   var actor=result.GetComponentsInChildren<Animator>(true);
   bool shape=a==(i==0?1:0)&&b==(i==1?1:0)&&views.Length==(i==2?15:19)&&on==(i==2?15:7)&&
      result.GetComponentsInChildren<LODGroup>(true).Length==(i==2?4:5)&&actor.Length==2;
   Note((shape?"ATTACH ":"HOLD shape ")+Tag[i]+" "+context+" key="+K[i]+" topCall="+top.id+
     " bodyCall="+(paired?evidence.id:0)+" e="+top.entity+" model="+top.model+" scene="+owner.gameObject.scene.handle+
     " owner="+Id(owner)+" input="+Id(input)+" socket="+Id(socket)+" top="+Id(result)+" S="+Id(s)+
     " O="+(paired?evidence.result:0)+" linked="+(linked?1:0)+" paired="+(paired?1:0)+" shells="+a+"/"+b+" draw="+views.Length+"/"+on+
     " active="+(result.gameObject.activeInHierarchy?1:0)+" anim="+actor.Length+" first="+(!seen[i]?1:0));
   seen[i]=true;if(shape&&paired)pairedSeen[i]=true;if(linked&&shape)full[i]=true;
  }
 }
}