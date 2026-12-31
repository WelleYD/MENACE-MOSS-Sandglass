// PreC unified display: caller owns the stopped staging tree, pinned source assets and publication.
// V2 Build/02 standalone art only. No scene lookup, component registration or persistent object references.
using System;
using System.Collections.Generic;
using UnityEngine;
using U = UnityEngine.Object;
#if !UNITY_EDITOR
using Il2CppInterop.Runtime;
#endif

namespace PreC.Unified {
 public static class CustomArt {
  const string M75="mod_weapon.heavy.ydmoss_display_01";
  const string AT88="mod_weapon.heavy.ydsandglassg07_display_01";
  const string MBT="ws_heavy_cannonlong_mbt";
  const string Yaw="pf_turret_mbt_dummy/pv_turret_mbt/Root/Yaw";
  const string End="/sk_turret_simple_pitch/Root/Pitch/turret_mount_01/";
  const string Last="/skm_cannonlong_barrel";
  const string MainPath=Yaw+"/turret_simple_pitch_001"+End+"cannonlong_barrel_001"+Last;
  const string CarrierPath="turret_carrier_heavy/skm_turret_carrier_heavy/tm_root/tm_yaw/turret_simple_pitch_001"+End+"cannonlong_barrel"+Last;
  const string IfvPath="turret_ifv_medium_recess/tm_root/tm_yaw/turret_simple_pitch"+End+"cannonlong_barrel_01"+Last;

  static void Need(bool ok,string why) {
   if(!ok) throw new InvalidOperationException("PreC CustomArt HOLD: "+why);
  }
  static GameObject Copy(GameObject src,Transform parent) {
#if UNITY_EDITOR
   return PreC.Unified.ProofOwnership.Created(U.Instantiate(src,parent,false),parent);
#else
   return PreC.Unified.ProofOwnership.Created(U.Instantiate(src,parent,false).TryCast<GameObject>(),parent);
#endif
  }
  static void Discard(GameObject obj,Transform parking) {
   if(obj)PreC.Unified.ProofOwnership.Retire(obj);
  }
  static Transform One(Transform root,string path) {
   foreach(var label in path.Split('/')) {
    Transform hit=null;
    for(int i=0;i<root.childCount;i++) {
     var child=root.GetChild(i);
     if(child.name!=label)continue;
     Need(!hit,"ambiguous "+label);hit=child;
    }
    Need(hit && hit.gameObject.activeSelf,"missing or inactive "+label);root=hit;
   }
   return root;
  }
  static void Asset(GameObject obj) {
   Need(obj && obj.activeSelf && !obj.scene.IsValid() && !obj.transform.parent,"asset required");
  }
  static void Parked(GameObject root,Transform parking) {
   Need(root && root.activeSelf && !root.activeInHierarchy && root.transform.parent==parking &&
        root.scene.IsValid() && root.scene.handle==parking.gameObject.scene.handle,"private parking");
  }

  // Pinned V2 art. Validate both the source and the localized clone, including non-current tiers.
  static void Detail(GameObject obj,bool moss,GameObject source) {
   int n=moss?6:4;
   Need(obj && obj.activeSelf && obj.transform.childCount==n &&
        obj.GetComponentsInChildren<Component>(true).Length==2+3*n &&
        obj.GetComponentsInChildren<MeshRenderer>(true).Length==n,"detail topology");
   var group=obj.GetComponent<LODGroup>();
   Need(group && group.enabled && group.size>0,"detail group");
   var lod=group.GetLODs();
   var cuts=moss?new[]{.6f,.3f,0f}:new[]{.45f,.18f,.075f,0f};
   Need(lod.Length==cuts.Length,"detail tiers");
   var seen=new HashSet<int>();
   for(int i=0;i<cuts.Length;i++){
    var rs=lod[i].renderers;
    Need(Mathf.Abs(lod[i].screenRelativeTransitionHeight-cuts[i])<1e-5f &&
         rs!=null && rs.Length==(moss?2:1),"detail tier");
    for(int j=0;j<rs.Length;j++){
     string label=(moss?(j==0?"Cuff_LOD":"Prop_LOD"):"Tube_LOD")+i;
     var t=One(obj.transform,label);
     var r=t.GetComponent<MeshRenderer>();var mf=t.GetComponent<MeshFilter>();
     Need(t.childCount==0 && r && r.enabled && mf && mf.sharedMesh &&
          mf.sharedMesh.name==(moss?"":"SG09_")+label && seen.Add(r.GetInstanceID()),"detail leaf "+label);
     bool member=false;
     for(int k=0;k<rs.Length;k++)if(rs[k]==r)member=true;
     var slots=r.sharedMaterials;
     Need(member && slots.Length==(moss?1:i<2?7:i==2?6:5),"detail membership "+label);
     for(int k=0;k<slots.Length;k++) Need(slots[k],"empty detail slot");
     if(source){
      var original=One(source.transform,label);
      var old=original.GetComponent<MeshRenderer>();
      Need(r!=old && mf.sharedMesh==original.GetComponent<MeshFilter>().sharedMesh,"copy ownership");
      var before=old.sharedMaterials;
      Need(before.Length==slots.Length,"slot drift");
      for(int k=0;k<slots.Length;k++)Need(slots[k]==before[k],"material drift");
     }
    }
   }
  }

  static Transform Group(Transform root,int type) {
#if UNITY_EDITOR
   // Vehicle2-PreC-01/Test anonymous cards only; no substitution in the runtime assembly.
   if(type!=0 && type!=2 && root.Find("Frame1/Frame2/Frame3/Yaw/Fixture_3"))
    return One(root,"Frame1/Frame2/Frame3/Yaw/Fixture_3");
#endif
   return One(root,type==0?CarrierPath:type==2?IfvPath:MainPath);
  }
  static Transform Anchor(Transform group) {
#if UNITY_EDITOR
   if(group.name=="Fixture_3")return group;
#endif
   return One(group,"Root/Pitch");
  }
  static SkinnedMeshRenderer[] Originals(Transform group) {
   var lod=group.GetComponent<LODGroup>();
   Need(lod && lod.enabled && group.GetComponentsInChildren<Renderer>(true).Length==3,"stock art group");
   var levels=lod.GetLODs();
   Need(levels.Length==3,"stock tiers");
   var old=new SkinnedMeshRenderer[3];
   for(int i=0;i<3;i++) {
    var t=One(group,"carrier_long_cannon_LOD"+i);
    var r=t.GetComponent<SkinnedMeshRenderer>();var list=levels[i].renderers;
    Need(t.childCount==0 && r && r.enabled && r.sharedMesh && list!=null &&
         list.Length==1 && list[0]==r,"stock detail "+i);
    old[i]=r;
   }
   return old;
  }
  static void CheckHost(GameObject go,int type,bool fitted) {
   int total=fitted?19:type==0?12:type==2?6:15;
   int groups=fitted?5:type==2?1:4;
   var all=go.GetComponentsInChildren<Renderer>(true);
   Need(all.Length==total && go.GetComponentsInChildren<LODGroup>(true).Length==groups &&
        go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length==(type==0?6:type==2?4:12),"host topology");
   if(!fitted)return;
   // F01 already selected a receiver shell. Never accept a host prepared for the other family.
   bool isMoss=type==16194;
   string shell=isMoss?"V3_MOSS_Shell":"V3_SG_Shell";
   string framePath=Yaw;
#if UNITY_EDITOR
   if(go.transform.Find("Frame1/Frame2/Frame3/Yaw/Fixture_3")) framePath="Frame1/Frame2/Frame3/Yaw";
#endif
   var frame=One(go.transform,framePath);
   Transform found=null;
   for(int i=0;i<frame.childCount;i++) {
    var t=frame.GetChild(i);
    if(t.name!=shell && t.name!=shell+"(Clone)")continue;
    Need(!found,"duplicate fitted shell");found=t;
   }
   Need(found && found.gameObject.activeSelf && found.GetComponentsInChildren<MeshRenderer>(true).Length==4,
        "receiver shell");
   int enabled=0;
   for(int i=0;i<all.Length;i++)if(all[i].enabled)enabled++;
   Need(enabled==7,"F01 exclusions");
  }

  // V2 Evidence/assembly.json: the SG seam minus the MOSS seam in authored upper space.
  // The detail bundle already contains the full author-to-leaf matrices and its own local LOD.
  static Vector3 Offset(int type,bool moss) {
   var d=new Vector3(0f,.060090579092502594f,.745486189716979f);
   if(type==16195 && moss)return d;
   if(type==16194 && !moss)return new Vector3(0f,-d.y,-d.z);
   return Vector3.zero;
  }
  // A maps the author frame into the reference group. B maps the receiver group
  // into its actual parent. For in-family hosts the groups are identical.
  // Extract scale from columns of B*A, never from ratios of world scale estimates.
  internal static void ApplyFrame(Transform art,Matrix4x4 m) {
   Vector3 x=m.MultiplyVector(Vector3.right),y=m.MultiplyVector(Vector3.up),z=m.MultiplyVector(Vector3.forward);
   var t=m.MultiplyPoint3x4(Vector3.zero);
   var s=new Vector3(x.magnitude,y.magnitude,z.magnitude);
   Need(s.x>1e-7f && s.y>1e-7f && s.z>1e-7f && s.sqrMagnitude<1e12f && t.sqrMagnitude<1e12f,"singular or nonfinite frame");
   x/=s.x;y/=s.y;z/=s.z;
   float skew=Mathf.Max(Mathf.Abs(Vector3.Dot(x,y)),Mathf.Max(Mathf.Abs(Vector3.Dot(x,z)),Mathf.Abs(Vector3.Dot(y,z))));
   float orientation=Vector3.Dot(Vector3.Cross(x,y),z);
   Need(skew<1e-5f&&Mathf.Abs(orientation)>0.99999f,"unrepresentable frame dot="+skew+" det="+orientation);
   if(orientation<0)s.x=-s.x;
   var rotation=Quaternion.LookRotation(z,y);
   var rebuilt=Matrix4x4.TRS(t,rotation,s);
   for(int r=0;r<4;r++)for(int c=0;c<4;c++)
    Need(Mathf.Abs(rebuilt[r,c]-m[r,c])<1e-5f,"frame matrix mismatch "+r+"/"+c);
   art.localPosition=t;art.localRotation=rotation;art.localScale=s;
  }
  internal static void Place(Transform art,Transform anchor,Transform tube,Transform basis,Transform reference,
                    Vector3 offset,bool foreign) {
   Need(art.parent==anchor && anchor.IsChildOf(tube) && reference.IsChildOf(basis) &&
        (foreign?reference!=tube:reference==tube),"visual frame ancestry");
   var authored=basis.localToWorldMatrix*Matrix4x4.Translate(offset);
   var target=foreign?tube.localToWorldMatrix*(reference.worldToLocalMatrix*authored):authored;
   ApplyFrame(art,anchor.worldToLocalMatrix*target);
   // A separate point oracle checks root space for MBT, reference-group space for 0 and 2.
   int point=0;
   foreach(var p in new[]{Vector3.zero,Vector3.right,Vector3.up,Vector3.forward}) {
    var expected=foreign?reference.InverseTransformPoint(basis.TransformPoint(p+offset)):p+offset;
    var actual=(foreign?tube:basis).InverseTransformPoint(art.TransformPoint(p));
    var delta=actual-expected;
    Need(delta.sqrMagnitude<1e-8f,"art transform point="+point+" error="+delta.magnitude);
    point++;
   }
  }

  // Call with an exclusive, unconsumed F01 preparation for each item. Do not reuse it across rows.
  public static GameObject Prepare(string itemId,int type,GameObject prepared,GameObject art,Transform parking) {
   return Prepare(itemId,type,prepared,art,parking,null);
  }

  // For 0 and 2 the caller supplies the unchanged type-7 reference from the same source table.
  public static GameObject Prepare(string itemId,int type,GameObject prepared,GameObject art,
                                   Transform parking,GameObject mbt) {
   return PrepareLocal(itemId,type,prepared,art,parking,mbt,out _);
  }
  internal static GameObject PrepareLocal(string itemId,int type,GameObject prepared,GameObject art,
                                   Transform parking,GameObject mbt,out GameObject local) {
   local=null;
   bool moss=itemId==M75, fitted=type==16194 || type==16195, foreign=type==0 || type==2;
   Need(moss || itemId==AT88,"unregistered item");
   Need(prepared,"missing source");
   // G11 deliberately keeps the original walker row. No custom appearance is asserted here.
   if(type==6){Asset(prepared);return prepared;}
   Need(fitted || foreign || type==7,"unsupported vehicle");
   Need(parking && parking.gameObject.scene.IsValid() && !parking.gameObject.activeInHierarchy &&
        !parking.IsChildOf(prepared.transform),"inactive parking required");
   Asset(art);
   Need(art!=prepared && art.name==(moss?"V2_M75_Detail":"V2_AT88_Detail") &&
        art.transform.localPosition.sqrMagnitude<1e-8f &&
        Mathf.Abs(art.transform.localRotation.w)>.99999f &&
        (art.transform.localScale-Vector3.one).sqrMagnitude<1e-8f,"detail asset");
   Detail(art,moss,null);
   if(fitted) Parked(prepared,parking);
   else {
#if UNITY_EDITOR
    if(type!=7 || !prepared.transform.Find("Frame1/Frame2/Frame3/Yaw/Fixture_3"))Asset(prepared);
#else
    Asset(prepared);
#endif
    Need(prepared.name==(type==0?"ws_heavy_cannonlong_carrier":type==2?"ws_heavy_cannonlong_ifv":MBT),
         "stock identity");
   }
   if(foreign) {
    Asset(mbt);Need(mbt!=prepared && mbt!=art && mbt.name==MBT,"type-7 reference");
    CheckHost(mbt,7,false);
   }
   CheckHost(prepared,type,fitted);
   GameObject host=null,added=null;
   SkinnedMeshRenderer[] old=null;
   int changed=0;
   try {
    host=fitted?prepared:Copy(prepared,parking);
    Need(host && (fitted || host!=prepared),"copy");
    Parked(host,parking);
    var tube=Group(host.transform,type);
    var anchor=Anchor(tube);
    var basis=foreign?mbt.transform:host.transform;
    var reference=foreign?Group(basis,7):tube;
    old=Originals(tube);
    if(!fitted) {
     var before=Originals(Group(prepared.transform,type));
     var sample=foreign?Originals(reference):before;
     for(int i=0;i<3;i++)
      Need(old[i]!=before[i] && old[i].sharedMesh==before[i].sharedMesh &&
           before[i].sharedMesh==sample[i].sharedMesh,"stock reference mismatch");
    }
    added=Copy(art,anchor);
    Need(added && added!=art && added.transform.parent==anchor && !added.activeInHierarchy,"local art copy");
    Place(added.transform,anchor,tube,basis,reference,Offset(type,moss),foreign);
    Detail(added,moss,art);
    // Only the three verified private stock draws are replaced. Keep the existing groups and links.
    for(int i=0;i<3;i++) {
     changed=i+1;
     old[i].enabled=false;
     Need(!old[i].enabled,"private renderer exclusion");
    }
    Parked(host,parking);
    ProofOwnership.Exclude(host,old,true);local=added;
    return host;
   } catch {
    if(!fitted) {
     if(host && host!=prepared)Discard(host,parking);
    } else {
     try {
      for(int i=0;i<changed;i++)if(old[i])old[i].enabled=true;
     } finally { if(added && added!=art)Discard(added,parking); }
    }
    throw;
   }
  }
 }
}