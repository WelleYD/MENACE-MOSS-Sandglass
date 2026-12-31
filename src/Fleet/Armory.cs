#nullable disable
using System;
using System.Collections.Generic;
using Jiangyu.Sdk;
using Il2CppMenace.Items;
using Il2CppMenace.UI.Strategy;
using UnityEngine.UIElements;
using Proxy=Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase;
using Window=Il2CppMenace.UI.Strategy.UnitWindowEquipment;
namespace YD.Fleet04 {
 // D06. Selection only. Native preview, save reconstruction and actual slot changes
 // all use the same inventory API. Never veto those methods or pointer release.
 internal sealed class Armory {
   readonly Action<string> log;
   bool enabled;
   int logs;
   sealed class Card {
      internal Window owner;
      internal VisualElement view;
      internal Item candidate;
      internal StyleEnum<DisplayStyle> previous;
      internal bool hidden;
      internal void Restore(){
         if(hidden&&view!=null&&view.style.display.value==DisplayStyle.None)view.style.display=previous;
         hidden=false;
      }
   }
   readonly List<Card> cards=new();
   static T As<T>(object x) where T:Proxy=>x as T??(x as Proxy)?.TryCast<T>();
   static bool Same(Proxy a,Proxy b)=>a!=null&&b!=null&&a.Pointer!=IntPtr.Zero&&a.Pointer==b.Pointer;
   static string Id(Item item)=>item?.GetTemplate()?.GetID();
   internal Armory(Action<string> report){log=report;}
   internal void Register(ModContext ctx){
      var p=ctx.Patches;string t=typeof(Window).FullName;
      p.Prefix(t,nameof(Window.UpdateEquipmentAlternatives),2,ResetList);
      p.Postfix(t,nameof(Window.CreateEquipmentAlternativeSlot),8,Listed);
      p.Prefix(t,nameof(Window.OnAlternativeEquipmentItemClickedAction),1,Clicked);
      enabled=true;
   }
   void Report(string message){if(logs++<100)log(message);}
   void Forget(Window owner,VisualElement row){
      for(int i=cards.Count-1;i>=0;i--){
         var c=cards[i];
         if(owner!=null&&!Same(c.owner,owner))continue;
         if(row!=null&&!Same(row,c.view))continue;
         cards.RemoveAt(i);
         try{c.Restore();}catch{Report("UI_RESTORE_HOLD");}
      }
   }
   internal void Release(){enabled=false;Forget(null,null);}
   void ResetList(PatchInfo p){
      if(!enabled||p.Skip)return;
      var window=As<Window>(p.Instance);if(window!=null)Forget(window,null);
   }
   static bool Installed(EquipmentSlot destination,ItemContainer items,Item candidate,EquipmentSlot row){
      if(row==null||!row.m_IsEquipped||!Same(row.GetItem(),candidate))return false;
      var current=items.GetAllItemsAtSlotCopy(ItemSlot.ModularVehicleHeavy);
      if(current==null)return false;

      if(destination!=null){
         if(destination.GetItemSlotType()!=ItemSlot.ModularVehicleHeavy||!Same(destination.GetItem(),candidate))return false;
         int at=destination.GetSlotIndex();
         return at>=0&&at<current.Length&&Same(current[at],candidate);
      }
      return false;
   }
   bool Deny(Window window,Item item,EquipmentSlot row,EquipmentSlot listingSlot,string step){
      try{
         var items=window?.m_Leader?.GetItems();
         string chassis=Id(items?.GetItemAtSlot(ItemSlot.Vehicle));
         if(!Rules.Restrict(Rules.Target,chassis,false)){
            Report(step+" DEFER_NATIVE chassis="+chassis);
            return false;
         }
         var destination=step=="LIST"?listingSlot:window?.m_SlotWithVisibleAlternatives;
         bool installed=items!=null&&Installed(destination,items,item,row);
         bool reject=Rules.Restrict(Rules.Target,chassis,installed);
         Report(step+" "+(installed?"KEEP_INSTALLED":reject?"DENY":"DEFER_NATIVE")+" chassis="+(chassis??"missing"));
         return reject;
      }catch{Report(step+" DENY_CONTEXT");return true;}
   }
   void Listed(PatchInfo p){
      if(!enabled||p.Args.Count!=8)return;
      try{
         var window=As<Window>(p.Instance);
         var view=As<VisualElement>(p.Result);
         if(view!=null)Forget(null,view);
         var slot=As<EquipmentSlot>(view);
         // The live row wins on list recycling. Use the creation argument only for a wrapper.
         var candidate=slot?.GetItem()??As<Item>(p.Args[1]);
         if(slot!=null&&slot.GetItem()==null)return;
         if(Id(candidate)!=Rules.Target)return;
         if(view==null){Report("LIST_NO_RETURNED_CARD");return;}
         var card=new Card{owner=window,view=view,candidate=candidate};
         cards.Add(card);
         if(Deny(window,candidate,slot,As<EquipmentSlot>(p.Args[0]),"LIST")){
           card.previous=view.style.display;
           card.hidden=true;
           view.style.display=new StyleEnum<DisplayStyle>(DisplayStyle.None);
         }
      }catch(Exception e){Report("LIST_HOLD "+e.GetType().Name);}
   }
   void Clicked(PatchInfo p){
      if(!enabled||p.Skip||p.Args.Count!=1)return;
      bool target=false;
      try{
         var window=As<Window>(p.Instance);
         var hit=As<VisualElement>(p.Args[0]);
         // Stop on the nearest item. A recycled non-target item supersedes any cached wrapper.
         int depth=0;
         for(var node=hit;node!=null&&depth++<24;node=node.parent){
            var slot=As<EquipmentSlot>(node);
            var item=slot?.GetItem();
            if(slot!=null&&item==null)return; // Native empty row means remove, even if the card was reused.
            if(item==null){
               for(int k=cards.Count-1;k>=0;k--){
                  var c=cards[k];
                  if(Same(c.view,node)&&Same(c.owner,window)){item=c.candidate;break;}
               }
            }
            if(item==null)continue;
            if(Id(item)!=Rules.Target)return;
            target=true;
            if(Deny(window,item,slot,null,"CONFIRM"))p.Skip=true;
            return;
         }
      }catch(Exception e){if(target)p.Skip=true;Report("CONFIRM_HOLD "+e.GetType().Name);}
   }
 }
}
