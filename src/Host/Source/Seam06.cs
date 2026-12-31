// PCN06/S02. One model-space seam for the published Sandglass shell.
// Only private, unused presentation roots. No scene lookup and no repair after publication.
using System;
using System.Collections.Generic;
using UnityEngine;
using G=UnityEngine.GameObject;
namespace PreC.Unified {
 internal sealed class Seam06 {
  internal const float Forward=0.4000f;
  static readonly string[] Paths={
   "turret_simple_pitch_001/sk_turret_simple_pitch/Root/Pitch/turret_mount_01",
   "turret_simple_pitch_002/sk_turret_simple_pitch/Root/Pitch/turret_mount_02",
   "turret_simple_pitch/sk_turret_simple_pitch/Root/Pitch/turret_mount_01"
  };
  // Generated from the signed-off visual map. -1 absent, 0 empty, positive = mesh-bearing draws.
  internal static readonly Dictionary<string,int[]> Layout=new(StringComparer.Ordinal){
   {"ws_heavy_cannonlong_mbt",new[]{3,-1,-1}},
   {"ws_medium_rocketorgan_mbt",new[]{-1,-1,-1}},
   {"ws_medium_swarmairburstlauncher_mbt",new[]{-1,-1,-1}},
   {"ws_medium_rocketlauncher_mbt",new[]{9,-1,-1}},
   {"ws_heavy_twinheavymg_mbt",new[]{1,1,-1}},
   {"ws_heavy_twinminigun_mbt",new[]{3,3,-1}},
   {"ws_medium_heavymg_mbt",new[]{1,-1,-1}},
   {"ws_heavy_cannonshort_mbt",new[]{1,-1,-1}},
   {"ws_heavy_mortar_mbt",new[]{7,-1,-1}},
   {"ws_medium_autolaser_mbt",new[]{1,-1,-1}},
   {"ws_medium_heavyflamer_mbt",new[]{1,-1,-1}},
   {"ws_medium_atgmlauncher_mbt",new[]{0,-1,-1}},
   {"ws_medium_minigun_mbt",new[]{3,-1,-1}},
   {"ws_medium_autocannon_mbt",new[]{0,-1,-1}},
   {"ws_medium_laserlance_mbt",new[]{1,-1,-1}},
   {"ws_medium_scanner_mbt",new[]{1,-1,-1}},
   {"ws_medium_antitankgun_mbt",new[]{0,-1,4}}
  };
  static void Q(bool condition,string step){if(!condition)throw new InvalidOperationException("S02 "+step);}
  readonly HashSet<int> hosts=new(),points=new();
  readonly List<(Transform src,Transform dst,Transform parent,Vector3 prior,Vector3 next)> records=new();
  // Count each stock main item, including the two tiered pairs.
  readonly Dictionary<string,int> seen=new(StringComparer.Ordinal);
  int changed;
  bool sealedPlan;
  static Transform Find(Transform parent,string path){
   foreach(var name in path.Split('/')){
    Transform found=null;
    for(int i=0;i<parent.childCount;i++){
     var t=parent.GetChild(i);
     if(t.name==name){Q(!found,"duplicate "+name);found=t;}
    }
    if(!found)return null;
    parent=found;
   }
   return parent;
  }
  static int Draws(Transform src){
   int n=0;
   foreach(var r in src.GetComponentsInChildren<Renderer>(true)){
    var skin=r.GetComponent<SkinnedMeshRenderer>();
    if(skin){if(skin.sharedMesh)n++;continue;}
    var filter=r.GetComponent<MeshFilter>();if(filter&&filter.sharedMesh)n++;
   }
   return n;
  }
  static bool Match(Vector3 a,Vector3 b)=>(a-b).sqrMagnitude<1e-10f;
  internal void Track(G source,G host,G shell,Transform park){
   Q(!sealedPlan&&source&&host&&shell&&source!=host&&!source.transform.parent&&
     park&&!park.gameObject.activeSelf&&host.transform.parent==park&&host.activeSelf&&!host.activeInHierarchy&&
     shell.transform.IsChildOf(host.transform)&&shell.activeSelf&&!shell.activeInHierarchy&&
     (shell.name=="V3_SG_Shell(Clone)"||shell.name=="V3_SG_Shell")&&hosts.Add(host.GetInstanceID()),"ownership");
#if !UNITY_EDITOR
   Q(!source.scene.IsValid(),"source scene");
#endif
   Q(Layout.TryGetValue(source.name,out var shape),"unverified visual");
   seen.TryGetValue(source.name,out var previous);
   seen[source.name]=previous+1;
   var basis=shell.transform.parent;
   Q(basis&&basis.name=="Yaw"&&Match(shell.transform.localPosition,Vector3.zero),"shell parent");
   var path="pv_turret_mbt/Root/Yaw";
   if(basis.parent.parent.parent!=host.transform)path="pf_turret_mbt_dummy/"+path;
   var witness=Find(source.transform,path);
   Q(witness&&witness!=basis&&Find(host.transform,path)==basis,"frames");
   int n=0;
   var forward=basis.TransformVector(new Vector3(0,0,Forward));
   for(int i=0;i<Paths.Length;i++){
    var a=Find(witness,Paths[i]);var b=Find(basis,Paths[i]);int draws=shape[i];
    if(draws<0){Q(!a&&!b,"unexpected socket");continue;}
    Q(a&&b&&a!=b&&b.IsChildOf(basis)&&a.gameObject.activeSelf&&b.gameObject.activeSelf&&
      a.gameObject.GetComponents<Component>().Length==1&&b.gameObject.GetComponents<Component>().Length==1&&
      Match(a.localPosition,b.localPosition)&&Match(a.localScale,b.localScale)&&
      Quaternion.Angle(a.localRotation,b.localRotation)<0.1f&&a.childCount==b.childCount&&
      a.childCount==(draws==0?0:1)&&Draws(a)==draws&&Draws(b)==draws,"socket signature "+source.name);
    if(draws==0)continue;
    Q(points.Add(b.GetInstanceID()),"shared point");
    var p=b.parent;
    var old=b.localPosition;var next=old+p.InverseTransformVector(forward);
    Q(Match(basis.InverseTransformVector(p.TransformVector(next-old)),new Vector3(0,0,Forward)),"frame conversion");
    records.Add((a,b,p,old,next));n++;
   }
   if(n!=0)changed++;
  }
  internal void Apply(){
   Q(!sealedPlan&&hosts.Count==19&&changed==15&&points.Count==17&&records.Count==17,"coverage");
   foreach(var label in Layout.Keys){
    int expected=label=="ws_medium_autolaser_mbt"||label=="ws_medium_laserlance_mbt"?2:1;
    Q(seen.TryGetValue(label,out var actual)&&actual==expected,"source count "+label);
   }
   foreach(var x in records){
    Q(x.src&&x.dst&&x.dst.parent==x.parent&&!x.dst.gameObject.activeInHierarchy&&
      Match(x.dst.localPosition,x.prior)&&Match(x.src.localPosition,x.prior),"late change");
    x.dst.localPosition=x.next;
    Q(Match(x.dst.localPosition,x.next)&&Match(x.src.localPosition,x.prior),"private receipt");
   }
   sealedPlan=true;
  }
  internal void Audit(List<int> ids){
   Q(sealedPlan,"unsealed");
   foreach(var x in records){
    Q(x.src&&x.dst&&x.parent&&x.dst.parent==x.parent&&!x.dst.gameObject.activeInHierarchy&&
      Match(x.src.localPosition,x.prior)&&Match(x.dst.localPosition,x.next),"drift");
    ids.Add(x.src.GetInstanceID());ids.Add(x.dst.GetInstanceID());
   }
  }
 }
}
