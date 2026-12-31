// Copyright (C) 2026 GaoHuan93. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Jiangyu.Sdk;
using UnityEngine;
using Il2CppMenace.Strategy;
using Model=Il2CppMenace.Strategy.ModularVehicleTemplate;
using Item=Il2CppMenace.Strategy.ModularVehicleWeaponTemplate;
using Row=Il2CppMenace.Strategy.ModularVehicleWeaponSetup;
using Table=Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppMenace.Strategy.ModularVehicleWeaponSetup>;
using GO=UnityEngine.GameObject;
using Ent=Il2CppMenace.Tactical.EntityTemplate;
using Car=Il2CppMenace.Items.VehicleItemTemplate;
namespace PreC.Unified {
 public static class Scenarios {
  const string L=Registrar.Long,A=Registrar.M75,B=Registrar.AT88;
  static int checks,combinations;
  static readonly List<string> passed=new();
  static void Check(bool ok,string why){checks++;if(!ok)throw new InvalidOperationException(why);}
  static Row Extra(int key)=>new Row{Vehicle=(ModularVehicleType)key,StandaloneModel=new GO{name="outside-"+key}};
  static Row Find(Item i,int k)=>i.Setups.Copy().Single(r=>(int)r.Vehicle==k);
  static void Append(Item item,int key)=>item.Setups=new Table(item.Setups.Copy().Append(Extra(key)).ToArray());
  sealed class Fixture:IWindow {
   public int MainThread{get;}=Thread.CurrentThread.ManagedThreadId;
   public bool VersionAndWritersVerified=>true;
   public bool MirrorsAndMaterialsVerified=>true;
   public bool BeforeFirstConsumer=>true;
   public string ArtDir=>"stub";
   public GO LoadUnique(string path)=>new GO{name=path};
   public readonly Dictionary<string,Item> items=new();
   public readonly Dictionary<string,Model> models=new();
   public readonly List<Ent> entities=new();
   public readonly Registrar host;
   public Model Model(string id,int key){
    var m=new Model{name=id,Type=(ModularVehicleType)key};Resources.all.Add(m);models.Add(id,m);return m;
   }
   public Item Weapon(string id,int key){
    var w=new Item{name=id,Setups=new Table(new[]{Extra(key)})};Resources.all.Add(w);return w;
   }
   public void Foreign(int key){
    var m=Model("ext.model"+key,key);var e=new Ent{name="ext.entity"+key,ModularVehicle=m};
    e.Prefabs.Add(new GO());Resources.all.Add(e);Resources.all.Add(new Car{name="ext.car"+key,EntityTemplate=e});
   }
   public Fixture(){
    Resources.all.Clear();Item.OnSet=null;
    foreach(var spec in Catalog.Models)Model(spec.id,spec.key);
    for(int j=0;j<3;j++){
     var m=j==2?models[Registrar.Models[j]]:Model(Registrar.Models[j],7);
     var e=new Ent{name=Registrar.Entities[j],ModularVehicle=m};
     e.Prefabs.Add(new GO{name="el.mbt_chassis_marine_w_turret_cover"});
     entities.Add(e);Resources.all.Add(e);Resources.all.Add(new Car{name=Registrar.Cars[j],EntityTemplate=e});
    }
    var assets=new Dictionary<int,GO>();
    GO Get(int token){
     if(token==0)return null;
     if(!assets.TryGetValue(token,out var g))assets.Add(token,g=new GO{name="asset"+token});return g;
    }
    foreach(var p in Catalog.Stock){
     var a=p.spec;var rows=new List<Row>();
     for(int i=0;i<a.Length;i+=5){
      var r=new Row{Vehicle=(ModularVehicleType)a[i],HeavyWalkerSlot=(HeavyWalkerSlot)a[i+1],
       StandaloneModel=Get(a[i+2]),BarrelOnlyModel=Get(a[i+3]),OverrideChassisModel=Get(a[i+4])};
      if(a[i]==7)r.StandaloneModel.name=p.root;
      rows.Add(r);
     }
     items.Add(p.id,new Item{name=p.id,Setups=new Table(rows.ToArray())});
    }
    Get(45136).name="el.mbt_chassis_marine";
    Check(items.Count==26&&items.Values.Sum(i=>i.Setups.Length)==189,"catalog");
    foreach(string k in new[]{A,B})items.Add(k,new Item{name=k,Setups=new Table(items[L].Setups.Copy().Select(x=>x.Duplicate()).ToArray())});
    Resources.all.AddRange(items.Values);host=new Registrar(this);Item.Writes=0;
   }
   public void Verify(){
    Check(host.PlannedRows==56&&host.PrivateSources==48,"coverage");
    Check(host.Audit().Contains("proof=2"),"audit");
    foreach(var item in items.Values){
     foreach(int i in new[]{0,1,2}){
      int key=(int)entities[i].ModularVehicle.Type;
      Check(key==new[]{16194,16195,7}[i],"model type");
      var r=Find(item,key);
      Check(item.GetSetup(entities[i].ModularVehicle)==r&&r.StandaloneModel&&
       !r.BarrelOnlyModel&&(item.name.StartsWith("mod_weapon.light.")?!r.OverrideChassisModel:r.OverrideChassisModel),"dispatch "+item.name);
      if(item.name==L)Check(host.HasRow(entities[i].name,L,r.StandaloneModel,r.OverrideChassisModel,out _),"read guard");
     }
    }
    for(int i=0;i<5;i++)Check(host.DetailLine(i).Contains("at88="),"details");
   }
   public void Publish(){
    var old=items.ToDictionary(p=>p.Key,p=>p.Value.Setups.Copy());
    var ext=Resources.all.OfType<Item>().Where(w=>!items.ContainsKey(w.name)).ToDictionary(w=>w,w=>w.Setups);
    Item.Writes=0;
    var result=host.Run(false);
    Check(result==Result.Published,"publish "+result+" "+host.Reason);
    Check(Item.Writes==28,"write count");
    foreach(var pair in old){
     var current=items[pair.Key].Setups;var prior=pair.Value;
     Check(current.Length==prior.Length+2,"no extra rows "+pair.Key);
     for(int i=0;i<prior.Length;i++){
      int key=(int)prior[i].Vehicle;
      bool detail=(pair.Key==A||pair.Key==B)&&(key==0||key==2||key==6||key==7);
      Check(current[i].Vehicle==prior[i].Vehicle&&((current[i]!=prior[i])==detail),"owner/order "+pair.Key);
     }
    }
    foreach(var pair in ext)Check(pair.Key.Setups==pair.Value,"external table untouched");
    Verify();
   }
  }
  static void Case(string name,Action<Fixture> run){
   try{var f=new Fixture();run(f);passed.Add(name);}
   catch(Exception ex){throw new Exception(name+" / "+ex.Message,ex);}
   finally{Item.OnSet=null;Resources.all.Clear();}
  }
  static void Reject(Fixture f,string message){
   Item.Writes=0;var r=f.host.Run(false);
   Check(r==Result.Rejected&&Item.Writes==0&&f.host.Reason.Contains(message),"expected "+message+", got "+r+" "+f.host.Reason);
  }
  static void Drift(Action<Fixture> edit){
   var f=new Fixture();f.Publish();edit(f);int writes=Item.Writes;
   bool rejected=false;
   try{f.host.Audit();}catch(InvalidOperationException){rejected=true;}
   Check(rejected&&f.host.Run(false)==Result.ColdRestartRequired&&writes==Item.Writes,"lost ownership must stop without writes");
  }
  static void Early(Fixture f,int op,object input,Item w,bool expected){
   var probes=new List<Action<PatchInfo>>();bool stop=false;
   var witness=new Witness(_=>{},(_,_,_,_)=>false,()=>stop=true);
   witness.Arm((a,b,n,c)=>probes.Add(c),(a,b,n,c)=>{});
   probes[op](new PatchInfo{Args=new[]{input},Instance=w});
   Check(stop==expected,"early consumer");witness.Stop();
  }
  static void Matrix(Fixture f,string profile){
   var random=new Random(93);
   if(profile=="inheritedAlias")f.items[A].Setups=f.items[B].Setups=f.items[L].Setups;
   if(profile=="shuffled")Resources.all.Sort((x,y)=>StringComparer.Ordinal.Compare(y.name,x.name));
   if(profile=="external"){
    f.Foreign(20260);f.Weapon("external",20260);
    foreach(var p in f.items.Values){
     Append(p,20260);p.Setups=new Table(p.Setups.Copy().OrderBy(x=>random.Next()).ToArray());
    }
   }
   f.Publish();
   if(profile=="external"){
    f.Foreign(20261);f.Weapon("externalLate",20261);
    foreach(var p in f.items.Values)Append(p,20261);
    f.Verify();
   }
   var lights=f.items.Values.Where(x=>x.name.StartsWith("mod_weapon.light.")).Append(null).ToList();
   var mains=f.items.Values.Except(lights).Append(null).ToList();
   Check(lights.Count==8&&mains.Count==22,"coverage");
   var bodyIds=new HashSet<int>();int count=0;
   for(int j=0;j<3;j++){
    var e=f.entities[j];var model=e.ModularVehicle;var def=e.Prefabs[0];
    var seat=f.items[L].GetSetup(model).OverrideChassisModel;
    Check(bodyIds.Add(def.GetInstanceID())&&bodyIds.Add(seat.GetInstanceID()),"cross-body");
    foreach(var main in mains)foreach(var aux in lights){
     var m=main?.GetSetup(model);var light=aux?.GetSetup(model);
     var body=m?.OverrideChassisModel??def;
     Check(body==(main?seat:def),"body");
     Check(main?m!=null&&m.StandaloneModel&&m.Vehicle==model.Type:m==null,"main");
     Check(aux?light!=null&&light.StandaloneModel&&!light.OverrideChassisModel&&light.Vehicle==model.Type:light==null,"aux");
     if(j<2&&main)Check(f.host.MatchesSource(e.name,main.name,m.StandaloneModel),"upper binding");
     count++;
    }
   }
   Check(count==528,"layout matrix");combinations+=count;
  }
  static void Mix(Fixture f,int seed){
   var random=new Random(seed);
   for(int n=0;n<4;n++){
    int key=23000+n;f.Foreign(key);f.Weapon("independent."+key,key);
    foreach(var p in f.items)if(random.Next(3)==0)Append(p.Value,key);
   }
   foreach(var p in f.items.Values)p.Setups=new Table(p.Setups.Copy().OrderBy(x=>random.Next()).ToArray());
   f.Publish();
   foreach(var p in f.items.Values){
    Append(p,30000);p.Setups=new Table(p.Setups.Copy().Reverse().ToArray());
   }
   f.Foreign(30000);f.Weapon("late",30000);
   int count=Item.Writes;
   f.Verify();Check(f.host.Run(false)==Result.Unchanged&&count==Item.Writes,"repeat no write");
  }
  public static object Run(bool baseline){
   passed.Clear();checks=0;combinations=0;
   Case("clean",f=>f.Publish());
   if(baseline){
    Case("RC1 independent model rejected",f=>{f.Foreign(23001);Reject(f,"incomplete or extended profile");});
    Case("RC1 independent weapon rejected",f=>{f.Weapon("another",7);Reject(f,"incomplete or extended profile");});
    Case("RC1 long extension rejected",f=>{Append(f.items[L],23001);Reject(f,"changed row count");});
    Case("RC1 late extension refused",f=>Drift(x=>Append(x.items[L],23001)));
    Case("RC1 early unrelated look blocked",f=>Early(f,0,f.entities[2].ModularVehicle,f.Weapon("outside",7),true));
   }else{
    foreach(string profile in new[]{"normal","inheritedAlias","shuffled","external"})Case("matrix "+profile,f=>Matrix(f,profile));
    Case("early foreign route of custom item",f=>{f.Foreign(21231);Append(f.items[A],21231);Early(f,0,f.models["ext.model21231"],f.items[A],false);});
    Case("off-thread before commit",f=>{
     var calls=new List<Action<PatchInfo>>();bool stopped=false;
     var witness=new Witness(_=>{},(_,_,_,_)=>false,()=>stopped=true);
     witness.Arm((a,b,n,c)=>calls.Add(c),(a,b,n,c)=>{});
     var t=new Thread(()=>calls[0](null));t.Start();t.Join();
     Check(stopped,"foreign thread");witness.Stop();
    });
    Case("separate model",f=>{f.Foreign(23001);f.Publish();});
    Case("separate weapon",f=>{f.Weapon("another",7);f.Publish();});
    Case("MBT based third-party vehicle",f=>{f.Foreign(333);f.models["ext.model333"].Type=(ModularVehicleType)7;f.Publish();});
    Case("donor only append",f=>{Append(f.items[L],21001);f.Publish();Check(f.items[A].Setups.Length==6&&f.items[B].Setups.Length==6,"leak");});
    Case("three different tables",f=>{Append(f.items[L],22220);Append(f.items[A],22221);Append(f.items[B],22222);f.Publish();});
    Case("one table shared before installation",f=>{Append(f.items[L],22000);f.items[A].Setups=f.items[B].Setups=f.items[L].Setups;f.Publish();Check(f.items[L].Setups!=f.items[A].Setups&&f.items[A].Setups!=f.items[B].Setups,"isolation");});
    Case("all stock weapons extended",f=>{foreach(var p in Catalog.Stock)Append(f.items[p.id],20555);f.Publish();});
    Case("no reads of third-party tables",f=>{f.Weapon("unknown",6).Setups=null;f.Publish();});
    Case("late templates and repeat",f=>{f.Publish();f.Foreign(20777);f.Weapon("post",20777);Item.Writes=0;f.Verify();Check(f.host.Run(false)==Result.Unchanged&&Item.Writes==0,"repeated");});
    Case("late additive table and replacement of foreign row",f=>{f.Publish();Append(f.items[L],20200);f.Verify();var foreign=Find(f.items[L],20200);foreign.StandaloneModel=new GO();f.Verify();});
    Case("early unrelated lookup",f=>Early(f,0,f.entities[2].ModularVehicle,f.Weapon("outside",7),false));
    Case("early own vehicle",f=>Early(f,0,f.entities[0].ModularVehicle,f.items[L],true));
    Case("early own weapon",f=>Early(f,0,f.entities[2].ModularVehicle,f.items[B],true));
    Case("early vanilla lookup",f=>Early(f,0,f.entities[2].ModularVehicle,f.items[L],false));
    Case("early own root",f=>Early(f,1,f.entities[1],null,true));
    Case("early unrelated body",f=>Early(f,1,new Ent{name="sibling",ModularVehicle=f.entities[2].ModularVehicle},null,false));
    Case("missing weapon",f=>{Resources.all.Remove(f.items[A]);Reject(f,"absent");});
    Case("duplicate id",f=>{f.Weapon(L,7);Reject(f,"duplicate dependency");});
    Case("duplicate model id",f=>{Resources.all.Add(new Model{name=Registrar.Models[1]});Reject(f,"duplicate dependency");});
    Case("wrong MBT",f=>{f.entities[2].ModularVehicle.Type=(ModularVehicleType)2;Reject(f,"changed donor");});
    Case("bad IFV type",f=>{f.models["modular_vehicle_ifv"].Type=(ModularVehicleType)3;Reject(f,"changed donor");});
    Case("foreign stock change outside donor",f=>{f.models["modular_vehicle_atv"].Type=(ModularVehicleType)90;f.Publish();});
    Case("unrelated template unloaded",f=>{f.Foreign(21111);var w=f.Weapon("outside",21111);f.Publish();Resources.all.Remove(w);Resources.all.Remove(f.models["ext.model21111"]);f.Verify();});
    Case("alias of own model",f=>{Resources.all.Add(new Ent{name="alias",ModularVehicle=f.entities[0].ModularVehicle});Reject(f,"unowned alias");});
    foreach(int k in new[]{16194,16195}){
     Case("model conflict "+k,f=>{f.Foreign(k);Reject(f,"reserved type");});
     Case("row conflict "+k,f=>{Append(f.items[L],k);Reject(f,"reserved row");});
    }
    Case("ambiguous donor",f=>{Append(f.items[L],7);Reject(f,"duplicate 7");});
    Case("missing donor row",f=>{f.items[L].Setups=new Table(f.items[L].Setups.Copy().Skip(1).ToArray());Reject(f,"missing 0");});
    Case("wrong custom source",f=>{Find(f.items[B],2).StandaloneModel=new GO();Reject(f,"inherited key");});
    Case("corrupt root",f=>{Find(f.items[L],7).StandaloneModel.name="bad";Reject(f,"stock root");});
    Case("null row",f=>{f.items[A].Setups[0]=null;Reject(f,"null row");});
    Case("native setter failed after write",f=>{
     Append(f.items[L],20230);var snap=f.items.ToDictionary(x=>x.Key,x=>x.Value.Setups);
     Item.Writes=0;Item.OnSet=w=>{if(Item.Writes==17)throw new Exception("injected");};
     Check(f.host.Run(false)==Result.Restored&&f.host.Reason.Contains("injected"),"rollback "+f.host.Reason);
     Check(Item.Writes==34&&snap.All(p=>f.items[p.Key].Setups==p.Value),"exact restore");
    });
    Case("foreign concurrent writer",f=>{
     Table taken=null;Item.OnSet=w=>{Item.OnSet=null;Append(w,22231);taken=w.Setups;};
     Check(f.host.Run(false)==Result.ColdRestartRequired&&f.items[L].Setups==taken&&taken!=null,"overwrite");
    });
    Case("preview writes nothing",f=>{Append(f.items[L],20110);Item.Writes=0;Check(f.host.Run(true)==Result.PreparedOnly&&Item.Writes==0,"preview");});
    Case("late model collision",f=>Drift(x=>x.Foreign(16194)));
    Case("late target item id",f=>Drift(x=>x.Weapon(B,7)));
    Case("late model replaced",f=>Drift(x=>{Resources.all.Remove(x.models["modular_vehicle_ifv"]);Resources.all.Add(new Model{name="modular_vehicle_ifv",Type=(ModularVehicleType)2});}));
    Case("late route duplicate",f=>Drift(x=>Append(x.items[L],16195)));
    Case("late lost route",f=>Drift(x=>x.items[A].Setups=new Table(x.items[A].Setups.Copy().Skip(1).ToArray())));
    Case("late identity swap",f=>Drift(x=>x.items[L].Setups[0]=x.items[L].Setups[0].Duplicate()));
    Case("late stock binding mutation",f=>Drift(x=>Find(x.items[L],7).OverrideChassisModel=new GO()));
    Case("late custom binding mutation",f=>Drift(x=>Find(x.items[A],16194).StandaloneModel=new GO()));
    Case("late row shadow at index zero",f=>Drift(x=>x.items[L].Setups=new Table(x.items[L].Setups.Copy().Prepend(Extra(7)).ToArray())));
    Case("reader does not trust changed binding",f=>{f.Publish();var r=Find(f.items[L],16194);var save=r.StandaloneModel;r.StandaloneModel=new GO();Check(!f.host.HasRow(Registrar.Entities[0],L,save,r.OverrideChassisModel,out _),"guard");});
    for(int seed=1;seed<=64;seed++)Case("mixed "+seed,f=>Mix(f,seed));
   }
   return new {mode=baseline?"RC1":"RC2",cases=passed.Count,assertions=checks,combinations,results=passed.ToArray()};
  }
 }
}
