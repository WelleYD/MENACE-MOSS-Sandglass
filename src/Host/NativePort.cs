// PCN07F. The only writer is the pre-publication registrar. No scene search, timer, or status event.
using System;
using System.Collections.Generic;
using UnityEngine;
using U=UnityEngine.Object;
using G=UnityEngine.GameObject;
using PS=UnityEngine.ParticleSystem;
namespace PCM {
 internal static class NativePort {
  internal const string Socket="rotator/mesh_destroyed/apc_tank_destroyed_01/apc_tank_armature_destroyed/root_bone/bone_body";
  internal static readonly string[] Roots={"smoke_column_black_small_002","smoke_column_vehicle_black_with_sparks_001","smoke_column_black_small_003"};
  static void Need(bool x,string msg){if(!x)throw new InvalidOperationException("FX07 "+msg);}
  internal static Transform Only(Transform t,string label) {
   Transform found=null;
   for(int i=0;i<t.childCount;i++){
    var c=t.GetChild(i);if(c.name!=label)continue;
    Need(!found,"duplicate "+label);found=c;
   }
   Need(found,"missing "+label);return found;
  }
  static Transform Path(Transform t,string path){
   foreach(string name in path.Split('/'))t=Only(t,name);
   return t;
  }
  static Transform Check(G g,bool moss){
   var top=Only(g.transform,"rotator");
   var normal=Only(top,"mesh");var wreck=Only(top,"mesh_destroyed");
   Need(normal.gameObject.activeSelf&&!wreck.gameObject.activeSelf&&normal.GetSiblingIndex()<wreck.GetSiblingIndex(),"branch order");
   var n=moss?Path(normal,"pv_mbt_chassis/Root/Chassis/damage"):Only(normal,"damage");
   var w=moss?Path(wreck,"pv.mbt_chassis_destroyed/Root/Chassis/damage"):Only(wreck,"damage");
   Need(n!=w&&n.childCount==0&&w.childCount==0&&n.gameObject.activeSelf&&w.gameObject.activeSelf,"damage leaves");
   int anchors=0;
   foreach(var t in g.GetComponentsInChildren<Transform>(true)){
    if(t.name=="damage")anchors++;
    if(t.name.StartsWith("chassis_mount_",StringComparison.Ordinal))Need(!t.IsChildOf(wreck),"live slot in wreck");
   }
   Need(anchors==2&&normal.GetComponentsInChildren<PS>(true).Length==0,"ambiguous anchor or normal FX");
   return wreck;
  }
  static PS Particle(Transform t){
   var p=t.GetComponent<PS>();
   Need(t.gameObject.activeSelf&&p&&t.GetComponent<ParticleSystemRenderer>()&&
         !t.GetComponent<MeshFilter>()&&!t.GetComponent<SkinnedMeshRenderer>()&&!t.GetComponent<Animator>(),"particle "+t.name);
   return p;
  }
  static void Shape(Transform parent,List<int> ids){
   foreach(var s in Roots){
    var t=Only(parent,s);ids.Add(Particle(t).GetInstanceID());
    if(s==Roots[1]){
     Need(t.childCount==2,"cluster");
     var sparks=Only(t,"explosion_small_sparks");var flame=Only(t,"flames_small_001");
     Need(sparks.childCount==0&&flame.childCount==1&&Only(flame,"Muzzle_Light").childCount==0,"fx children");
     ids.Add(Particle(sparks).GetInstanceID());ids.Add(Particle(flame).GetInstanceID());
    }else Need(t.childCount==0,"unexpected branch");
   }
  }
  internal static void Verify(G g,int n,List<int> ids){
   var w=Check(g,n<2);
   Need(!g.activeInHierarchy&&g.GetComponentsInChildren<PS>(true).Length==5,"count");
   Shape(w,ids);
   ChassisColliders.Verify(g,ids);
  }
  static Bounds Envelope(Transform root,Transform wreck){
   var b=new Bounds();bool first=true;
   foreach(var r in wreck.GetComponentsInChildren<MeshRenderer>(true)){
    if(!r.name.EndsWith("LOD0",StringComparison.Ordinal))continue;
    var e=r.localBounds;
    for(int i=0;i<8;i++){
     var v=e.extents;var d=new Vector3((i&1)==0?v.x:-v.x,(i&2)==0?v.y:-v.y,(i&4)==0?v.z:-v.z);
     var k=root.InverseTransformPoint(r.transform.TransformPoint(e.center+d));
     if(first){b=new Bounds(k,Vector3.zero);first=false;}else b.Encapsulate(k);
    }
   }
   Need(!first&&b.size.x>1&&b.size.y>1&&b.size.z>1,"wreck bounds");
   return b;
  }
  static float Inside(float v,float min,float size,float lo,float hi)=>Math.Min(min+size*hi,Math.Max(v,min+size*lo));
  static Vector3 Fit(Vector3 v,Bounds b){
   var m=b.min;var s=b.size;
   return new Vector3(Inside(v.x,m.x,s.x,.15f,.85f),Inside(v.y,m.y,s.y,.28f,.78f),Inside(v.z,m.z,s.z,.15f,.85f));
  }
  // Use the game's own built-in effect instances only. No native geometry, status objects or model copies.
  internal static void Bind(G source,G body,int n,Transform depot) {
   Need(n>=0&&n<4&&source&&body&&source!=body&&depot&&!depot.gameObject.activeSelf&&
        body.transform.parent==depot&&!body.activeInHierarchy&&body.scene.IsValid(),"owner");
   Need(source.name==((n&1)==0?"el.mbt_chassis_marine_w_turret_cover":"el.mbt_chassis_marine"),"variant");
#if !UNITY_EDITOR
   Need(!source.scene.IsValid()&&!source.transform.parent,"stock asset");
#endif
   var donor=Path(source.transform,Socket);
   Need(!Path(source.transform,"rotator/mesh_destroyed").gameObject.activeSelf&&
       donor.GetComponentsInChildren<PS>(true).Length==5,"native five");
   var original=new List<int>();Shape(donor,original);
   var w=Check(body,n<2);
   Need(body.GetComponentsInChildren<PS>(true).Length==0,"already populated");
   var bounds=Envelope(body.transform,w);var slots=new List<Vector3>();
   foreach(string label in Roots){
    var from=Only(donor,label);
    // Preserve vehicle-space transforms across different modelling axes.
    var place=source.transform.InverseTransformPoint(from.position);
    var rotation=Quaternion.Inverse(source.transform.rotation)*from.rotation;
    Need(place.sqrMagnitude<36f,"invalid source coordinates");
    place=Fit(place,bounds);
    foreach(var prior in slots)Need((prior-place).sqrMagnitude>.01f,"overlap");
    slots.Add(place);
#if UNITY_EDITOR
    var instance=U.Instantiate(from.gameObject,w,false);
#else
    var instance=U.Instantiate(from.gameObject,w,false).TryCast<G>();
#endif
    Need(instance&&instance!=from.gameObject&&!instance.activeInHierarchy&&instance.transform.parent==w,"private");
    instance.name=label;
    var t=instance.transform;
    t.position=body.transform.TransformPoint(place);
    t.rotation=body.transform.rotation*rotation;
    Need((body.transform.InverseTransformPoint(t.position)-place).sqrMagnitude<0.000001f&&
     Quaternion.Angle(Quaternion.Inverse(body.transform.rotation)*t.rotation,rotation)<0.1f,"space");
   }
   ChassisColliders.Bind(source,body,n,depot);
   var check=new List<int>();Verify(body,n,check);
   var now=new List<int>();Shape(donor,now);
   for(int i=0;i<5;i++)Need(original[i]==now[i]&&!original.Contains(check[i]),"source changed");
  }
 }
}