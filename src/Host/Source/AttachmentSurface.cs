// PCN09 R02. Prepare the exact private detail tree, before any game instance is made.
// Existing fitted seats own their rows. Stock seats learn rows from the mounted copy.
using System;
using System.Collections.Generic;
using UnityEngine;
using G=UnityEngine.GameObject;
using Paint=YD.Art.VL01.ModelSet;
#if UNITY_EDITOR
using Part=PCM.Fixture.AttachmentMap;
using Body=PCM.Fixture.BodyMap;
using Row=PCM.Fixture.Triplet;
#else
using Il2CppInterop.Runtime;
using Part=Il2CppMenace.Tactical.AttachmentMaterialReplacement;
using Body=Il2CppMenace.Tactical.MaterialReplacements;
using Row=Il2CppMenace.Tactical.MaterialReplacement;
#endif
namespace PCM {
 internal sealed partial class ColorBank {
  // Every custom detail has exactly one owner. The family slot is not a vehicle ID.
  readonly HashSet<(int key,int item)> routes=new();
  readonly List<(G node,Part part,Material original,Material ra)> marks=new();
  static bool Stock(int key)=>key==0||key==2||key==7;
  static void ActivePath(Transform node,Transform stop){
   for(var t=node;t!=stop;t=t.parent)Q(t && t.gameObject.activeSelf,"inactive detail ancestry");
  }
  internal void Detail(int key,int item,G host,G local){
   Q(prepared&&!applied&&!closed&&item>=0&&item<2&&(Stock(key)||key==16194||key==16195),"route inputs");
   Q(host&&local&&host!=local&&host.activeSelf&&host.transform.parent==upper&&
     local.transform.IsChildOf(host.transform)&&local.activeSelf&&!local.activeInHierarchy&&
     locals.Add(Id(local))&&routes.Add((key,item)),"route owner "+key+"/"+item);
   ActivePath(local.transform,upper);
   if(Stock(key)){
    Q(hosts.Add(Id(host)),"duplicate stock host");
   }else{
    Q(links.Count>0,"untracked seat");
    var last=links[links.Count-1];
    Q(last.host==host&&last.family==key-16194&&!local.transform.IsChildOf(last.local.transform),"seat owner");
   }
   foreach(var d in details)Q(d.host!=host,"duplicate detail host");
   details.Add((key,item,host,local));
  }
  static Part AddMark(G node){
#if UNITY_EDITOR
   return node.AddComponent<Part>();
#else
   return node.AddComponent(Il2CppType.Of<Part>()).TryCast<Part>();
#endif
  }
  void Attach(G local,RootPlan.ShellSet set){
   // Only the new detail has been authenticated as script-free. Never touch the stock
   // housing, inherited marks, a physical source asset or a game-owned instance.
   Q(local.GetComponentsInChildren<Body>(true).Length==0&&local.GetComponentsInChildren<Part>(true).Length==0,"prior owner");
   var originals=new HashSet<int>();var nodes=new HashSet<int>();
   foreach(var row in set.Rows){
    var field=row.Original;var ra=row.OnRogueArmySpawnReplacement;
    RootPlan.Confirm(row,field,ra);
    Q(originals.Add(Id(field)),"repeated surface original");
    G node=null;
    // One marker per distinct material, on a distinct active node that uses it.
    // No extra transform, LOD member, or copy of the body replacement table.
    foreach(var s in set.Slots){
     if(s.dst!=field)continue;
     var t=Paint.Exact(local.transform,s.path);
     if(!nodes.Add(Id(t.gameObject)))continue;
     ActivePath(t,local.transform);
     Q(t.GetComponent<Renderer>().sharedMaterials[s.index]==field,"unbound marker");
     node=t.gameObject;break;
    }
    Q(node,"no distinct attachment owner");
    var mark=AddMark(node);
    Q(mark&&mark.gameObject==node,"attachment allocation");
    mark.Replacement=new Row{Original=field,OnRogueArmySpawnReplacement=ra,OnDeathReplacement=row.OnDeathReplacement};
    RootPlan.Confirm(mark.Replacement,field,ra);
    marks.Add((node,mark,field,ra));
   }
   foreach(var s in set.Slots)Q(originals.Contains(Id(s.dst)),"unowned slot");
  }
  void ApplyDetails(){
   Q(slots.Count==793&&routes.Count==10&&details.Count==10&&hosts.Count==48,"detail coverage");
   foreach(var d in details){
    var set=extras[d.item];set.Apply(d.host,upper,d.local);
    if(Stock(d.key))Attach(d.local,set);
    CaptureSlots(d.local);
   }
   // 184 body slots, 21 x (4+25) shell slots, 5 x (6+25) detail slots.
   Q(slots.Count==948&&marks.Count==15,"attachment coverage");
  }
  void AuditDetails(List<int> ids){
   foreach(var d in details){
    ActivePath(d.local.transform,upper);
    int expected=Stock(d.key)?extras[d.item].Rows.Count:0;
    Q(d.local.GetComponentsInChildren<Part>(true).Length==expected,"attachment count "+d.key);
   }
   foreach(var m in marks){
    Q(m.node&&m.part&&m.part.gameObject==m.node&&m.node.transform.IsChildOf(upper),"attachment lifetime");
    ActivePath(m.node.transform,upper);
    RootPlan.Confirm(m.part.Replacement,m.original,m.ra);
    ids.Add(Id(m.node));ids.Add(Id(m.part));ids.Add(Id(m.original));ids.Add(Id(m.ra));
   }
  }
 }
}
