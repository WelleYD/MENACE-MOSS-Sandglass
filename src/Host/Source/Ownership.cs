using System;
using System.Collections.Generic;
using UnityEngine;
using GO=UnityEngine.GameObject;
using U=UnityEngine.Object;
namespace PreC.Unified {
 // Synchronous exclusive lease for the three private provider Copy and Retire calls.
 // Stamp the complete returned tree *before* providers inspect it or attach other copies.
 // A mere child of parking is never by itself proof of ownership.
 internal sealed partial class ProofOwnership {
  [ThreadStatic] static ProofOwnership lease;
  readonly GO root;
  readonly Dictionary<int,(GO go,int parent,int epoch)> nodes=new();
  readonly HashSet<int> copies=new(),retired=new(),accepted=new();
  int epoch,top,created;
  bool poisoned;
  public int Accepted=>accepted.Count;
  public int CreatedRoots=>created;
  public int Retired=>retired.Count;
  static void Require(bool ok,string detail){
   if(!ok)throw new InvalidOperationException("PCUS02 ownership "+detail);
  }
  internal static ProofOwnership Open(){
   Require(lease==null,"nested lease");
   var next=new ProofOwnership();lease=next;return next;
  }
  ProofOwnership(){
   root=new GO("PCUS02_Inactive");root.SetActive(false);
   Require(!root.transform.parent&&!root.activeInHierarchy&&root.scene.IsValid(),"parking not private");
   nodes.Add(root.GetInstanceID(),(root,0,0));
  }
  internal Transform Parking=>root.transform;
  internal void BeginCase(){epoch++;top=0;}
  static ProofOwnership Current(){
   var owner=lease;
   Require(owner!=null&&owner.epoch>0,"outside lease");
   return owner;
  }
  bool IsMine(GO x){
   return x&&nodes.TryGetValue(x.GetInstanceID(),out var n)&&n.go&&n.go==x&&n.epoch==epoch;
  }
  internal static GO Created(GO clone,Transform parent){
   var owner=Current();
   try{return owner.Record(clone,parent);}
   catch{owner.poisoned=true;throw;}
  }
  GO Record(GO clone,Transform parent){
   Require(root&&!root.activeSelf&&!root.transform.parent&&clone&&clone!=root&&parent&&
    clone.transform.parent==parent&&!clone.activeInHierarchy&&clone.scene.IsValid()&&
    clone.scene.handle==root.scene.handle,"invalid copy parent");
   bool primary=parent==root.transform;
   Require(primary?top==0:IsMine(parent.gameObject),"foreign or stale parent");
   int id=clone.GetInstanceID();
   Require(!nodes.ContainsKey(id),"duplicate copy");
   // Unity GetComponentsInChildren(true) includes inactive descendants. Every child of an
   // instantiated prefab is new. Subsequent nested copies have their own registration.
   var all=clone.GetComponentsInChildren<Transform>(true);
   Require(all.Length>0,"empty clone");
   for(int j=0;j<all.Length;j++){
    var t=all[j];Require(t&&t.parent,"missing transform");
    var go=t.gameObject;
    nodes.Add(go.GetInstanceID(),(go,t.parent.gameObject.GetInstanceID(),epoch));
   }
   Require(IsMine(clone),"missing copy root");
   copies.Add(id);
   if(primary){top=id;created++;}
   return clone;
  }
  internal static void Retire(GO obj){
   var owner=Current();
   try{
    Require(owner.IsMine(obj)&&owner.copies.Contains(obj.GetInstanceID()),"refused retire");
    // Keep the private tree intact. No reparent, no provider Destroy, no individual deletes.
    owner.retired.Add(obj.GetInstanceID());
   }catch{owner.poisoned=true;throw;}
  }
  internal void Accept(GO x,GO stock){
   Require(IsMine(x)&&x!=stock&&x.transform.parent==root.transform&&!x.activeInHierarchy&&
    x.activeSelf&&x.GetInstanceID()==top&&!retired.Contains(top)&&accepted.Add(top),"invalid accepted source");
  }
  internal void CheckTree(){
   Require(!poisoned&&root&&root.scene.IsValid()&&!root.activeSelf&&!root.transform.parent,"parking changed");
   var all=root.GetComponentsInChildren<Transform>(true);
   var seen=new HashSet<int>();
   for(int j=0;j<all.Length;j++){
    var t=all[j];Require(t,"invalid transform");
    GO go=t.gameObject;int id=go.GetInstanceID();
    Require(nodes.TryGetValue(id,out var rec)&&rec.go&&go==rec.go&&seen.Add(id),"unknown descendant "+id);
    int now=t.parent?t.parent.gameObject.GetInstanceID():0;
    // Compatibility with a legacy deferred discard only: a registered copy, parked
    // directly and disabled, never an arbitrary descendant moved under another root.
    bool priorDiscard=!sealedForUse&&now==root.GetInstanceID()&&copies.Contains(id)&&!go.activeSelf&&!accepted.Contains(id);
    Require(now==rec.parent||priorDiscard,"parent changed "+id);
   }
   foreach(var pair in nodes)if(pair.Value.go)Require(seen.Contains(pair.Key),"escaped copy "+pair.Key);
   else Require(!sealedForUse&&!accepted.Contains(pair.Key),"accepted copy destroyed");
  }
  internal void Detach(){
   if(lease==this)lease=null;
  }
  bool sealedForUse,closing;
  internal void Seal(){
   Require(!closing && lease==this && !sealedForUse && created==Accepted && Retired==0,"not clean");
   CheckTree();sealedForUse=true;Detach();
  }
  internal void Close(Action<string> log){
   try{
    Require(!closing && (lease==this || (sealedForUse && lease==null)),"wrong lease");closing=true;
    CheckTree();
    int children=root.transform.childCount;
    U.Destroy(root);
    log("CLEANUP owned="+created+" accepted="+accepted.Count+" copies="+copies.Count+
      " retired="+retired.Count+" direct="+children+" pending_destroy=1 verified_release=0");
   }catch(Exception e){
    log("HOLD cleanup blocked "+e.Message+"; restart required");
    throw;
   }finally{if(lease==this)lease=null;}
  }
 }
}
