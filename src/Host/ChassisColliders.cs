// PCN09 R03. Import exactly two built-in Unity leaves into a private inactive chassis.
// Only NativePort.Bind calls Bind. No scene lookup, callback, status or physics mutation.
using System;
using System.Collections.Generic;
using UnityEngine;
using G=UnityEngine.GameObject;
using U=UnityEngine.Object;
namespace PCM {
 internal static class ChassisColliders {
  const string Props="ColliderDestroyProps", Slope="ColliderSlopeHugging";
  const string Empty="el.mbt_chassis_marine_w_turret_cover", Seat="el.mbt_chassis_marine";
  static void Q(bool ok,string where){
   if(!ok)throw new InvalidOperationException("PCN09 collider "+where);
  }
  static bool Near(Vector3 a,Vector3 b)=>(a-b).sqrMagnitude<1e-10f;
  static void Frame(Transform t){
   Q(t&&Near(t.localPosition,Vector3.zero)&&Near(t.localScale,Vector3.one)&&
      Quaternion.Angle(t.localRotation,Quaternion.identity)<.01f,"local frame");
  }
  // Search only the supplied tree, including disabled branches. A nested namesake is ambiguous.
  static void Pair(G root,bool existing,out BoxCollider props,out BoxCollider slope){
   props=null;slope=null;
   foreach(var t in root.GetComponentsInChildren<Transform>(true)){
    var label=t.name;
    if(label!=Props&&label!=Slope)continue;
    Q(existing&&t.parent==root.transform&&t.childCount==0&&t.gameObject.activeSelf&&
      t.gameObject.layer==0&&t.gameObject.GetComponents<Component>().Length==2,"unexpected leaf "+label);
    Frame(t);
    var box=t.GetComponent<BoxCollider>();
    Q(box&&box.gameObject==t.gameObject,"type "+label);
    var size=box.size;
    Q(size.x>0&&size.y>0&&size.z>0&&Near(size,size)&&Near(box.center,box.center),"shape "+label);
    if(label==Props){Q(!props,"duplicate props");props=box;}
    else{Q(!slope,"duplicate slope");slope=box;}
   }
   if(existing)Q(props&&slope&&props!=slope&&props.gameObject!=slope.gameObject,"missing pair");
  }
  static void Private(BoxCollider src,BoxCollider dst){
   Q(src&&dst&&src!=dst&&src.gameObject!=dst.gameObject&&src.transform!=dst.transform&&
     src.name==dst.name&&src.enabled==dst.enabled&&src.isTrigger==dst.isTrigger&&
     Near(src.center,dst.center)&&Near(src.size,dst.size),"clone identity or data");
  }
  static G Copy(BoxCollider src,Transform target){
#if UNITY_EDITOR
   var clone=U.Instantiate(src.gameObject,target,false);
#else
   var clone=U.Instantiate(src.gameObject,target,false).TryCast<G>();
#endif
   Q(clone&&clone!=src.gameObject&&clone.transform.parent==target&&!clone.activeInHierarchy,"copy");
   clone.name=src.gameObject.name;
   return clone;
  }
  internal static void Bind(G source,G body,int n,Transform depot){
   Q(n>=0&&n<4&&source&&source.activeSelf&&source.name==((n&1)==0?Empty:Seat)&&
     body&&body!=source&&body.activeSelf&&body.scene.IsValid()&&!body.activeInHierarchy&&
     depot&&!depot.gameObject.activeSelf&&body.transform.parent==depot&&
     !body.transform.IsChildOf(source.transform)&&!source.transform.IsChildOf(body.transform),"private root");
#if !UNITY_EDITOR
   Q(!source.scene.IsValid()&&!source.transform.parent,"source asset");
#endif
   Frame(source.transform);Frame(body.transform);
   Pair(source,true,out var p,out var s);
   Pair(body,false,out _,out _);
   // Caller owns the unpublished body and discards the whole batch on any failure.
   var a=Copy(p,body.transform);
   var b=Copy(s,body.transform);
   Pair(body,true,out var pc,out var sc);
   Q(pc.gameObject==a&&sc.gameObject==b,"owner");
   Private(p,pc);Private(s,sc);
   Pair(source,true,out var po,out var so);
   Q(po==p&&so==s,"donor changed");
  }
  internal static void Verify(G body,List<int> ids){
   Q(body&&body.activeSelf&&!body.activeInHierarchy&&body.scene.IsValid(),"verify owner");
   Pair(body,true,out var p,out var s);
   ids.Add(p.gameObject.GetInstanceID());ids.Add(p.GetInstanceID());
   ids.Add(s.gameObject.GetInstanceID());ids.Add(s.GetInstanceID());
  }
 }
}
