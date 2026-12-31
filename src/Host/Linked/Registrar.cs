using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Il2CppMenace.Strategy;
using Row=Il2CppMenace.Strategy.ModularVehicleWeaponSetup;
using GO=UnityEngine.GameObject;
using U=UnityEngine.Object;
using Table=Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppMenace.Strategy.ModularVehicleWeaponSetup>;
using Roots=Il2CppSystem.Collections.Generic.List<UnityEngine.GameObject>;
namespace PreC.Unified {
 public interface IWindow {
  // Owned by one verified, early caller. Check against full release manifest, not the clock.
  int MainThread {get;}
  bool VersionAndWritersVerified {get;}
  bool BeforeFirstConsumer {get;}
  bool MirrorsAndMaterialsVerified {get;}
  string ArtDir {get;}
  GO LoadUnique(string address);
 }
 public enum Result { New, PreparedOnly, Published, Unchanged, Rejected, Restored, ColdRestartRequired }
 public sealed partial class Registrar {
  readonly IWindow window;
  World world;
  GO parking;
  readonly Dictionary<int,GO> privateSources=new();
  readonly List<Cell> updates=new();
  readonly List<Func<bool>> protectedRoots=new();
  readonly List<Func<bool>> baseline=new();
  int busy,interrupted;
  public Result State {get;private set;}
  public string Reason {get;private set;}="";
  public int PlannedRows {get;private set;}
  internal string ScopeReport=>"scope=RC2 tables="+world.order.Count+" trackedModels="+world.models.Count+
   " extraModels="+world.extraModels+" extraWeapons="+world.extraItems+" passThrough="+world.passThrough;
  public int PrivateSources => privateSources.Count;
  public Registrar(IWindow verifiedWindow){window=verifiedWindow??throw new ArgumentNullException(nameof(verifiedWindow));}
  sealed class Cell {
   internal string Name;
   internal Func<bool> Before,After,PriorIntact=()=>true;
   internal Action Put,Undo;
   internal bool Applied;
   internal bool Current()=>Applied?After():Before();
  }
  bool Ready()=>Thread.CurrentThread.ManagedThreadId==window.MainThread&&window.VersionAndWritersVerified&&
    window.MirrorsAndMaterialsVerified&&window.BeforeFirstConsumer&&Volatile.Read(ref interrupted)==0;
  static Row NewRow(Row old,int key,GO s,GO o,GO b){
   var r=Activator.CreateInstance<Row>();Need(r!=null&&!Ref(r,old)&&r.Pointer!=IntPtr.Zero,"row allocation");
   r.Vehicle=checked((ModularVehicleType)key);r.HeavyWalkerSlot=old.HeavyWalkerSlot;
   r.StandaloneModel=s;r.OverrideChassisModel=o;r.BarrelOnlyModel=b;
   Need((int)r.Vehicle==key&&old.HeavyWalkerSlot==r.HeavyWalkerSlot&&Same(s,r.StandaloneModel)&&
        Same(o,r.OverrideChassisModel)&&Same(b,r.BarrelOnlyModel),"row readback");
   return r;
  }
  void Snapshot(){
   foreach(string id in world.order){
    var owner=world.items[id];var snap=new Stamp(owner.Setups);
    baseline.Add(()=>snap.Check(owner.Setups));
   }
   foreach(var p in world.entities){
    var e=p.Value;var a=e.Prefabs;var o=a[0];
    Func<bool> test=()=>Ref(a,e.Prefabs)&&a.Count==1&&Same(a[0],o);
    baseline.Add(test);
    if(p.Key==Entities[2])protectedRoots.Add(test);
   }
   for(int i=0;i<2;i++){var m=world.models[Models[i]];baseline.Add(()=>(int)m.Type==7);}
  }
  void BindRoot(string id,GO next){
   var e=world.entities[id];var prev=e.Prefabs;var first=prev[0];var repl=new Roots();repl.Add(next);
   Need(!Ref(prev,repl)&&repl.Count==1&&Same(repl[0],next),"root isolation");
   updates.Add(new Cell{Name=id,PriorIntact=()=>prev.Count==1&&Same(first,prev[0]),Before=()=>Ref(prev,e.Prefabs)&&prev.Count==1&&Same(first,prev[0]),
    After=()=>Ref(repl,e.Prefabs)&&repl.Count==1&&Same(next,repl[0]),Put=()=>e.Prefabs=repl,Undo=()=>e.Prefabs=prev});
  }
  GO Remember(GO x,GO stock){
   Need(x&&x!=stock&&x.transform.parent==parking.transform&&x.activeSelf&&!x.activeInHierarchy&&
     x.GetInstanceID()!=0&&x.Pointer!=IntPtr.Zero&&!privateSources.ContainsKey(x.GetInstanceID()),"private source ownership");
   scope.Accept(x,stock);privateSources.Add(x.GetInstanceID(),x);return x;
  }
  ProofOwnership scope;
  readonly PCM.ColorBank colors=new();
  readonly Seam06 seam=new();
  void CheckTree(){
   scope.CheckTree();
   Need(parking&&parking.transform.childCount==PrivateSources&&scope.CreatedRoots==PrivateSources&&
     scope.Accepted==PrivateSources&&scope.Retired==0,"source count");
   foreach(var p in privateSources){
    var o=p.Value;
    Need(o&&o.GetInstanceID()==p.Key&&o.transform.parent==parking.transform&&o.activeSelf&&!o.activeInHierarchy,"source lost");
   }
  }
  void Prepare(){
   Need(Ready(),"window closed");
   world=new World();world.Validate();Snapshot();
   var loaded=new HashSet<int>();
   GO Load(string address){
    var obj=window.LoadUnique(address);Asset(obj,address);
    evidenceAssets.Add(obj);Need(loaded.Add(obj.GetInstanceID()),"asset alias "+address);return obj;
   }
   var empty=new[]{Load("v3w02/moss/empty"),Load("v3w02/sg/empty")};
   var seat=new[]{Load("v3w02/moss/seat"),Load("v3w02/sg/seat")};
   var shell=new[]{Load("v3/moss/shell"),Load("v3/sg/shell")};
   var artM=Load("assets/v2/v2_m75_detail.prefab");var artG=Load("assets/v2/v2_at88_detail.prefab");
   for(int i=0;i<2;i++)PreC.F01.Receiver.Validate(Cars[i],empty[i],seat[i],shell[i]);
   scope=ProofOwnership.Open();parking=scope.Parking.gameObject;U.DontDestroyOnLoad(parking);
   Need(!parking.activeSelf&&!parking.transform.parent,"parking");
   colors.Prepare(window.ArtDir,parking.transform,empty,seat,shell,new[]{artM,artG},new[]{world.entities[Entities[2]].Prefabs[0],At(world.items[Long].Setups,7).OverrideChassisModel});
   var basis=world.items[Long].Setups;var stock=At(basis,7).StandaloneModel;
   evidenceAssets.Add(world.entities[Entities[2]].Prefabs[0]);
   evidenceAssets.Add(At(basis,7).OverrideChassisModel);evidenceAssets.Add(stock);
   var appended=new HashSet<IntPtr>();
   foreach(string id in world.order){
    Need(Ready(),"window lost "+id);
    bool custom=OwnWeapon(id);
    var art=id==M75?artM:artG;
    var owner=world.items[id];var prev=owner.Setups;
    var row7=At(custom?basis:prev,7);var source=row7.StandaloneModel;
    bool light=id.StartsWith("mod_weapon.light.",StringComparison.Ordinal);
    Need(source&&!row7.BarrelOnlyModel&&(light?!row7.OverrideChassisModel:row7.OverrideChassisModel!=null),"MBT schema");
    var rows=new Row[prev.Length+2];
    for(int n=0;n<prev.Length;n++){
     var old=prev[n];int key=(int)old.Vehicle;
     // Preserve the order and references in this owner's own table, including
     // third-party extensions. The donor supplies only our four inherited routes.
     if(!custom||!DetailKey(key)){rows[n]=old;continue;}
     old=At(basis,key);
     GO origin=old.StandaloneModel;
     if(key!=6){
      Need((key==0||key==2||key==7)&&origin&&!old.BarrelOnlyModel,"custom base type");
      scope.BeginCase();
      var upper=CustomArt.PrepareLocal(id,key,origin,art,parking.transform,key==7?null:stock,out var detail);
      origin=Remember(upper,origin);
      colors.Detail(key,id==M75?0:1,upper,detail);
     }
     rows[n]=NewRow(old,key,origin,old.OverrideChassisModel,old.BarrelOnlyModel);
     Need(appended.Add(rows[n].Pointer),"duplicate custom row");
    }
    for(int i=0;i<2;i++){
     int key=i==0?Moss:NewSG;
     GO s=source;
     if(!light){
      scope.BeginCase();
      s=FamilyUpper.Prepare(Cars[i],custom?Long:id,source,shell[i],parking.transform,out var fitted);
      GO local=null;
      if(custom){
       var composed=CustomArt.PrepareLocal(id,key,s,art,parking.transform,null,out local);
        Need(composed==s,"custom must preserve host");
      }
      Remember(s,source);
      colors.Track(i,s,fitted);
      // Route by actual detail ownership. Inventory validates inherited rows against Long.
      Need(custom==(local!=null),"detail ownership "+id);
      if(i==1&&!local)seam.Track(source,s,fitted,parking.transform);
      if(custom)colors.Detail(key,id==M75?0:1,s,local);
     }
     var fresh=NewRow(row7,key,s,light?null:seat[i],null);
     Need(appended.Add(fresh.Pointer),"duplicate append");
     rows[prev.Length+i]=fresh;PlannedRows++;
    }
    var next=new Table(rows);
    Need(!Ref(next,prev)&&next.Length==rows.Length,"new table");
    for(int n=0;n<rows.Length;n++)Need(Ref(rows[n],next[n]),"order "+id);
    var routes=new Routes(id,next);Need(routes.Check(next),"route identity "+id);
    // The setter, readback and undo journal require exact native array identity.
    // After commit all paths (including Ledger.Guard) read the same keyed projection.
    var before=new Stamp(prev);var after=new Stamp(next);
    updates.Add(new Cell{Name=id,PriorIntact=()=>State==Result.Published||before.Check(prev),
     Before=()=>before.Check(owner.Setups),
     After=()=>State==Result.Published?routes.Check(owner.Setups):after.Check(owner.Setups),
     Put=()=>owner.Setups=next,Undo=()=>owner.Setups=prev});
   }
   for(int i=0;i<2;i++)BindRoot(Entities[i],empty[i]);
   for(int i=0;i<2;i++){
    var owner=world.models[Models[i]];var key=checked((ModularVehicleType)(i==0?Moss:NewSG));
    var prev=owner.Type;Need((int)prev==7,"type race");
    updates.Add(new Cell{Name=Models[i],Before=()=>owner.Type==prev,After=()=>owner.Type==key,Put=()=>owner.Type=key,Undo=()=>owner.Type=prev});
   }
   Need(updates.Count==32&&PlannedRows==56&&PrivateSources==48&&appended.Count==64,"full coverage");
   Need(baseline.TrueForAll(check=>check()),"input drift during preparation");
   scope.ApplyGeometry(42,10);
   seam.Apply();
   colors.Apply();
   CaptureDisplay();Verify(true);scope.Seal();
  }
  void Verify(bool requireSources){
   world.Stable();
   Need(protectedRoots.TrueForAll(check=>check()),"stock roots changed");
   foreach(var c in updates)Need(c.PriorIntact()&&c.Current(),"foreign change "+c.Name);
   if(requireSources){CheckTree();CheckDisplay();}
  }
  void Discard(){
   if(ReferenceEquals(parking,null))return;
   Need(Ready()&&baseline.TrueForAll(check=>check()),"unsafe source release");
   world.Stable();
   scope.Close(_=>{});
   colors.Close();
  }
  bool Recover(Cell pending){
   // A property setter may have thrown after the native write. Classify before touching any slot.
   if(pending!=null){
    if(pending.After())pending.Applied=true;
    else if(!pending.Before())return false;
   }
   if(!Ready())return false;
   Verify(true);
   for(int i=updates.Count-1;i>=0;i--){
    var c=updates[i];if(!c.Applied)continue;
    if(!Ready()||!c.PriorIntact()||!c.After())return false;
    c.Undo();c.Applied=false;
    if(!c.Before())return false;
   }
   Verify(false);return Ready()&&baseline.TrueForAll(check=>check());
  }
  // previewOnly=true never invokes a setter. A preview instance cannot subsequently publish.
  public Result Run(bool previewOnly=true){
   if(Thread.CurrentThread.ManagedThreadId!=window.MainThread)return Result.Rejected;
   if(Interlocked.Exchange(ref busy,1)!=0){Interlocked.Exchange(ref interrupted,1);return Result.Rejected;}
   Cell pending=null;bool started=false;
   try{
    if(State==Result.Published){
     started=true;Verify(true);Need(Volatile.Read(ref interrupted)==0,"reentered");return Result.Unchanged;
    }
    if(State!=Result.New)return Result.Rejected;
    Prepare();
    Need(Ready(),"window lost");
    if(previewOnly){Discard();return State=Result.PreparedOnly;}
    foreach(var c in updates){
     Need(Ready()&&c.PriorIntact()&&c.Before(),"prewrite "+c.Name);
     pending=c;started=true;c.Put();
     Need(c.After(),"readback "+c.Name);
     c.Applied=true;pending=null;
    }
    Verify(true);Need(Ready(),"reader or reentry during commit");
    // Complete all registration checks while the undo journal is still usable.
    FirstProof=AuditRoutes("precommit");
    Need(Ready(),"reader or reentry during route audit");
    return State=Result.Published;
   }catch(Exception e){
    Reason=e.Message;
    if(State==Result.Published)return State=Result.ColdRestartRequired;
    try{
     if(started&&!Recover(pending))return State=Result.ColdRestartRequired;
     Discard();return State=started?Result.Restored:Result.Rejected;
    }catch(Exception ex){Reason+=" | "+ex.Message;return State=Result.ColdRestartRequired;}
   }finally{scope?.Detach();Volatile.Write(ref busy,0);}
  }
 }
}