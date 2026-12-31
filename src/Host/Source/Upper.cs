// PreC-F01.0. Prepare an exclusive source before consumption. Only the caller owns its lifetime.
using System;
using System.Collections.Generic;
using UnityEngine;
using U = UnityEngine.Object;
#if !UNITY_EDITOR
using Il2CppInterop.Runtime;
#endif

namespace PreC.F01 {
 public static class Upper {
  const string T = "pf_turret_mbt_dummy/pv_turret_mbt";
  const string Y = T + "/Root/Yaw";
  const string A = Y + "/AntennaBase/";
  const string D = Y + "/turret_simple_pitch_001/sk_turret_simple_pitch/Root/Pitch/turret_mount_01/cannonlong_barrel_001/skm_cannonlong_barrel/";
  static void Need(bool ok,string message) {
   if(!ok) throw new InvalidOperationException("PreC-F01 Upper: " + message);
  }
  static GameObject Copy(GameObject asset,Transform parent) {
#if UNITY_EDITOR
   return PreC.Unified.ProofOwnership.Created(U.Instantiate(asset,parent,false),parent);
#else
   return PreC.Unified.ProofOwnership.Created(U.Instantiate(asset,parent,false).TryCast<GameObject>(),parent);
#endif
  }
  static bool Identity(Transform t) {
   return t.localPosition.sqrMagnitude<1e-8f && (t.localScale-Vector3.one).sqrMagnitude<1e-8f &&
          Mathf.Abs(t.localRotation.w)>0.99999f;
  }

  // 0 = detail, 1 = stock shell, 2/3 = the two distinct antenna sets, 4..6 = static trim.
  static int Part(Transform root, Renderer r) {
   string n=r.name;
#if !UNITY_EDITOR
   string path=n;
   for(var p=r.transform.parent;p && p!=root;p=p.parent) path=p.name+"/"+path;
   if(path==Y+"/sm.turret_mbt_hatch_covers/MBT_Hatch_Cover_L") return 4;
   if(path==Y+"/sm.turret_mbt_hatch_covers/MBT_Hatch_Cover_R") return 5;
   if(path==A+"rmc_atv_antenna_back_big/Geo Parent/rmc_atv_antenna_back_big") return 6;
   for(int i=0;i<3;i++) {
    if(path==D+"carrier_long_cannon_LOD"+i) return 0;
    if(path==T+"/battle_tank_turret_LOD"+i) return 1;
    if(path==A+"pv.turret_mbt_antenna/mbt_antenna_LOD"+i) return 2;
    if(path==A+"skm_turret_mbt_antenna/mbt_antenna_LOD"+i) return 3;
   }
#else
   // Anonymous editor cards have no game hierarchy. Their two sets are distinguished by LOD ownership.
   if(n=="MBT_Hatch_Cover_L") return 4;
   if(n=="MBT_Hatch_Cover_R") return 5;
   if(n=="rmc_atv_antenna_back_big") return 6;
   for(int i=0;i<3;i++) {
    if(n=="carrier_long_cannon_LOD"+i) return 0;
    if(n=="battle_tank_turret_LOD"+i) return 1;
    if(n=="mbt_antenna_LOD"+i) return 2;
   }
#endif
   throw new InvalidOperationException("PreC-F01 Upper: unexpected display " + n);
  }
  static Transform Inspect(GameObject host,bool parked,List<Renderer> exclude) {
   var root=host.transform;
   var all=host.GetComponentsInChildren<Transform>(true);
   Transform marker=null;
   for(int i=0;i<all.Length;i++) if(all[i].name=="turret_mount_03") {
    Need(!marker,"duplicate 03"); marker=all[i];
   }
   Need(marker && marker.gameObject.activeSelf && marker.parent && marker.parent.name=="Yaw","03");
   var frame=marker.parent;
   for(var p=frame;p;p=p.parent) {
    Need(p.gameObject.activeSelf && Identity(p),"nonidentity frame");
    if(p==root) break;
   }
   var anim=host.GetComponentsInChildren<Animator>(true);
   var scripts=host.GetComponentsInChildren<MonoBehaviour>(true);
   Need(anim.Length==2 && scripts.Length==4,"animators/scripts");
#if !UNITY_EDITOR
   Need(all.Length==84 && host.GetComponentsInChildren<Component>(true).Length==157 &&
        root.Find(Y)==frame && anim[0].avatar && anim[1].avatar &&
        anim[0].runtimeAnimatorController && anim[1].runtimeAnimatorController,"native signature");
#endif
   if(parked) {
    Need(host.activeSelf && !host.activeInHierarchy,"parking activation");
    for(int i=0;i<scripts.Length;i++) Need(scripts[i] && !scripts[i].isActiveAndEnabled,"early activation");
   }
   var list=host.GetComponentsInChildren<Renderer>(true);
   Need(list.Length==15,"host renderers");
   var roles=new Dictionary<int,int>();
   var counts=new int[7];
   for(int i=0;i<list.Length;i++) {
    var r=list[i]; Need(r && r.enabled && r.sharedMaterials.Length==1 && r.sharedMaterial,"host slot");
    int part=Part(root,r); counts[part]++; roles.Add(r.GetInstanceID(),part);
    if(part!=0 && exclude!=null) exclude.Add(r);
   }
   Need(counts[0]==3 && counts[1]==3 && counts[2]+counts[3]==6 &&
        counts[4]==1 && counts[5]==1 && counts[6]==1,"role count");
#if !UNITY_EDITOR
   Need(counts[2]==3 && counts[3]==3,"antenna groups");
#endif
   var skins=host.GetComponentsInChildren<SkinnedMeshRenderer>(true);
   Need(skins.Length==12,"skin count");
   int refs=0;
   for(int i=0;i<skins.Length;i++) {
    var sk=skins[i]; var bones=sk.bones;
    Need(roles[sk.GetInstanceID()]<4 && sk.sharedMesh && sk.rootBone && sk.rootBone.IsChildOf(root),"skin root");
    refs++;
    for(int j=0;j<bones.Length;j++) { Need(bones[j] && bones[j].IsChildOf(root),"external bone"); refs++; }
   }
   Need(refs==102,"skin references");
   var groups=host.GetComponentsInChildren<LODGroup>(true);
   Need(groups.Length==4,"host LOD groups");
   var seen=new HashSet<int>();
   for(int i=0;i<groups.Length;i++) {
    var levels=groups[i].GetLODs(); int which=-1;
    Need(levels.Length==3,"host tiers");
    for(int j=0;j<3;j++) {
     var rs=levels[j].renderers;
     Need(rs!=null && rs.Length==1 && rs[0] && rs[0].name.EndsWith("_LOD"+j,StringComparison.Ordinal),"host tier");
     int id=rs[0].GetInstanceID();
     Need(roles.ContainsKey(id) && roles[id]<4 && seen.Add(id),"foreign or repeated LOD");
     if(j==0) which=roles[id];
     Need(roles[id]==which,"mixed host tiers");
    }
   }
   return frame;
  }

  // Caller pins bundle hashes and resolves v3/moss/shell or v3/sg/shell. Check the returned object itself.
  static void CheckShell(GameObject shell,bool moss) {
   Need(shell && shell.name==(moss?"V3_MOSS_Shell":"V3_SG_Shell") && shell.activeSelf &&
        !shell.scene.IsValid() && !shell.transform.parent && Identity(shell.transform),"shell asset");
   var group=shell.GetComponent<LODGroup>();
   Need(group && group.enabled && shell.transform.childCount==4 &&
        shell.GetComponentsInChildren<Component>(true).Length==14 &&
        shell.GetComponentsInChildren<MeshRenderer>(true).Length==4,"shell structure");
   var levels=group.GetLODs();
   var names=moss ? new[]{"Bins_LOD0","Casting_LOD0","Foot_LOD0","Roof_LOD0"} :
                    new[]{"Shell_LOD0","Shell_LOD1","Shell_LOD2","Shell_LOD3"};
   var cuts=moss ? new[]{.6f,.3f,0f} : new[]{.45f,.18f,.075f,0f};
   Need(levels.Length==cuts.Length,"shell LOD count");
   var ids=new HashSet<int>();
   for(int i=0;i<4;i++) {
    var t=shell.transform.Find(names[i]);
    Need(t && t.parent==shell.transform && t.gameObject.activeSelf && t.childCount==0,"shell leaf");
    var r=t.GetComponent<MeshRenderer>(); var mf=t.GetComponent<MeshFilter>();
    Need(r && r.enabled && ids.Add(r.GetInstanceID()) && mf && mf.sharedMesh &&
         mf.sharedMesh.name==(moss?"":"SG09_")+names[i],"shell mesh");
    var slots=r.sharedMaterials;
    Need(slots.Length==(moss?1:i<2?7:i==2?6:5),"shell slots");
    for(int j=0;j<slots.Length;j++) Need(slots[j],"missing shell material");
   }
   for(int i=0;i<levels.Length;i++) {
    var rs=levels[i].renderers;
    Need(Mathf.Abs(levels[i].screenRelativeTransitionHeight-cuts[i])<1e-5f &&
         rs!=null && rs.Length==(moss?4:1),"shell threshold or tier");
    var tier=new HashSet<int>();
    for(int j=0;j<rs.Length;j++) Need(rs[j] && ids.Contains(rs[j].GetInstanceID()) &&
     tier.Add(rs[j].GetInstanceID()) && (moss || rs[j].name==names[i]),"shell LOD ownership");
   }
  }

  public static GameObject Prepare(string receiverId, GameObject stock, GameObject shell, Transform parking,out GameObject fitted) {
   fitted=null;
   bool moss=receiverId=="vehicle.chassis_ydmoss_mbt";
   bool control=receiverId=="vehicle.chassis_mbt_battle_tank";
   Need(moss || control || receiverId=="vehicle.chassis_ydsandglassg07_mbt","receiver ID");
   Need(stock && stock.name=="ws_heavy_cannonlong_mbt" && stock.activeSelf,"stock source");
#if !UNITY_EDITOR
   Need(!stock.scene.IsValid() && !stock.transform.parent,"stock asset required");
#endif
   Inspect(stock,false,null);
   if(control) { Need(ReferenceEquals(shell,null),"control shell"); return stock; }
   Need(parking && parking.gameObject.scene.IsValid() && !parking.gameObject.activeInHierarchy &&
        !parking.IsChildOf(stock.transform),"inactive parking required");
   CheckShell(shell,moss);
   GameObject clone=null;
   try {
    clone=Copy(stock,parking);
    Need(clone && clone!=stock && clone.transform.parent==parking,"private copy");
    var hidden=new List<Renderer>(12);
    var frame=Inspect(clone,true,hidden);
    Need(hidden.Count==12,"exclusion count");
    // One pre-consumption edit on the private copy. Retain every object, renderer, bone and LOD reference.
    foreach(var r in hidden) r.enabled=false;
    PreC.Unified.ProofOwnership.Exclude(clone,hidden,false);
    var art=Copy(shell,frame);
    Need(art && art!=shell && art.transform.parent==frame && art.activeSelf && !art.activeInHierarchy &&
         Identity(art.transform),"shell copy");
    var views=clone.GetComponentsInChildren<Renderer>(true);
    int enabled=0;
    for(int i=0;i<views.Length;i++) if(views[i].enabled) enabled++;
    Need(views.Length==19 && enabled==7 && clone.GetComponentsInChildren<LODGroup>(true).Length==5 &&
         !clone.activeInHierarchy,"private source totals");
    fitted=art;return clone;
   } catch {
    if(clone && clone!=stock) {
PreC.Unified.ProofOwnership.Retire(clone);
    }
    throw;
   }
  }
 }
}
