// PCN04. A pending exclusion is usable only on a previously validated private copy.
// Never edit a Mesh asset. Only remove an instance's reference to retired geometry.
using System;
using System.Collections.Generic;
using UnityEngine;
using GO=UnityEngine.GameObject;
namespace PreC.Unified {
 internal sealed partial class ProofOwnership {
  readonly HashSet<int> shellRoots=new(),detailRoots=new(),booked=new();
  readonly List<(GO host,Renderer view,int mesh,bool skin)> pending=new();
  bool applied;
  static Mesh ReadSlot(Renderer view,out SkinnedMeshRenderer sk,out MeshFilter mf){
   sk=view.GetComponent<SkinnedMeshRenderer>();mf=view.GetComponent<MeshFilter>();
   if(sk){
    Require(sk==view&&!mf,"ambiguous skin slot");
    return sk.sharedMesh;
   }
   Require(mf&&view.GetComponent<MeshRenderer>()==view,"unverified static slot");
   return mf.sharedMesh;
  }
  internal static void Exclude(GO host,IEnumerable<Renderer> rows,bool detail){
   var a=Current();
   Require(!a.applied&&!a.sealedForUse&&a.IsMine(host)&&host.GetInstanceID()==a.top&&
      host.transform.parent==a.root.transform&&!host.activeInHierarchy,"foreign geometry owner");
   Require((detail?a.detailRoots:a.shellRoots).Add(a.top),"duplicate geometry class");
   int count=0,skins=0;
   foreach(var v in rows){
    Require(v&&!v.enabled&&a.IsMine(v.gameObject)&&v.transform.IsChildOf(host.transform)&&
            a.booked.Add(v.GetInstanceID()),"unowned or repeated geometry");
    var mesh=ReadSlot(v,out var sk,out _);
    Require(mesh,"missing original mesh "+v.name);
    if(sk)skins++;
    a.pending.Add((host,v,mesh.GetInstanceID(),sk!=null));count++;
   }
   Require(detail?(count==3&&skins==3):(count==12&&skins==9),"exclusion shape");
  }
  internal void ApplyGeometry(int shells,int details){
   Require(lease==this&&!sealedForUse&&!applied&&!closing&&Retired==0&&Accepted==created&&
     shellRoots.Count==shells&&detailRoots.Count==details&&pending.Count==12*shells+3*details&&
     pending.Count==booked.Count,"geometry coverage");
   CheckTree();
   var covered=new HashSet<int>(shellRoots);covered.UnionWith(detailRoots);
   Require(covered.SetEquals(accepted),"uncovered source");
   foreach(var slot in pending){
    var v=slot.view;
    Require(slot.host&&accepted.Contains(slot.host.GetInstanceID())&&v&&!v.enabled&&
      !v.gameObject.activeInHierarchy&&v.transform.IsChildOf(slot.host.transform),"late owner drift");
    var m=ReadSlot(v,out var sk,out _);
    Require(m&&m.GetInstanceID()==slot.mesh&&slot.skin==(sk!=null),"late mesh drift");
   }
   // No source has been published. On failure the existing transaction discards the whole private tree.
   foreach(var slot in pending){
    var v=slot.view;
    ReadSlot(v,out var sk,out var mf);
    if(sk)sk.sharedMesh=null;else mf.sharedMesh=null;
    Require(!ReadSlot(v,out _,out _)&&!v.enabled&&!v.gameObject.activeInHierarchy,"mesh still bound "+v.name);
   }
   CheckTree();applied=true;
   pending.Clear();booked.Clear();shellRoots.Clear();detailRoots.Clear();
  }
 }
}
