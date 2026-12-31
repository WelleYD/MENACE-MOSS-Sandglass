#nullable disable
using System;
using Jiangyu.Sdk;
using Il2CppMenace.Tools;
using Il2CppMenace.Tactical;
using Il2CppMenace.Items;
using UnityEngine;
namespace YD.Fleet04 {
 public sealed class FleetSystem : JiangyuSystem {
    Mobility move;
    Armory filter;
    bool started;
    internal static void Check(bool v,string why){if(!v)throw new InvalidOperationException(why);}
    void Note(string s){try{Context.Log.Info("YD_FLEET04 "+s);}catch{}}
    public override void OnTemplatesApplied(){
      if(started)return;
      started=true;
      if(Context==null||Context.ModId!="YDFleet04"||Context.Version!="0.1.1"||Application.unityVersion!="6000.0.82f1"){Note("PROFILE_HOLD");return;}
      try{
         move=new Mobility();
         move.Bind();
         Note("MOVEMENT_BOUND moss=12/15/10 plus=0/0 sandglass=15/18/10 plus=6/2 stock=14/18/10 reverse=2");
      }catch(Exception e){Note("MOVEMENT_HOLD "+e.GetType().Name+" "+e.Message);Restore();}
      try{
         Check(DataTemplateLoader.TryGet<Il2CppMenace.Strategy.ModularVehicleWeaponTemplate>(Rules.Target,out var at)&&at!=null&&at.GetID()==Rules.Target,"item absent");
         filter=new Armory(Note);
         filter.Register(Context);
         Note("UI_REQUESTED D06 v=0.1.1 3 IDs, selection only; inspect live LIST and CONFIRM receipts");
      }catch(Exception e){Note("UI_HOLD "+e.GetType().Name+" "+e.Message);ClearUI();}
    }
    void Restore(){
      try{if(move!=null)move.Release();}catch{Note("AP_RELEASE_HOLD");}
      move=null;
    }
    void ClearUI(){
      try{if(filter!=null)filter.Release();}catch{Note("UI_RELEASE_HOLD");}
      filter=null;
    }
    public override void OnUnload(){ClearUI();Restore();}
 }
 internal static class Rules {
    internal const string Target="mod_weapon.heavy.ydsandglassg07_display_01";
    internal const string Moss="vehicle.chassis_ydmoss_mbt",Glass="vehicle.chassis_ydsandglassg07_mbt",Stock="vehicle.chassis_mbt_battle_tank";
    internal static bool Restrict(string candidate,string chassis,bool existing){
      return candidate==Target&&!existing&&chassis!=Moss&&chassis!=Glass&&chassis!=Stock;
    }
    // Unity SurfaceType indices 0 Concrete, 1 Metal, 13 DirtRoad. Index 6 is Ruins.
    internal static uint Cost(int index,uint before,uint hard,uint standard){
       if(index==6||before==0)return before;
       return index==0||index==1||index==13?hard:standard;
    }
 }
}