// Upper02. Static visual sources only. No template writes, hooks, scene queries or activation.
// The caller owns all returned sources. A HOLD aborts the entire uncommitted batch.
using System;
using System.Collections.Generic;
using UnityEngine;
using U=UnityEngine.Object;
#if !UNITY_EDITOR
using Il2CppInterop.Runtime;
#endif
namespace PreC.Unified {
 public static class FamilyUpper {
  sealed class Spec {
   public readonly string Item,Asset,Tower;
   public readonly int Nodes,Details,Blank,Skins,Links,Animators,Scripts,Initial;
   public readonly string[] Groups,Outside;
   public Spec(string item,string asset,string tower,int nodes,int details,int blank,int skins,int links,int animators,int scripts,int initial,string groups,string outside){
    Item=item;Asset=asset;Tower=tower;Nodes=nodes;Details=details;Blank=blank;Skins=skins;Links=links;
    Animators=animators;Scripts=scripts;Initial=initial;Groups=groups.Split('|');Outside=outside.Split('|');
   }
  }
  static readonly Spec[] Table={
   new Spec("mod_weapon.heavy.cannon_long","ws_heavy_cannonlong_mbt","pf_turret_mbt_dummy/pv_turret_mbt",84,3,0,12,102,2,4,11,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_cannonlong_barrel#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R"),
   new Spec("mod_weapon.heavy.cannon_short","ws_heavy_cannonshort_mbt","pf_turret_mbt_dummy/pv_turret_mbt",87,4,0,10,94,2,4,12,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|cannon_short_LOD0|mbt_adapter_L|mbt_adapter_R|mbt_adapter_middle_lid"),
   new Spec("mod_weapon.heavy.mortar","ws_heavy_mortar_mbt","pf_turret_mbt_dummy/pv_turret_mbt",100,9,0,13,130,2,5,17,"heavy_mortar_barrel_cut#4|mortar_projectile_full#3|pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|mbt_adapter_L|mbt_adapter_R"),
   new Spec("mod_weapon.heavy.twin_hmg","ws_heavy_twinheavymg_mbt","pf_turret_mbt_dummy/pv_turret_mbt",92,7,0,9,90,2,5,15,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|heavy_mg_barrel_cut|heavy_mg_barrel_cut|mbt_adapter_L|mbt_adapter_R|mbt_adapter_middle|mbt_adapter_middle_lid|mbt_adapter_middle_lid_001"),
   new Spec("mod_weapon.heavy.twin_minigun","ws_heavy_twinminigun_mbt","pf_turret_mbt_dummy/pv_turret_mbt",98,9,0,15,108,4,5,17,"minigun_barrel#3|minigun_barrel_001#3|pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|mbt_adapter_L|mbt_adapter_R|mbt_adapter_middle"),
   new Spec("mod_weapon.medium.anti_tank_gun","ws_medium_antitankgun_mbt","pf_turret_mbt_dummy/pv_turret_mbt",91,8,0,9,90,2,4,16,"pv.spg_barrel#4|pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|mbt_adapter_L|mbt_adapter_R|mbt_adapter_middle_lid|mbt_adapter_middle_lid_001"),
   new Spec("mod_weapon.medium.atgm_launcher","ws_medium_atgmlauncher_mbt","pf_turret_mbt_dummy/pv_turret_mbt",81,4,0,9,90,1,5,12,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|pv_turret_mbt_cover#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|atgm_full"),
   new Spec("mod_weapon.medium.auto_laser","ws_medium_autolaser_mbt","pf_turret_mbt_dummy/pv_turret_mbt",83,5,0,9,90,1,6,13,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|autolaser_barrel|autolaser_battery|autolaser_battery_001|mbt_adapter_L|mbt_adapter_R"),
   new Spec("mod_weapon.medium.auto_laser_tier2","ws_medium_autolaser_mbt","pf_turret_mbt_dummy/pv_turret_mbt",83,5,0,9,90,1,6,13,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|autolaser_barrel|autolaser_battery|autolaser_battery_001|mbt_adapter_L|mbt_adapter_R"),
   new Spec("mod_weapon.medium.autocannon","ws_medium_autocannon_mbt","pf_turret_mbt_dummy/pv_turret_mbt",82,5,0,9,90,1,4,13,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|autocannon_barrel_001|mbt_adapter_L|mbt_adapter_R|mbt_adapter_middle_lid|mbt_adapter_middle_lid_001"),
   new Spec("mod_weapon.medium.heavy_flamer","ws_medium_heavyflamer_mbt","pf_turret_mbt_dummy/pv_turret_mbt",82,4,0,9,90,1,5,12,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|heavy_flamer_barrel|heavy_flamer_tank|mbt_adapter_L|mbt_adapter_R"),
   new Spec("mod_weapon.medium.heavy_mg","ws_medium_heavymg_mbt","pf_turret_mbt_dummy/pv_turret_mbt",82,5,0,9,90,1,4,13,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|heavy_mg_barrel_01|mbt_adapter_L|mbt_adapter_R|mbt_adapter_middle_lid|mbt_adapter_middle_lid_001"),
   new Spec("mod_weapon.medium.laser_lance","ws_medium_laserlance_mbt","pf_turret_mbt_dummy/pv_turret_mbt",84,5,0,9,90,1,5,13,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|laserlance_barrel|laserlance_camera|mbt_adapter_L|mbt_adapter_R|mbt_adapter_middle_lid"),
   new Spec("mod_weapon.medium.laser_lance_tier2","ws_medium_laserlance_mbt","pf_turret_mbt_dummy/pv_turret_mbt",84,5,0,9,90,1,5,13,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|laserlance_barrel|laserlance_camera|mbt_adapter_L|mbt_adapter_R|mbt_adapter_middle_lid"),
   new Spec("mod_weapon.medium.minigun","ws_medium_minigun_mbt","pf_turret_mbt_dummy/pv_turret_mbt",85,5,0,12,99,2,4,13,"minigun_barrel_001#3|pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R|mbt_adapter_L|mbt_adapter_R"),
   new Spec("mod_weapon.medium.rocket_launcher","ws_medium_rocketlauncher_mbt","pf_turret_mbt_dummy/pv_turret_mbt",109,9,1,12,120,2,6,14,"marine_walker_rocketlauncher#3|pv.turret_mbt_antenna#3|pv_turret_mbt#3|skm_turret_mbt_antenna#3|sm_marine_walker_antenna#3|sm_marine_walker_rocketlauncher_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R"),
   new Spec("mod_weapon.medium.rocket_organ","ws_medium_rocketorgan_mbt","pv_turret_mbt",116,19,0,17,138,3,9,15,"pv.rocket_organ#4|pv.rocket_organ_001#4|pv.rocket_organ_lower_base#4|pv.rocket_organ_lower_base#4|pv.turret_mbt_antenna#3|pv_turret_mbt#3|pv_turret_mbt_cover#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R"),
   new Spec("mod_weapon.medium.scanner_ground_radar","ws_medium_scanner_mbt","pf_turret_mbt_dummy/pv_turret_mbt",85,4,0,10,94,2,5,12,"pv.turret_mbt_antenna#3|pv_turret_mbt#3|pv_turret_mbt_cover#3|skm_turret_mbt_antenna#3","APC_Turret_Scanner|MBT_Hatch_Cover_L|MBT_Hatch_Cover_R"),
   new Spec("mod_weapon.medium.swarm_airburst_launcher","ws_medium_swarmairburstlauncher_mbt","pf_turret_mbt_dummy/pv_turret_mbt",87,7,0,13,106,2,5,15,"pv.swarm_airburst_launcher#4|pv.turret_mbt_antenna#3|pv_turret_mbt#3|pv_turret_mbt_cover#3|skm_turret_mbt_antenna#3","MBT_Hatch_Cover_L|MBT_Hatch_Cover_R"),
  };
  // Only these exact paths can be excluded. The two antenna sets have identical leaf names.
  static readonly string[] Common={
   "battle_tank_turret_LOD0",
   "battle_tank_turret_LOD1",
   "battle_tank_turret_LOD2",
   "Root/Yaw/AntennaBase/pv.turret_mbt_antenna/mbt_antenna_LOD0",
   "Root/Yaw/AntennaBase/pv.turret_mbt_antenna/mbt_antenna_LOD1",
   "Root/Yaw/AntennaBase/pv.turret_mbt_antenna/mbt_antenna_LOD2",
   "Root/Yaw/AntennaBase/skm_turret_mbt_antenna/mbt_antenna_LOD0",
   "Root/Yaw/AntennaBase/skm_turret_mbt_antenna/mbt_antenna_LOD1",
   "Root/Yaw/AntennaBase/skm_turret_mbt_antenna/mbt_antenna_LOD2",
   "Root/Yaw/AntennaBase/rmc_atv_antenna_back_big/Geo Parent/rmc_atv_antenna_back_big",
   "Root/Yaw/sm.turret_mbt_hatch_covers/MBT_Hatch_Cover_L",
   "Root/Yaw/sm.turret_mbt_hatch_covers/MBT_Hatch_Cover_R",
  };
  static void Need(bool ok,string note){
   if(!ok)throw new InvalidOperationException("HOLD Upper02 "+note);
  }
  static Spec Pick(string item){
   foreach(var s in Table)if(s.Item==item)return s;
   throw new InvalidOperationException("HOLD Upper02 unmapped item "+item);
  }
  static GameObject Copy(GameObject o,Transform p){
#if UNITY_EDITOR
   return PreC.Unified.ProofOwnership.Created(U.Instantiate(o,p,false),p);
#else
   return PreC.Unified.ProofOwnership.Created(U.Instantiate(o,p,false).TryCast<GameObject>(),p);
#endif
  }
  static bool Identity(Transform t){
   return t.localPosition.sqrMagnitude<1e-8f&&(t.localScale-Vector3.one).sqrMagnitude<1e-8f&&Mathf.Abs(t.localRotation.w)>0.99999f;
  }
  // Compare local active flags only. The container itself must stay disabled.
  static bool ActiveBelow(Transform t,Transform root){
   for(var p=t;p;p=p.parent){
    if(!p.gameObject.activeSelf)return false;
    if(p==root)return true;
   }
   throw new InvalidOperationException("HOLD Upper02 unrelated tree");
  }
  static Mesh Geometry(Renderer r){
   var sk=r.GetComponent<SkinnedMeshRenderer>();
   if(sk)return sk.sharedMesh;
   var mf=r.GetComponent<MeshFilter>();return mf?mf.sharedMesh:null;
  }
  // CheckShell copied verbatim from the team's own pinned F01 validator.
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
  static void SameMaterials(Renderer a,Renderer b){
   var aa=a.sharedMaterials;var bb=b.sharedMaterials;
   Need(aa.Length==bb.Length,"material count");
   for(int k=0;k<aa.Length;k++)Need(aa[k]==bb[k],"slot remap");
  }
  // Match transforms by sibling index, not by possibly repeated names.
  static Dictionary<int,Transform> Mirror(Transform a,Transform b,int expected){
   var left=a.GetComponentsInChildren<Transform>(true);var right=b.GetComponentsInChildren<Transform>(true);
   Need(left.Length==expected&&right.Length==expected,"tree size");
   var map=new Dictionary<int,Transform>(expected);
   var originals=new HashSet<int>();
   for(int i=0;i<expected;i++)originals.Add(left[i].GetInstanceID());
   for(int i=0;i<expected;i++){
    var x=left[i];var y=right[i];
    Need(!originals.Contains(y.GetInstanceID())&&x.childCount==y.childCount&&x.gameObject.activeSelf==y.gameObject.activeSelf&&
         !y.gameObject.activeInHierarchy&&x.localPosition==y.localPosition&&x.localScale==y.localScale&&
         Mathf.Abs(Quaternion.Dot(x.localRotation,y.localRotation))>0.99999f,"tree identity/pose");
    if(i==0)Need(x==a&&y==b,"root order");
    else Need(x.name==y.name&&map[x.parent.GetInstanceID()]==y.parent&&x.GetSiblingIndex()==y.GetSiblingIndex(),"tree ancestry");
    map.Add(x.GetInstanceID(),y);
   }
   return map;
  }
  static void InspectShell(GameObject donor,GameObject art){
   var map=Mirror(donor.transform,art.transform,5);
   var old=donor.GetComponentsInChildren<MeshRenderer>(true);
   var ids=new Dictionary<int,Renderer>();
   for(int i=0;i<old.Length;i++){
    var r=map[old[i].transform.GetInstanceID()].GetComponent<MeshRenderer>();
    Need(r&&r.enabled&&r!=old[i]&&Geometry(r)==Geometry(old[i]),"shell leaf mapping");
    SameMaterials(old[i],r);ids.Add(old[i].GetInstanceID(),r);
   }
   var aa=donor.GetComponent<LODGroup>().GetLODs();var bb=art.GetComponent<LODGroup>().GetLODs();
   Need(aa.Length==bb.Length,"shell LOD copy");
   for(int i=0;i<aa.Length;i++){
    var src=aa[i].renderers;var dst=bb[i].renderers;Need(src.Length==dst.Length,"shell level");
    for(int j=0;j<src.Length;j++)Need(dst[j]==ids[src[j].GetInstanceID()],"shell level ownership");
   }
  }
  // 36510 has a non-mesh draw plus its effect. Never read materials/mesh or write flags on either.
  static string VisualType(Component c){
#if UNITY_EDITOR
   return c.GetType().FullName;
#else
   return c.GetIl2CppType().FullName;
#endif
  }
  sealed class VisualSet {
   internal readonly List<Renderer> Geometry=new List<Renderer>();
   internal Renderer Draw;
   internal Behaviour Effect;
   internal int MeshCount,SkinCount,DrawCount,EffectCount;
   internal bool DrawEnabled,EffectEnabled;
   internal Transform DrawNode,EffectNode;
   internal string Counts()=>MeshCount+"M/"+SkinCount+"S/"+DrawCount+"V/"+EffectCount+"E";
   internal static VisualSet Inspect(GameObject obj,string phase){
    var x=new VisualSet();
    var rs=obj.GetComponentsInChildren<Renderer>(true);
    for(int i=0;i<rs.Length;i++){
     var r=rs[i];Need(r,phase+" missing renderer index="+i);
     var name=VisualType(r);
     switch(name){
      case "UnityEngine.MeshRenderer":x.MeshCount++;x.Geometry.Add(r);break;
      case "UnityEngine.SkinnedMeshRenderer":x.SkinCount++;x.Geometry.Add(r);break;
      case "UnityEngine.VFX.VFXRenderer":
       x.DrawCount++;x.Draw=r;x.DrawNode=r.transform;x.DrawEnabled=r.enabled;break;
      default:throw new InvalidOperationException(phase+" unknown renderer "+name+" node="+r.name+" total="+rs.Length);
     }
    }
    var bs=obj.GetComponentsInChildren<Behaviour>(true);
    for(int i=0;i<bs.Length;i++){
     var b=bs[i];Need(b,phase+" missing behaviour index="+i);
     if(VisualType(b)!="UnityEngine.VFX.VisualEffect")continue;
     x.EffectCount++;x.Effect=b;x.EffectNode=b.transform;x.EffectEnabled=b.enabled;
    }
    return x;
   }
   internal bool Fits(int meshes,int skins,int effects){
    return MeshCount==meshes&&SkinCount==skins&&DrawCount==effects&&EffectCount==effects;
   }
   internal void Unchanged(VisualSet after,string phase){
    Need(after.Draw==Draw&&after.Effect==Effect&&after.DrawNode==DrawNode&&after.EffectNode==EffectNode&&
         after.DrawEnabled==DrawEnabled&&after.EffectEnabled==EffectEnabled,phase+" FX identity/owner/flags drift");
   }
  }
  static int ExpectedFX(Spec s)=>s.Asset=="ws_medium_heavyflamer_mbt"?1:0;
  static void VerifyPair(VisualSet old,VisualSet fresh,Dictionary<int,Transform> map,int meshes,int skins,int effects){
   Need((effects==0||effects==1)&&old.Fits(meshes,skins,effects)&&fresh.Fits(meshes,skins,effects),
        "visual count stock="+old.Counts()+" copy="+fresh.Counts()+" expect="+meshes+"M/"+skins+"S/"+effects+"V/"+effects+"E");
   if(effects==0)return;
   Need(old.Draw&&fresh.Draw&&old.Draw!=fresh.Draw&&map[old.DrawNode.GetInstanceID()]==fresh.DrawNode&&
        old.DrawEnabled==fresh.DrawEnabled,"VFXRenderer copy identity/owner/flags");
   Need(old.Effect&&fresh.Effect&&old.Effect!=fresh.Effect&&map[old.EffectNode.GetInstanceID()]==fresh.EffectNode&&
        old.EffectEnabled==fresh.EffectEnabled,"VisualEffect copy identity/owner/flags");
  }
#if UNITY_EDITOR
  internal static void CheckVisualCopiesForEditor(GameObject original,GameObject copy,int meshes,int skins,int effects){
   var map=Mirror(original.transform,copy.transform,original.GetComponentsInChildren<Transform>(true).Length);
   VerifyPair(VisualSet.Inspect(original,"stock"),VisualSet.Inspect(copy,"copy"),map,meshes,skins,effects);
  }
#endif
  static Transform Audit(Spec s,GameObject stock,GameObject clone,VisualSet original,VisualSet fresh,List<Renderer> privateViews,List<bool> initial,HashSet<int> hide){
   var root=stock.transform;var copy=clone.transform;
   var map=Mirror(root,copy,s.Nodes);
   VerifyPair(original,fresh,map,12+s.Details+s.Blank-s.Skins,s.Skins,ExpectedFX(s));
   var basis=root.Find(s.Tower);Need(basis,"missing tower");
   var yaw=basis.Find("Root/Yaw");Need(yaw&&ActiveBelow(yaw,root),"inactive art frame");
   for(var p=yaw;p;p=p.parent)Need(Identity(p),"unverified offset "+s.Asset);
   var port=yaw.Find("turret_mount_03");Need(port&&port.gameObject.activeSelf&&port.childCount==0,"03 unavailable");
   int ports=0;foreach(var t in map.Values)if(t.name=="turret_mount_03")ports++;
   Need(ports==1,"ambiguous 03");
   var anim=clone.GetComponentsInChildren<Animator>(true);
   Need(anim.Length==s.Animators&&stock.GetComponentsInChildren<Animator>(true).Length==s.Animators,"animator count");
   var scripts=clone.GetComponentsInChildren<MonoBehaviour>(true);
   Need(scripts.Length==s.Scripts&&stock.GetComponentsInChildren<MonoBehaviour>(true).Length==s.Scripts,"script count");
   for(int i=0;i<scripts.Length;i++)Need(scripts[i]&&!scripts[i].isActiveAndEnabled,"early activation");
   var common=new Renderer[12];var ids=new HashSet<int>();var commonMesh=new HashSet<int>();
   for(int i=0;i<12;i++){
    var t=basis.Find(Common[i]);Need(t&&t.childCount==0,"common path "+i);
    Renderer r=i<9?(Renderer)t.GetComponent<SkinnedMeshRenderer>():t.GetComponent<MeshRenderer>();
    Need(r&&r.enabled&&Geometry(r)&&ids.Add(r.GetInstanceID())&&
         (i<9?(bool)t.GetComponent<SkinnedMeshRenderer>():(bool)t.GetComponent<MeshRenderer>()),"common class "+i);
    common[i]=r;commonMesh.Add(Geometry(r).GetInstanceID());
   }
   var views=original.Geometry.ToArray();
   var matchedCopies=new HashSet<int>();
   var matches=new Dictionary<int,Renderer>();
   var active=new Dictionary<int,string>();
   int refs=0,skin=0,empty=0,extra=0;
   for(int i=0;i<views.Length;i++){
    var r=views[i];int id=r.GetInstanceID();var target=map[r.transform.GetInstanceID()];
    var sk=r.GetComponent<SkinnedMeshRenderer>();
    Renderer dst=sk?(Renderer)target.GetComponent<SkinnedMeshRenderer>():target.GetComponent<MeshRenderer>();
    Need(dst&&dst!=r&&dst.enabled==r.enabled&&dst.transform.IsChildOf(copy)&&matchedCopies.Add(dst.GetInstanceID()),"renderer remap");
    var mesh=Geometry(r);Need(mesh==Geometry(dst),"geometry remap");
    if(sk){
     var other=target.GetComponent<SkinnedMeshRenderer>();
     Need(other&&mesh&&sk.rootBone&&map[sk.rootBone.GetInstanceID()]==other.rootBone,"skin root");
     var a=sk.bones;var b=other.bones;Need(a.Length==b.Length,"skin length");
     for(int k=0;k<a.Length;k++)Need(a[k]&&map[a[k].GetInstanceID()]==b[k],"skin ownership");
     refs+=1+a.Length;skin++;
    }else Need(r.GetComponent<MeshRenderer>()&&target.GetComponent<MeshRenderer>(),"unknown renderer");
    SameMaterials(r,dst);
    if(ids.Contains(id))Need(hide.Add(dst.GetInstanceID()),"duplicate common");
    else if(!mesh){
     Need(!sk&&s.Blank==1&&r.name=="rocket_launcher_barrel","unexpected empty renderer");empty++;
    }else{Need(!commonMesh.Contains(mesh.GetInstanceID()),"common/detail alias");extra++;}
    if(mesh&&r.enabled&&ActiveBelow(r.transform,root))active.Add(id,r.name);
    matches.Add(id,dst);privateViews.Add(dst);initial.Add(r.enabled);
   }
   Need(hide.Count==12&&empty==s.Blank&&extra==s.Details&&skin==s.Skins&&refs==s.Links&&active.Count==s.Initial,"layout mismatch");
   var gs=stock.GetComponentsInChildren<LODGroup>(true);
   Need(gs.Length==s.Groups.Length&&clone.GetComponentsInChildren<LODGroup>(true).Length==gs.Length,"group count");
   var expected=new List<string>(s.Groups);var seen=new HashSet<int>();int sharedGroups=0;
   for(int i=0;i<gs.Length;i++){
    var g=gs[i];var h=map[g.transform.GetInstanceID()].GetComponent<LODGroup>();
    Need(h&&h!=g&&g.enabled==h.enabled,"group remap");
    var aa=g.GetLODs();var bb=h.GetLODs();
    Need(expected.Remove(g.name+"#"+aa.Length)&&aa.Length==bb.Length,"level structure");
    int owner=-1;
    for(int k=0;k<3;k++)if(common[3*k].transform.parent==g.transform)owner=k;
    if(owner>=0){Need(aa.Length==3,"shared levels");sharedGroups++;}
    for(int j=0;j<aa.Length;j++){
     var a=aa[j].renderers;var b=bb[j].renderers;
     Need(a!=null&&a.Length==1&&b!=null&&b.Length==1&&a[0]&&b[0]&&
          aa[j].screenRelativeTransitionHeight==bb[j].screenRelativeTransitionHeight,"level copy");
     int id=a[0].GetInstanceID();
     Need(seen.Add(id)&&matches[id]==b[0]&&b[0].transform.IsChildOf(h.transform),"level ownership");
     if(owner>=0)Need(a[0]==common[3*owner+j],"common level member");
     if(g.enabled&&ActiveBelow(g.transform,root))active.Remove(id);
    }
   }
   Need(sharedGroups==3&&expected.Count==0&&active.Count==s.Outside.Length,"outside LOD count");
   var outside=new List<string>(s.Outside);
   foreach(string name in active.Values)Need(outside.Remove(name),"outside LOD member "+name);
   return map[yaw.GetInstanceID()];
  }
  public static GameObject Prepare(string receiverId,string itemId,GameObject stock,GameObject shell,Transform parking,out GameObject fitted){
   bool moss=receiverId=="vehicle.chassis_ydmoss_mbt";
   Need(moss||receiverId=="vehicle.chassis_ydsandglassg07_mbt","receiver ID");
   var s=Pick(itemId);
   if(itemId=="mod_weapon.heavy.cannon_long")return PreC.F01.Upper.Prepare(receiverId,stock,shell,parking,out fitted);
   Need(stock&&stock.activeSelf&&stock.name==s.Asset&&!stock.scene.IsValid()&&!stock.transform.parent,"source "+itemId);
   Need(parking&&parking.gameObject.scene.IsValid()&&!parking.gameObject.activeInHierarchy&&
        !parking.IsChildOf(stock.transform),"inactive parking");
   CheckShell(shell,moss);
   GameObject clone=null;
   try{
    var original=VisualSet.Inspect(stock,"stock");
    clone=Copy(stock,parking);
    Need(clone&&clone!=stock&&clone.transform.parent==parking&&!clone.activeInHierarchy&&clone.activeSelf,"private copy");
    var privateViews=new List<Renderer>();var initial=new List<bool>();var hide=new HashSet<int>();
    var fresh=VisualSet.Inspect(clone,"copy");
    var frame=Audit(s,stock,clone,original,fresh,privateViews,initial,hide);
    var masked=new List<Renderer>(12);
    foreach(var view in privateViews)if(hide.Contains(view.GetInstanceID())){view.enabled=false;masked.Add(view);}
    ProofOwnership.Exclude(clone,masked,false);
    var art=Copy(shell,frame);
    Need(art&&art!=shell&&art.transform.parent==frame&&!art.activeInHierarchy&&art.activeSelf&&Identity(art.transform),"shell source");
    InspectShell(shell,art);
    for(int i=0;i<privateViews.Count;i++){
     var r=privateViews[i];Need(r.enabled==(initial[i]&&!hide.Contains(r.GetInstanceID())),"enable drift");
    }
    var final=VisualSet.Inspect(clone,"completed");
    int fx=ExpectedFX(s);
    Need(final.Fits(original.MeshCount+4,original.SkinCount,fx),"completed count "+final.Counts()+" stock="+original.Counts());
    fresh.Unchanged(final,"completed");
    if(fx!=0){
     var check=VisualSet.Inspect(stock,"stock-after");
     Need(check.Fits(original.MeshCount,original.SkinCount,fx),"stock drift "+check.Counts());
     original.Unchanged(check,"stock");
    }
    Need(!clone.activeInHierarchy&&final.Geometry.Count==privateViews.Count+4&&
         clone.GetComponentsInChildren<LODGroup>(true).Length==s.Groups.Length+1&&
         clone.GetComponentsInChildren<Transform>(true).Length==s.Nodes+5,"completed copy");
    fitted=art;return clone;
   }catch(Exception e){
    if(clone&&clone!=stock){
PreC.Unified.ProofOwnership.Retire(clone);
    }
    throw new InvalidOperationException("HOLD Upper02 "+itemId+" "+e.Message,e);
   }
  }
 }
}