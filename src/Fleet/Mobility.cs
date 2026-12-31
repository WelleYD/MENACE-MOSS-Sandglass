#nullable disable
using System;
using UnityEngine;
using Il2CppMenace.Tools;
using Il2CppMenace.Tactical;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Obj=UnityEngine.Object;
using static YD.Fleet04.FleetSystem;
namespace YD.Fleet04 {
 internal sealed class Mobility {
   const string Stock="player_vehicle.modular_mbt_battle_tank";
   const string Moss="player_vehicle.ydmoss_mbt",Glass="player_vehicle.ydsandglassg07_mbt";
   sealed class Member {
      internal EntityTemplate entity;
      internal MovementType source,owned;
      internal int extraMove,extraTurn;
      internal uint hard,standard;
   }
   Member one,two;
   static EntityTemplate Find(string id){
      Check(DataTemplateLoader.TryGet<EntityTemplate>(id,out var e)&&e!=null&&e.GetID()==id,"entity "+id);
      return e;
   }
   static void Profile(MovementType m,uint hard,uint standard){
      Check(m!=null&&m.m_TurningCost==10&&m.m_BackwardsCostMultiplier==2f&&m.m_MovementCostOnStructures==0,"turn/reverse/structure");
      var a=m.m_MovementCosts;
      Check(a!=null&&a.Length==14,"surface count");
      for(int i=0;i<14;i++)Check(a[i]==Rules.Cost(i,i==6?0u:1u,hard,standard),"surface "+i);
   }
   static void Extras(Member x){
      var p=x.entity.Properties;
      Check(p!=null&&p.AdditionalMovementCost==x.extraMove&&p.AdditionalTurningCost==x.extraTurn&&p.BackwardsMovementMult==1f,"modifier drift");
   }
   static Member Plan(string id,uint hard,uint standard,int move,int turn){
      var e=Find(id);var x=new Member{entity=e,source=e.MovementType,hard=hard,standard=standard,extraMove=move,extraTurn=turn};
      Extras(x);Profile(x.source,14,18);return x;
   }
   static void Prepare(Member x,MovementType stock){
      var source=x.source;var original=source.m_MovementCosts;
      int lo=source.GetLowestMovementCost(),hi=source.GetHighestMovementCost();
      Check((lo==0||lo==14)&&hi==18,"source min/max "+lo+"/"+hi);
      var draft=Obj.Instantiate<MovementType>(source);
      Check(draft!=null&&draft!=source&&draft!=stock,"materialized copy");
      x.owned=draft;
      var fresh=new Il2CppStructArray<uint>(14);
      for(int i=0;i<14;i++)fresh[i]=Rules.Cost(i,original[i],x.hard,x.standard);
      draft.m_MovementCosts=fresh;
      draft.m_LowestMovementCost=lo==0?0:(int)x.hard;
      draft.m_HighestMovementCost=(int)x.standard;
      Check(draft.m_MovementCosts.Pointer==fresh.Pointer&&fresh.Pointer!=original.Pointer,"private array");
      Check(draft.GetLowestMovementCost()==(lo==0?0:(int)x.hard)&&draft.GetHighestMovementCost()==(int)x.standard,"min/max");
      Profile(draft,x.hard,x.standard);Profile(source,14,18);Profile(stock,14,18);
   }
   internal void Bind(){
      var stock=Find(Stock);var basis=stock.MovementType;Profile(basis,14,18);
      one=Plan(Moss,12,15,0,0);two=Plan(Glass,15,18,6,2);
      Check(one.entity!=two.entity&&stock!=one.entity&&stock!=two.entity,"shared entity");
      Prepare(one,basis);Prepare(two,basis);
      Check(one.owned!=two.owned&&one.owned.m_MovementCosts.Pointer!=two.owned.m_MovementCosts.Pointer,"copy alias");
      Check(one.entity.MovementType==one.source&&two.entity.MovementType==two.source,"changed owner");
      one.entity.MovementType=one.owned;two.entity.MovementType=two.owned;
      Check(one.entity.MovementType==one.owned&&two.entity.MovementType==two.owned&&stock.MovementType==basis,"commit");
      Extras(one);Extras(two);Profile(one.entity.MovementType,12,15);Profile(two.entity.MovementType,15,18);Profile(basis,14,18);
   }
   // Unbind only references still owned by this system. Do not destroy objects retained by live actors.
   static void Undo(Member x){
      if(x==null||x.owned==null||x.entity==null||x.entity.MovementType!=x.owned)return;
      x.entity.MovementType=x.source;
      Check(x.entity.MovementType==x.source,"restore");
   }
   internal void Release(){try{Undo(two);}finally{Undo(one);}}
 }
}