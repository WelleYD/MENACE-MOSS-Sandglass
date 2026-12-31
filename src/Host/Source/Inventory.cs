// Market01 RC2. Projected displays only. Never edit an original setup row or an existing prefab list.
using System;
using System.Collections.Generic;
using UnityEngine;
using Il2CppMenace.Strategy;
using Il2CppInterop.Runtime.InteropTypes;
using Item=Il2CppMenace.Strategy.ModularVehicleWeaponTemplate;
using Model=Il2CppMenace.Strategy.ModularVehicleTemplate;
using Row=Il2CppMenace.Strategy.ModularVehicleWeaponSetup;
using Chassis=Il2CppMenace.Items.VehicleItemTemplate;
using Entity=Il2CppMenace.Tactical.EntityTemplate;
using GO=UnityEngine.GameObject;
using Table=Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppMenace.Strategy.ModularVehicleWeaponSetup>;
using Roots=Il2CppSystem.Collections.Generic.List<UnityEngine.GameObject>;
namespace PreC.Unified {
 public sealed partial class Registrar {
  internal const string Long="mod_weapon.heavy.cannon_long",M75="mod_weapon.heavy.ydmoss_display_01",
   AT88="mod_weapon.heavy.ydsandglassg07_display_01";
  internal static readonly string[] Cars={"vehicle.chassis_ydmoss_mbt","vehicle.chassis_ydsandglassg07_mbt","vehicle.chassis_mbt_battle_tank"};
  internal static readonly string[] Entities={"player_vehicle.ydmoss_mbt","player_vehicle.ydsandglassg07_mbt","player_vehicle.modular_mbt_battle_tank"};
  internal static readonly string[] Models={"modular_vehicle_ydmoss_display","modular_vehicle_ydsandglassg07_display","modular_vehicle_battle_tank"};
  const int Moss=16194,NewSG=16195;
  static void Need(bool valid,string key){if(!valid)throw new InvalidOperationException("PCN04 "+key);}
  static bool Ref(Il2CppObjectBase left,Il2CppObjectBase right)=>ReferenceEquals(left,null)?ReferenceEquals(right,null):
    !ReferenceEquals(right,null)&&left.Pointer!=IntPtr.Zero&&left.Pointer==right.Pointer;
  static bool Same(GO x,GO y)=>ReferenceEquals(x,null)?ReferenceEquals(y,null):x&&y&&x==y;
  static void Asset(GO obj,string message)=>Need(obj&&!obj.scene.IsValid(),message);
  static Row At(Table table,int key){
   Row result=null;
   if(table!=null)for(int j=0;j<table.Length;j++){
    var r=table[j];Need(r!=null,"null row");
    if((int)r.Vehicle==key){Need(result==null,"duplicate "+key);result=r;}
   }
   Need(result!=null,"missing "+key);return result;
  }
  static bool SameData(Row a,Row b)=>a.Vehicle==b.Vehicle&&a.HeavyWalkerSlot==b.HeavyWalkerSlot&&
    Same(a.StandaloneModel,b.StandaloneModel)&&Same(a.BarrelOnlyModel,b.BarrelOnlyModel)&&Same(a.OverrideChassisModel,b.OverrideChassisModel);
  // Native GetSetup selects the first matching Vehicle. Only these sources are consumed
  // by the art builders. An unknown row belongs to its existing owner, never to the donor.
  static bool DetailKey(int key)=>key==0||key==2||key==6||key==7;
  static bool UsesDonor(string id)=>id==Long||OwnWeapon(id);
  static bool InputKey(string id,int key)=>UsesDonor(id)?DetailKey(key):key==7;
  static bool Reserved(int key)=>key==Moss||key==NewSG;
  static bool Protected(string id,int key)=>Reserved(key)||InputKey(id,key);
  static bool OwnWeapon(string id)=>id==M75||id==AT88;
  internal static bool ReplacesInput(string id,int key)=>OwnWeapon(id)&&DetailKey(key);
  // Snapshot both container ownership and every mutable field. A foreign array of equal values is not ours.
  sealed class Stamp {
   readonly Table table;
   readonly (Row r,ModularVehicleType key,HeavyWalkerSlot slot,GO s,GO b,GO o)[] rows;
   internal Stamp(Table t){
    table=t;rows=new (Row,ModularVehicleType,HeavyWalkerSlot,GO,GO,GO)[t==null?0:t.Length];
    for(int j=0;j<rows.Length;j++){
     var r=t[j];Need(r!=null,"null row stamp");
     rows[j]=(r,r.Vehicle,r.HeavyWalkerSlot,r.StandaloneModel,r.BarrelOnlyModel,r.OverrideChassisModel);
    }
   }
   internal bool Check(Table t){
    if(!Ref(t,table)||(t!=null&&t.Length!=rows.Length))return false;
    for(int j=0;j<rows.Length;j++){
     var a=rows[j];var r=t[j];
     if(!Ref(r,a.r)||r.Vehicle!=a.key||r.HeavyWalkerSlot!=a.slot||!Same(r.StandaloneModel,a.s)||
       !Same(r.BarrelOnlyModel,a.b)||!Same(r.OverrideChassisModel,a.o))return false;
    }
    return true;
   }
  }
  // Outside the transaction a different array can be legitimate. Never use this
  // projection to authorize a write or a rollback. All consumed rows must still be
  // unique and retain their exact native identity and display bindings.
  sealed class Routes {

   readonly Dictionary<int,(int bit,Row row,HeavyWalkerSlot slot,GO s,GO b,GO o)> owned=new();
   internal Routes(string id,Table table){
    for(int i=0;i<table.Length;i++){
     var r=table[i];int key=(int)r.Vehicle;
     if(Protected(id,key))owned.Add(key,(1<<owned.Count,r,r.HeavyWalkerSlot,r.StandaloneModel,r.BarrelOnlyModel,r.OverrideChassisModel));
    }
    Need(owned.Count==(UsesDonor(id)?6:3),"route coverage "+id);
   }
   internal bool Check(Table table){
    if(table==null)return false;
    int seen=0;
    for(int i=0;i<table.Length;i++){
     var r=table[i];if(r==null)return false;
     int key=(int)r.Vehicle;
     if(!owned.TryGetValue(key,out var a))continue;
     // Index by the six possible keys without allocating a set on GetSetup.
     int bit=a.bit;
     if((seen&bit)!=0||!Ref(r,a.row)||r.HeavyWalkerSlot!=a.slot||!Same(r.StandaloneModel,a.s)||
        !Same(r.BarrelOnlyModel,a.b)||!Same(r.OverrideChassisModel,a.o))return false;
     seen|=bit;
    }
    return seen==(1<<owned.Count)-1;
   }
  }
  sealed class World {
   internal readonly Dictionary<string,Model> models=new(StringComparer.Ordinal);
   internal readonly Dictionary<string,Chassis> cars=new(StringComparer.Ordinal);
   internal readonly Dictionary<string,Entity> entities=new(StringComparer.Ordinal);
   internal readonly Dictionary<string,Item> items=new(StringComparer.Ordinal);
   internal readonly List<string> order=new();
   internal int extraModels,extraItems,passThrough;
   // Type 7 supplies the two new roles. Keys 0, 2 and 6 supply custom-item routes.
   static readonly Dictionary<string,int> donorModels=Donors();
   static Dictionary<string,int> Donors(){
    var result=new Dictionary<string,int>(StringComparer.Ordinal);
    foreach(var p in Catalog.Models)if(DetailKey(p.key))result.Add(p.id,p.key);
    return result;
   }
   static void Capture<T>(Dictionary<string,T> targets,string id,T value){
    Need(targets.TryAdd(id,value),"duplicate dependency "+id);
   }
   internal World(){
    foreach(var r in Catalog.Stock)order.Add(r.id);
    order.Add(M75);order.Add(AT88);
    var wanted=new HashSet<string>(order,StringComparer.Ordinal);
    Need(wanted.Count==order.Count,"duplicate catalog id");
    foreach(var x in Resources.FindObjectsOfTypeAll<Model>()){
     if(!x)continue;
     var k=x.GetID();
     if(k!=Models[0]&&k!=Models[1])Need(!Reserved((int)x.Type),"reserved type "+(int)x.Type+" model="+k);
     if(k!=null&&(Array.IndexOf(Models,k)>=0||donorModels.ContainsKey(k)))Capture(models,k,x);
     else if(!Array.Exists(Catalog.Models,p=>p.id==k))extraModels++;
    }
    foreach(var x in Resources.FindObjectsOfTypeAll<Item>()){
     if(!x)continue;
     var k=x.GetID();
     if(wanted.Contains(k))Capture(items,k,x);
     else extraItems++;
    }
    foreach(var x in Resources.FindObjectsOfTypeAll<Entity>()){
     if(!x)continue;var k=x.GetID();
     if(Array.IndexOf(Entities,k)>=0)Capture(entities,k,x);
     else if(x.ModularVehicle)Need(Array.IndexOf(Models,x.ModularVehicle.GetID())<0||x.ModularVehicle.GetID()==Models[2],"unowned alias "+k);
    }
    foreach(var x in Resources.FindObjectsOfTypeAll<Chassis>()){
     if(!x)continue;var k=x.GetID();
     if(Array.IndexOf(Cars,k)>=0)Capture(cars,k,x);
     else if(x.EntityTemplate)Need((Array.IndexOf(Entities,x.EntityTemplate.GetID())<0||x.EntityTemplate.GetID()==Entities[2]),"unexpected owner "+k);
    }
    foreach(var k in order)Need(items.ContainsKey(k),"absent "+k);
    foreach(var p in donorModels)
     Need(models.TryGetValue(p.Key,out var m0)&&(int)m0.Type==p.Value,"missing or changed donor "+p.Key);
    for(int j=0;j<Entities.Length;j++){
     Need(models.ContainsKey(Models[j]),"absent "+Models[j]);
     Need(entities.ContainsKey(Entities[j]),"absent "+Entities[j]);
     Need(cars.ContainsKey(Cars[j]),"absent "+Cars[j]);

     var e=entities[Entities[j]];var m=models[Models[j]];
     Need(cars[Cars[j]].EntityTemplate==e&&e.ModularVehicle==m,"bad chain "+j);
    }
   }
   static void Match<T>(Dictionary<string,T> left,Dictionary<string,T> right) where T:UnityEngine.Object {
    Need(left.Count==right.Count,"census changed");
    foreach(var pair in left)Need(pair.Value&&right[pair.Key]&&pair.Value==right[pair.Key],"replaced "+pair.Key);
   }
   internal void Stable(){
    var now=new World();Match(models,now.models);Match(cars,now.cars);Match(entities,now.entities);Match(items,now.items);
   }
   internal void Validate(){
    for(int i=0;i<2;i++)Need((int)models[Models[i]].Type==7,"old type writer or collision "+i);
    var assets=new Dictionary<int,GO>();var reverse=new Dictionary<int,int>();
    void Bind(int token,GO obj){
     if(token==0){Need(ReferenceEquals(obj,null),"expected absent visual");return;}
     Asset(obj,"missing stock reference "+token);
     if(assets.TryGetValue(token,out var prev))Need(prev==obj,"stock reference split "+token);
     else {reverse.Add(obj.GetInstanceID(),token);assets.Add(token,obj);}
    }
    foreach(string id in order){
     var table=items[id].Setups;
     Need(table!=null,"missing table "+id);
     for(int j=0;j<table.Length;j++){
      var r=table[j];Need(r!=null,"null row "+id);
      int key=(int)r.Vehicle;
      Need(!Reserved(key),"reserved row "+key+" item="+id);
      if(!InputKey(id,key))passThrough++;
     }
    }
    foreach(var p in Catalog.Stock){
     var table=items[p.id].Setups;
     var a=p.spec;
     for(int i=0;i<a.Length;i+=5){
      if(!InputKey(p.id,a[i]))continue;
      var r=At(table,a[i]);
      Need((int)r.HeavyWalkerSlot==a[i+1],"stock slot "+p.id);
      Bind(a[i+2],r.StandaloneModel);Bind(a[i+3],r.BarrelOnlyModel);Bind(a[i+4],r.OverrideChassisModel);
      if(a[i]==7)Need(r.StandaloneModel.name==p.root,"stock root "+p.id);
     }
    }
    Need(assets[45136].name=="el.mbt_chassis_marine","stock seat");
    var basis=items[Long].Setups;
    foreach(string k in new[]{M75,AT88}){
     var own=items[k].Setups;
     foreach(int key in new[]{0,2,6,7})
      Need(SameData(At(own,key),At(basis,key)),k+" inherited key "+key);
    }
    // Each active owner supplies exactly one default prefab.
    foreach(var p in entities){
     var t=p.Value.Prefabs;Need(t!=null&&t.Count==1,"root count "+p.Key);Asset(t[0],"default "+p.Key);
    }
    GO Root(string k)=>entities[k].Prefabs[0];
    Need(Root(Entities[2]).name=="el.mbt_chassis_marine_w_turret_cover","stock cover");
   }
  }
 }
}