using System;
using System.Collections.Generic;
using UnityEngine;
using U=UnityEngine.Object;
namespace PreC.Unified {
 internal static class DisplayRecord {
  static int Id(U x){
   if(ReferenceEquals(x,null))return 0;
   if(!x)throw new InvalidOperationException("lost source reference");
   return x.GetInstanceID();
  }
  internal static void Add(GameObject root,List<int> ids){
   ids.Add(Id(root));ids.Add(root.activeSelf?1:0);
   var views=root.GetComponentsInChildren<Renderer>(true);
   ids.Add(views.Length);
   foreach(var v in views){
    ids.Add(Id(v));ids.Add(Id(v.transform.parent));ids.Add(v.enabled?1:0);
    var skin=v.GetComponent<SkinnedMeshRenderer>();var mf=v.GetComponent<MeshFilter>();
    // Effect renderers have their own typed validator, no material instantiation here.
    if(!skin&&!mf){ids.Add(-1);continue;}
    ids.Add(Id(skin?skin.sharedMesh:mf.sharedMesh));
    var slots=v.sharedMaterials;ids.Add(slots.Length);
    for(int j=0;j<slots.Length;j++)ids.Add(Id(slots[j]));
   }
   var groups=root.GetComponentsInChildren<LODGroup>(true);ids.Add(groups.Length);
   foreach(var group in groups){
    ids.Add(Id(group));var levels=group.GetLODs();ids.Add(levels.Length);
    for(int j=0;j<levels.Length;j++){
     var rr=levels[j].renderers;ids.Add(rr.Length);
     for(int k=0;k<rr.Length;k++)ids.Add(Id(rr[k]));
    }
   }
   var anim=root.GetComponentsInChildren<Animator>(true);ids.Add(anim.Length);
   foreach(var a in anim){ids.Add(Id(a));ids.Add(Id(a.runtimeAnimatorController));}
  }
 }
}