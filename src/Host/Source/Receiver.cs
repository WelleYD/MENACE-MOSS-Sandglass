// PreC-F01.0, team 3. Standalone read-only library; call once on unloaded-scene prefab assets.
// The caller must authenticate bundle digests and address keys in Catalog.json BEFORE loading.
// The in-memory checks cover component layout and ownership, never substitute for byte provenance.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace PreC.F01 {
 public static class Receiver {
  static void Need(bool ok,string why) {
   if(!ok) throw new InvalidOperationException("PreC-F01 receiver: "+why);
  }
  public static void Validate(string receiverId, GameObject empty, GameObject seat, GameObject shell) {
   bool moss=receiverId=="vehicle.chassis_ydmoss_mbt";
   Need(moss||receiverId=="vehicle.chassis_ydsandglassg07_mbt","unsupported receiver "+receiverId);
   Need(empty&&seat&&shell&&empty!=seat&&empty!=shell&&seat!=shell,"missing or aliased input");
   string prefix=moss?"V3_MOSS_":"V3_SG_";
   var pair=new Ownership();
   var e=new View(empty,prefix+"Empty",pair);
   var s=new View(seat,prefix+"Seat",pair);
   var h=new View(shell,prefix+"Shell",new Ownership());
   if(moss){ MossBody(e,false); MossBody(s,true); MossShell(h); }
   else { SandglassBody(e,false); SandglassBody(s,true); SandglassShell(h); }
   Need(e.Controller&&e.Controller==s.Controller&&!h.Controller,"shared wheel source or unexpected upper host");
  }
  // Only local reference equivalence within a single authenticated bundle, never persistent IDs.
  sealed class Ownership {
   readonly Dictionary<string,int> expected=new Dictionary<string,int>(StringComparer.Ordinal);
   readonly Dictionary<int,string> actual=new Dictionary<int,string>();
   public void Bind(string key,Material mat,string why) {
    int id=mat.GetInstanceID(),known;string used;
    Need(!expected.TryGetValue(key,out known)||known==id,why+" split source");
    Need(!actual.TryGetValue(id,out used)||used==key,why+" aliased sources");
    expected[key]=id;actual[id]=key;
   }
  }
  static bool Near(float a,float b){return Math.Abs(a-b)<=0.00002f;}
  static bool Vec(Vector3 v,float x,float y,float z){return Near(v.x,x)&&Near(v.y,y)&&Near(v.z,z);}
  sealed class View {
   readonly GameObject asset;
   readonly string tag;
   readonly Ownership owner;
   readonly List<Transform> nodes=new List<Transform>();
   readonly Dictionary<int,Renderer> draws=new Dictionary<int,Renderer>();
   readonly HashSet<int> groups=new HashSet<int>();
   readonly HashSet<int> transforms=new HashSet<int>();
   int skins;
   public RuntimeAnimatorController Controller {get;private set;}
   public View(GameObject x,string name,Ownership bind){
    asset=x;tag=name;owner=bind;
    Need(x.name==name && x.activeSelf && !x.scene.IsValid() && !x.transform.parent,tag+" must be a detached prefab");
    Need(x.GetComponentsInChildren<MonoBehaviour>(true).Length==0,tag+" unexpected behaviour");
   }
   // Indices refer to expected parent paths, never to sibling order.
   public void Node(int parent,string leaf,bool active,float x,float y,float z,float a,float b,float c,float w,float sx,float sy,float sz){
    var t=parent<0?asset.transform:nodes[parent].Find(leaf);
    string at=tag+" node "+nodes.Count+" "+leaf;
    Need(t&&t.gameObject.activeSelf==active&&transforms.Add(t.GetInstanceID()),at+" missing, repeated or wrong activeSelf");
    var q=t.localRotation;
    float sign=q.x*a+q.y*b+q.z*c+q.w*w<0?-1:1;
    Need(Vec(t.localPosition,x,y,z)&&Vec(t.localScale,sx,sy,sz)&&Near(q.x,sign*a)&&Near(q.y,sign*b)&&Near(q.z,sign*c)&&Near(q.w,sign*w),at+" local TRS");
    nodes.Add(t);
   }
   public void Seat(int index,bool open,float x,float y,float z){
    Transform seat=nodes[index];
    Need(seat.childCount==(open?0:1),tag+" mount occupancy");
    Vector3 p=Vector3.zero;
    for(var n=seat;n;n=n.parent)p=n.localPosition+n.localRotation*Vector3.Scale(n.localScale,p);
    Need(Vec(p,x,y,z),tag+" chassis_mount_01 offset");
   }
   public void Draw(int i,string meshName,int vertices,int[] indices,int off,int root,int[] boneIds){
    var t=nodes[i];var r=t.GetComponent<Renderer>();string at=tag+" "+t.name;
    Need(r&&r.enabled&&!r.forceRenderingOff,at+" renderer");
    Mesh mesh;
    if(off>=0){
     var skin=t.GetComponent<SkinnedMeshRenderer>();skins++;
     Need(skin&&skin.updateWhenOffscreen==(off==1)&&skin.rootBone==nodes[root],at+" rig");
     var bones=skin.bones;
     Need(bones.Length==boneIds.Length,at+" bone count");
     for(int j=0;j<bones.Length;j++) Need(bones[j]==nodes[boneIds[j]],at+" bone "+j);
     mesh=skin.sharedMesh;
    }else{
     var filter=t.GetComponent<MeshFilter>();
     Need(t.GetComponent<MeshRenderer>()&&filter,at+" static geometry");
     mesh=filter.sharedMesh;
    }
    Need(mesh&&mesh.name==meshName&&mesh.vertexCount==vertices&&mesh.subMeshCount==indices.Length,at+" mesh");
    Need(r.sharedMaterials.Length==indices.Length,at+" slot count");
    for(int j=0;j<indices.Length;j++)Need(mesh.GetIndexCount(j)==(uint)indices[j],at+" submesh "+j);
    draws.Add(i,r);
   }
   public Material Slot(int i,int slot,string id,string name){
    var r=draws[i];var m=r.sharedMaterials[slot];string at=tag+" "+r.name+"["+slot+"]";
    Need(m&&m.name==name&&m.shader&&m.shader.name=="Menace/building",at+" source material");
    owner.Bind(id,m,at);
    return m;
   }
   public void Map(Material m,string property,string texture,int width,int height){
    Need(m.HasProperty(property),tag+" "+m.name+" missing "+property);
    var map=m.GetTexture(property);
    var st=m.GetTextureScale(property);var ofs=m.GetTextureOffset(property);
    Need(map&&map.name==texture&&map.width==width&&map.height==height&&Near(st.x,1)&&Near(st.y,1)&&Near(ofs.x,0)&&Near(ofs.y,0),tag+" "+m.name+" "+property);
   }
   public void Level(int i,int level,int count,float cut,float size,float x,float y,float z,int[] ids){
    var g=nodes[i].GetComponent<LODGroup>();string at=tag+" "+nodes[i].name+" LOD "+level;
    Need(g&&g.enabled&&g.lodCount==count&&Near(g.size,size)&&Vec(g.localReferencePoint,x,y,z),at+" group");
    groups.Add(i);
    var l=g.GetLODs()[level];var rr=l.renderers;
    Need(Near(l.screenRelativeTransitionHeight,cut)&&rr.Length==ids.Length,at+" threshold or membership count");
    for(int j=0;j<rr.Length;j++)Need(rr[j]==draws[ids[j]],at+" renderer "+j);
   }
   public void Wheels(int index,string controller,string[] names,float[] seconds){
    var a=nodes[index].GetComponent<Animator>();
    Need(a&&a.enabled&&!a.applyRootMotion&&a.keepAnimatorStateOnDisable&&a.cullingMode==AnimatorCullingMode.AlwaysAnimate,tag+" wheel animator");
    Controller=a.runtimeAnimatorController;
    Need(Controller&&Controller.name==controller,tag+" wheel controller");
    var clips=Controller.animationClips;Need(clips.Length==names.Length,tag+" clip count");
    for(int i=0;i<names.Length;i++){
     int matches=0;
     for(int j=0;j<clips.Length;j++){
      var clip=clips[j];
      if(clip&&clip.name==names[i]&&clip.isLooping&&Near(clip.length,seconds[i]))matches++;
     }
     Need(matches==1,tag+" loop "+names[i]);
    }
   }
   public void Finish(bool shell){
    Need(nodes.Count==asset.GetComponentsInChildren<Transform>(true).Length,tag+" unexpected transform");
    Need(draws.Count==asset.GetComponentsInChildren<Renderer>(true).Length&&skins==asset.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length,tag+" renderer inventory");
    Need(draws.Count-skins==asset.GetComponentsInChildren<MeshFilter>(true).Length,tag+" static mesh inventory");
    Need(groups.Count==asset.GetComponentsInChildren<LODGroup>(true).Length,tag+" LOD inventory");
    Need(asset.GetComponentsInChildren<Animator>(true).Length==(shell?0:1),tag+" unexpected host");
   }
  }
  // Generated from the four frozen bundles. Node() receives parent index, name, activeSelf and source-local TRS.
  static void MossBodyMat0(View v,int i,int s){
   var m=v.Slot(i,s,"-3664945655128369537","baked_MW01_Ash_L2");
   v.Map(m,"_BaseColorMap","MW01_L2_BaseColor",512,512);
   v.Map(m,"_MaskMap","_jiangyu_neutral_mask",1,1);
   v.Map(m,"_NormalMap","MW01_L2_Normal",512,512);
  }
  static void MossBodyMat1(View v,int i,int s){
   var m=v.Slot(i,s,"5823937502899051610","baked_MW01_Ash_L1");
   v.Map(m,"_BaseColorMap","MW01_L1_BaseColor",1024,1024);
   v.Map(m,"_MaskMap","_jiangyu_neutral_mask",1,1);
   v.Map(m,"_NormalMap","MW01_L1_Normal",1024,1024);
  }
  static void MossBodyMat2(View v,int i,int s){
   var m=v.Slot(i,s,"6538247907450053572","baked_Moss05_L0_PBR");
   v.Map(m,"_BaseColorMap","Moss06_L0_BaseColor",2048,2048);
   v.Map(m,"_MaskMap","_jiangyu_neutral_mask",1,1);
   v.Map(m,"_NormalMap","Moss06_L0_Normal",2048,2048);
  }
  static void MossBodyMat3(View v,int i,int s){
   var m=v.Slot(i,s,"683114028945462191","baked_Moss06_L0_PBR");
   v.Map(m,"_BaseColorMap","Moss06_L0_BaseColor",2048,2048);
   v.Map(m,"_MaskMap","_jiangyu_neutral_mask",1,1);
   v.Map(m,"_NormalMap","Moss06_L0_Normal",2048,2048);
  }
  static void MossBodyMat4(View v,int i,int s){
   var m=v.Slot(i,s,"939779133447386743","baked_MW01_Ash_L0");
   v.Map(m,"_BaseColorMap","MW01_L0_BaseColor",2048,2048);
   v.Map(m,"_MaskMap","_jiangyu_neutral_mask",1,1);
   v.Map(m,"_NormalMap","MW01_L0_Normal",2048,2048);
  }
  static void MossBody(View v,bool seat){
    v.Node(-1,".",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"dust01",true,0f,0.501332521f,-3.17874193f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"exhaust01",true,0f,2.09139705f,-3.17874193f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"rotator",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(3,"MOSS05_Band_L",true,0f,1.30089498f,0.0805099979f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(3,"MOSS05_Band_R",true,0f,1.30089498f,0.0805099979f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(3,"MOSS05_Wheel_L",true,0f,1.30089498f,0.0805099979f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(3,"MOSS05_Wheel_R",true,0f,1.30089498f,0.0805099979f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(3,"__jiangyu_timer",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(3,"mesh",true,0f,0.0500000007f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(3,"mesh_destroyed",false,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(9,"C1SkinSpace",true,0f,-0.0500000007f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(9,"pv_mbt_chassis",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(10,"pv.mbt_chassis_destroyed",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(11,"MOSS05_Band_L_View",true,0f,1.30089498f,0.0805099979f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(11,"MOSS05_Band_R_View",true,0f,1.30089498f,0.0805099979f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(11,"MOSS05_Wheel_L_View",true,0f,1.30089498f,0.0805099979f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(11,"MOSS05_Wheel_R_View",true,0f,1.30089498f,0.0805099979f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(12,"Root",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(13,"Root",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(18,"Chassis",true,0f,1.25089502f,0.0805099979f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(19,"Chassis",true,0f,1.18247104f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"Body_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"Fenders_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"MOSS05_Band_L_Rig",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"MOSS05_Band_R_Rig",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"MOSS05_Wheel_L_Rig",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"MOSS05_Wheel_R_Rig",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"Seat_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"Stow_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"chassis_mount_01",true,0f,0.689105988f,0.0394899994f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(20,"damage",true,-0.0828182027f,0.699808121f,-1.5353694f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(21,"MW01",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(21,"damage",true,-0.0828182027f,0.818232298f,-1.45485842f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_00",true,-1.84327483f,-0.647233844f,-2.89692497f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_01",true,-1.84327483f,-0.723464489f,-2.76232672f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_02",true,-1.84327483f,-0.799695194f,-2.62772846f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_03",true,-1.84327483f,-0.875925899f,-2.49313021f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_04",true,-1.84327483f,-0.952156544f,-2.35853195f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_05",true,-1.84327483f,-1.0229007f,-2.2212081f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_06",true,-1.84327483f,-1.05127501f,-2.06987858f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_07",true,-1.84327483f,-1.05135143f,-1.91519296f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_08",true,-1.84327483f,-1.05135143f,-1.76050675f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_09",true,-1.84327483f,-1.05135143f,-1.60582054f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_10",true,-1.84327483f,-1.05135143f,-1.45113444f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_11",true,-1.84327483f,-1.05135143f,-1.29644823f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_12",true,-1.84327483f,-1.05135143f,-1.14176202f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_13",true,-1.84327483f,-1.05135143f,-0.987075865f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_14",true,-1.84327483f,-1.05135143f,-0.832389712f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_15",true,-1.84327483f,-1.05135143f,-0.677703559f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_16",true,-1.84327483f,-1.05135143f,-0.523017347f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_17",true,-1.84327483f,-1.05135143f,-0.368331164f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_18",true,-1.84327483f,-1.05135143f,-0.213644981f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_19",true,-1.84327483f,-1.05135143f,-0.0589588061f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_20",true,-1.84327483f,-1.05135143f,0.0957273617f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_21",true,-1.84327483f,-1.05135143f,0.250413537f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_22",true,-1.84327483f,-1.05135143f,0.40509972f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_23",true,-1.84327483f,-1.05135143f,0.559785843f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_24",true,-1.84327483f,-1.05135143f,0.714472055f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_25",true,-1.84327483f,-1.05135143f,0.869158208f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_26",true,-1.84327483f,-1.05135143f,1.02384436f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_27",true,-1.84327483f,-1.05135143f,1.17853057f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_28",true,-1.84327483f,-1.05135143f,1.33321679f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_29",true,-1.84327483f,-1.05135143f,1.48790288f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_30",true,-1.84327483f,-1.05135143f,1.64258909f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_31",true,-1.84327483f,-1.05135143f,1.7972753f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_32",true,-1.84327483f,-1.05135143f,1.9519614f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_33",true,-1.84327483f,-1.05135143f,2.10664773f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_34",true,-1.84327483f,-1.05135143f,2.26133394f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_35",true,-1.84327483f,-1.04279423f,2.41546988f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_36",true,-1.84327483f,-0.990576863f,2.56056881f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_37",true,-1.84327483f,-0.926250339f,2.70124531f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_38",true,-1.84327483f,-0.861923933f,2.84192204f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_39",true,-1.84327483f,-0.797597468f,2.98259878f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_40",true,-1.84327483f,-0.733271003f,3.12327528f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_41",true,-1.84327483f,-0.668944597f,3.26395202f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_42",true,-1.84327483f,-0.602054656f,3.40332699f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_43",true,-1.84327483f,-0.496785522f,3.51521492f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_44",true,-1.84327483f,-0.355868816f,3.5763948f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_45",true,-1.84327483f,-0.202245116f,3.57690692f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_46",true,-1.84327483f,-0.0609236956f,3.51666784f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_47",true,-1.84327483f,0.0450890064f,3.40548396f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_48",true,-1.84327483f,0.0985344648f,3.26145601f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_49",true,-1.84327483f,0.102935553f,3.1069932f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_50",true,-1.84327483f,0.102935553f,2.95230699f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_51",true,-1.84327483f,0.102935553f,2.79762077f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_52",true,-1.84327483f,0.102935553f,2.6429348f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_53",true,-1.84327483f,0.102935553f,2.48824859f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_54",true,-1.84327483f,0.102935553f,2.33356237f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_55",true,-1.84327483f,0.102935553f,2.17887616f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_56",true,-1.84327483f,0.102935553f,2.02418995f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_57",true,-1.84327483f,0.102935553f,1.86950374f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_58",true,-1.84327483f,0.102935553f,1.71481752f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_59",true,-1.84327483f,0.102935553f,1.56013131f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_60",true,-1.84327483f,0.102935553f,1.40544522f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_61",true,-1.84327483f,0.102935553f,1.25075901f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_62",true,-1.84327483f,0.102935553f,1.09607279f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_63",true,-1.84327483f,0.102935553f,0.9413867f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_64",true,-1.84327483f,0.102935553f,0.786700487f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_65",true,-1.84327483f,0.102935553f,0.632014275f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_66",true,-1.84327483f,0.102935553f,0.477328151f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_67",true,-1.84327483f,0.102935553f,0.322641969f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_68",true,-1.84327483f,0.102935553f,0.167955786f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_69",true,-1.84327483f,0.102935553f,0.0132696256f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_70",true,-1.84327483f,0.102935553f,-0.14141655f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_71",true,-1.84327483f,0.102935553f,-0.296102732f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_72",true,-1.84327483f,0.102935553f,-0.450788885f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_73",true,-1.84327483f,0.102935553f,-0.605475068f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_74",true,-1.84327483f,0.102935553f,-0.760161281f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_75",true,-1.84327483f,0.102935553f,-0.914847434f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_76",true,-1.84327483f,0.102935553f,-1.06953359f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_77",true,-1.84327483f,0.102935553f,-1.2242198f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_78",true,-1.84327483f,0.102935553f,-1.37890601f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_79",true,-1.84327483f,0.102935553f,-1.5335921f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_80",true,-1.84327483f,0.102935553f,-1.68827832f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_81",true,-1.84327483f,0.102935553f,-1.84296453f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_82",true,-1.84327483f,0.102935553f,-1.99765062f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_83",true,-1.84327483f,0.102935553f,-2.15233684f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_84",true,-1.84327483f,0.102935553f,-2.30702281f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_85",true,-1.84327483f,0.102935553f,-2.46170902f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_86",true,-1.84327483f,0.102935553f,-2.61639524f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_87",true,-1.84327483f,0.102935553f,-2.77108145f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_88",true,-1.84327483f,0.074082613f,-2.9219799f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_89",true,-1.84327483f,-0.0120177269f,-3.04920912f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_90",true,-1.84327483f,-0.141388416f,-3.13205647f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_91",true,-1.84327483f,-0.292968631f,-3.15703535f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_92",true,-1.84327483f,-0.442081809f,-3.1200788f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(24,"Band_L_93",true,-1.84327483f,-0.564452827f,-3.02720332f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_00",true,1.84327483f,-0.647233844f,-2.89692497f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_01",true,1.84327483f,-0.723464489f,-2.76232672f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_02",true,1.84327483f,-0.799695194f,-2.62772846f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_03",true,1.84327483f,-0.875925899f,-2.49313021f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_04",true,1.84327483f,-0.952156544f,-2.35853195f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_05",true,1.84327483f,-1.0229007f,-2.2212081f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_06",true,1.84327483f,-1.05127501f,-2.06987858f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_07",true,1.84327483f,-1.05135143f,-1.91519296f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_08",true,1.84327483f,-1.05135143f,-1.76050675f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_09",true,1.84327483f,-1.05135143f,-1.60582054f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_10",true,1.84327483f,-1.05135143f,-1.45113444f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_11",true,1.84327483f,-1.05135143f,-1.29644823f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_12",true,1.84327483f,-1.05135143f,-1.14176202f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_13",true,1.84327483f,-1.05135143f,-0.987075865f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_14",true,1.84327483f,-1.05135143f,-0.832389712f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_15",true,1.84327483f,-1.05135143f,-0.677703559f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_16",true,1.84327483f,-1.05135143f,-0.523017347f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_17",true,1.84327483f,-1.05135143f,-0.368331164f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_18",true,1.84327483f,-1.05135143f,-0.213644981f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_19",true,1.84327483f,-1.05135143f,-0.0589588061f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_20",true,1.84327483f,-1.05135143f,0.0957273617f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_21",true,1.84327483f,-1.05135143f,0.250413537f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_22",true,1.84327483f,-1.05135143f,0.40509972f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_23",true,1.84327483f,-1.05135143f,0.559785843f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_24",true,1.84327483f,-1.05135143f,0.714472055f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_25",true,1.84327483f,-1.05135143f,0.869158208f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_26",true,1.84327483f,-1.05135143f,1.02384436f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_27",true,1.84327483f,-1.05135143f,1.17853057f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_28",true,1.84327483f,-1.05135143f,1.33321679f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_29",true,1.84327483f,-1.05135143f,1.48790288f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_30",true,1.84327483f,-1.05135143f,1.64258909f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_31",true,1.84327483f,-1.05135143f,1.7972753f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_32",true,1.84327483f,-1.05135143f,1.9519614f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_33",true,1.84327483f,-1.05135143f,2.10664773f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_34",true,1.84327483f,-1.05135143f,2.26133394f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_35",true,1.84327483f,-1.04279423f,2.41546988f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_36",true,1.84327483f,-0.990576863f,2.56056881f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_37",true,1.84327483f,-0.926250339f,2.70124531f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_38",true,1.84327483f,-0.861923933f,2.84192204f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_39",true,1.84327483f,-0.797597468f,2.98259878f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_40",true,1.84327483f,-0.733271003f,3.12327528f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_41",true,1.84327483f,-0.668944597f,3.26395202f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_42",true,1.84327483f,-0.602054656f,3.40332699f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_43",true,1.84327483f,-0.496785522f,3.51521492f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_44",true,1.84327483f,-0.355868816f,3.5763948f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_45",true,1.84327483f,-0.202245116f,3.57690692f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_46",true,1.84327483f,-0.0609236956f,3.51666784f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_47",true,1.84327483f,0.0450890064f,3.40548396f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_48",true,1.84327483f,0.0985344648f,3.26145601f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_49",true,1.84327483f,0.102935553f,3.1069932f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_50",true,1.84327483f,0.102935553f,2.95230699f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_51",true,1.84327483f,0.102935553f,2.79762077f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_52",true,1.84327483f,0.102935553f,2.6429348f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_53",true,1.84327483f,0.102935553f,2.48824859f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_54",true,1.84327483f,0.102935553f,2.33356237f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_55",true,1.84327483f,0.102935553f,2.17887616f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_56",true,1.84327483f,0.102935553f,2.02418995f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_57",true,1.84327483f,0.102935553f,1.86950374f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_58",true,1.84327483f,0.102935553f,1.71481752f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_59",true,1.84327483f,0.102935553f,1.56013131f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_60",true,1.84327483f,0.102935553f,1.40544522f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_61",true,1.84327483f,0.102935553f,1.25075901f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_62",true,1.84327483f,0.102935553f,1.09607279f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_63",true,1.84327483f,0.102935553f,0.9413867f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_64",true,1.84327483f,0.102935553f,0.786700487f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_65",true,1.84327483f,0.102935553f,0.632014275f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_66",true,1.84327483f,0.102935553f,0.477328151f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_67",true,1.84327483f,0.102935553f,0.322641969f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_68",true,1.84327483f,0.102935553f,0.167955786f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_69",true,1.84327483f,0.102935553f,0.0132696256f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_70",true,1.84327483f,0.102935553f,-0.14141655f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_71",true,1.84327483f,0.102935553f,-0.296102732f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_72",true,1.84327483f,0.102935553f,-0.450788885f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_73",true,1.84327483f,0.102935553f,-0.605475068f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_74",true,1.84327483f,0.102935553f,-0.760161281f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_75",true,1.84327483f,0.102935553f,-0.914847434f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_76",true,1.84327483f,0.102935553f,-1.06953359f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_77",true,1.84327483f,0.102935553f,-1.2242198f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_78",true,1.84327483f,0.102935553f,-1.37890601f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_79",true,1.84327483f,0.102935553f,-1.5335921f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_80",true,1.84327483f,0.102935553f,-1.68827832f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_81",true,1.84327483f,0.102935553f,-1.84296453f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_82",true,1.84327483f,0.102935553f,-1.99765062f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_83",true,1.84327483f,0.102935553f,-2.15233684f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_84",true,1.84327483f,0.102935553f,-2.30702281f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_85",true,1.84327483f,0.102935553f,-2.46170902f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_86",true,1.84327483f,0.102935553f,-2.61639524f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_87",true,1.84327483f,0.102935553f,-2.77108145f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_88",true,1.84327483f,0.074082613f,-2.9219799f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_89",true,1.84327483f,-0.0120177269f,-3.04920912f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_90",true,1.84327483f,-0.141388416f,-3.13205647f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_91",true,1.84327483f,-0.292968631f,-3.15703535f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_92",true,1.84327483f,-0.442081809f,-3.1200788f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(25,"Band_R_93",true,1.84327483f,-0.564452827f,-3.02720332f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(26,"Wheel_L_01",true,-1.84327483f,-0.277814031f,-2.77658749f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(26,"Wheel_L_02",true,-1.84327483f,-0.588694155f,-2.06146955f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(26,"Wheel_L_03",true,-1.84327483f,-0.588694155f,-1.19198668f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(26,"Wheel_L_04",true,-1.84327483f,-0.588694155f,-0.312002897f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(26,"Wheel_L_05",true,-1.84327483f,-0.588694155f,0.579531968f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(26,"Wheel_L_06",true,-1.84327483f,-0.588694155f,1.4584657f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(26,"Wheel_L_07",true,-1.84327483f,-0.588694155f,2.32689857f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(26,"Wheel_L_08",true,-1.84327483f,-0.277814031f,3.20373201f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(27,"Wheel_R_01",true,1.84327483f,-0.277814031f,-2.77658749f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(27,"Wheel_R_02",true,1.84327483f,-0.588694155f,-2.06146955f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(27,"Wheel_R_03",true,1.84327483f,-0.588694155f,-1.19198668f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(27,"Wheel_R_04",true,1.84327483f,-0.588694155f,-0.312002897f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(27,"Wheel_R_05",true,1.84327483f,-0.588694155f,0.579531968f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(27,"Wheel_R_06",true,1.84327483f,-0.588694155f,1.4584657f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(27,"Wheel_R_07",true,1.84327483f,-0.588694155f,2.32689857f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(27,"Wheel_R_08",true,1.84327483f,-0.277814031f,3.20373201f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(32,"MW01_Base_LOD0",true,0f,-3.08899331e-07f,4.22884511e-07f,0f,0.70710659f,0.707106948f,0f,1f,1f,1f);
    v.Node(32,"MW01_Base_LOD1",true,0f,-3.08899331e-07f,4.22884511e-07f,0f,0.70710659f,0.707106948f,0f,1f,1f,1f);
    v.Node(32,"MW01_Base_LOD2",true,0f,-3.08899331e-07f,4.22884511e-07f,0f,0.70710659f,0.707106948f,0f,1f,1f,1f);
    v.Node(32,"MW01_Crown_LOD0",true,0f,-3.08899331e-07f,4.22884511e-07f,0f,0.70710659f,0.707106948f,0f,1f,1f,1f);
    v.Node(32,"MW01_Crown_LOD1",true,0f,-3.08899331e-07f,4.22884511e-07f,0f,0.70710659f,0.707106948f,0f,1f,1f,1f);
    v.Node(32,"MW01_Crown_LOD2",true,0f,-3.08899331e-07f,4.22884511e-07f,0f,0.70710659f,0.707106948f,0f,1f,1f,1f);
    v.Node(32,"MW01_Shell_LOD0",true,0f,-3.08899331e-07f,4.22884511e-07f,0f,0.70710659f,0.707106948f,0f,1f,1f,1f);
    v.Node(32,"MW01_Shell_LOD1",true,0f,-3.08899331e-07f,4.22884511e-07f,0f,0.70710659f,0.707106948f,0f,1f,1f,1f);
    v.Node(32,"MW01_Shell_LOD2",true,0f,-3.08899331e-07f,4.22884511e-07f,0f,0.70710659f,0.707106948f,0f,1f,1f,1f);
    v.Draw(14,"MOSS05_Band_L",4888,new int[]{7332},1,127,new int[]{34,35,36,37,38,39,40,41,42,43,44,45,46,47,48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127});
    MossBodyMat2(v,14,0);
    v.Draw(15,"MOSS05_Band_R",4888,new int[]{7332},1,221,new int[]{128,129,130,131,132,133,134,135,136,137,138,139,140,141,142,143,144,145,146,147,148,149,150,151,152,153,154,155,156,157,158,159,160,161,162,163,164,165,166,167,168,169,170,171,172,173,174,175,176,177,178,179,180,181,182,183,184,185,186,187,188,189,190,191,192,193,194,195,196,197,198,199,200,201,202,203,204,205,206,207,208,209,210,211,212,213,214,215,216,217,218,219,220,221});
    MossBodyMat2(v,15,0);
    v.Draw(16,"MOSS05_Wheel_L",2688,new int[]{6336},1,229,new int[]{222,223,224,225,226,227,228,229});
    MossBodyMat2(v,16,0);
    v.Draw(17,"MOSS05_Wheel_R",2688,new int[]{6336},1,237,new int[]{230,231,232,233,234,235,236,237});
    MossBodyMat2(v,17,0);
    v.Draw(22,"Body_LOD0",2442,new int[]{5556},-1,-1,new int[]{});
    MossBodyMat3(v,22,0);
    v.Draw(23,"Fenders_LOD0",10622,new int[]{25932},-1,-1,new int[]{});
    MossBodyMat3(v,23,0);
    v.Draw(28,"Seat_LOD0",272,new int[]{744},-1,-1,new int[]{});
    MossBodyMat3(v,28,0);
    v.Draw(29,"Stow_LOD0",1675,new int[]{5496},-1,-1,new int[]{});
    MossBodyMat3(v,29,0);
    v.Draw(238,"MW01_Base_LOD0",10592,new int[]{20832},-1,-1,new int[]{});
    MossBodyMat4(v,238,0);
    v.Draw(239,"MW01_Base_LOD1",3840,new int[]{7488},-1,-1,new int[]{});
    MossBodyMat1(v,239,0);
    v.Draw(240,"MW01_Base_LOD2",1664,new int[]{3264},-1,-1,new int[]{});
    MossBodyMat0(v,240,0);
    v.Draw(241,"MW01_Crown_LOD0",5957,new int[]{17667},-1,-1,new int[]{});
    MossBodyMat4(v,241,0);
    v.Draw(242,"MW01_Crown_LOD1",2677,new int[]{5925},-1,-1,new int[]{});
    MossBodyMat1(v,242,0);
    v.Draw(243,"MW01_Crown_LOD2",1370,new int[]{3204},-1,-1,new int[]{});
    MossBodyMat0(v,243,0);
    v.Draw(244,"MW01_Shell_LOD0",8528,new int[]{21948},-1,-1,new int[]{});
    MossBodyMat4(v,244,0);
    v.Draw(245,"MW01_Shell_LOD1",3446,new int[]{6012},-1,-1,new int[]{});
    MossBodyMat1(v,245,0);
    v.Draw(246,"MW01_Shell_LOD2",1870,new int[]{3432},-1,-1,new int[]{});
    MossBodyMat0(v,246,0);
    v.Level(32,0,3,0.5f,7.00206661f,0.049728632f,0.466047525f,0.317710042f,new int[]{238,244,241});
    v.Level(32,1,3,0.25f,7.00206661f,0.049728632f,0.466047525f,0.317710042f,new int[]{239,245,242});
    v.Level(32,2,3,0f,7.00206661f,0.049728632f,0.466047525f,0.317710042f,new int[]{240,246,243});
   if(!seat){
    v.Node(30,"pv_turret_mbt",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(247,"Root",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(247,"pv_turret_cover",true,0f,-0.00499999523f,-0.0150000006f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(248,"Yaw",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(249,"Cover_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(250,"Bins_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(250,"Casting_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(250,"Foot_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(250,"Roof_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(250,"turret_mount_03",true,-0.00645900005f,1.03860593f,-1.33099997f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(250,"turret_simple_pitch_001",true,0f,0.422250032f,1.29100001f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(257,"sk_turret_simple_pitch",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(258,"Root",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(259,"Pitch",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(260,"turret_mount_01",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Draw(251,"Cover_LOD0",404,new int[]{1332},-1,-1,new int[]{});
    MossBodyMat3(v,251,0);
    v.Draw(252,"Bins_LOD0",2676,new int[]{7488},-1,-1,new int[]{});
    MossBodyMat3(v,252,0);
    v.Draw(253,"Casting_LOD0",2044,new int[]{7296},-1,-1,new int[]{});
    MossBodyMat3(v,253,0);
    v.Draw(254,"Foot_LOD0",136,new int[]{372},-1,-1,new int[]{});
    MossBodyMat3(v,254,0);
    v.Draw(255,"Roof_LOD0",2605,new int[]{6396},-1,-1,new int[]{});
    MossBodyMat3(v,255,0);
   }
   v.Seat(30,seat,0f,1.99000101f,0.119999997f);
   v.Wheels(3,"MOSS_Wheels02",new string[]{"MOSS05_Move","MOSS_Reverse","MOSS_Hold","MOSS_Forward"},new float[]{35.2333336f,1f,1f,1f});
   v.Finish(false);
  }
  static void MossShellMat0(View v,int i,int s){
   var m=v.Slot(i,s,"5908006772928639667","YD_AE4_ExistingArtMaterial_0");
   v.Map(m,"_BaseColorMap","Moss06_L0_BaseColor",2048,2048);
   v.Map(m,"_MaskMap","_jiangyu_neutral_mask",1,1);
   v.Map(m,"_NormalMap","Moss06_L0_Normal",2048,2048);
  }
  static void MossShell(View v){
    v.Node(-1,".",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"Bins_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"Casting_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"Foot_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"Roof_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Draw(1,"Bins_LOD0",2676,new int[]{7488},-1,-1,new int[]{});
    MossShellMat0(v,1,0);
    v.Draw(2,"Casting_LOD0",2268,new int[]{7632},-1,-1,new int[]{});
    MossShellMat0(v,2,0);
    v.Draw(3,"Foot_LOD0",136,new int[]{372},-1,-1,new int[]{});
    MossShellMat0(v,3,0);
    v.Draw(4,"Roof_LOD0",2605,new int[]{6396},-1,-1,new int[]{});
    MossShellMat0(v,4,0);
    v.Level(0,0,3,0.600000024f,3.41807795f,0f,1.13747025f,-0.229038775f,new int[]{1,2,3,4});
    v.Level(0,1,3,0.300000012f,3.41807795f,0f,1.13747025f,-0.229038775f,new int[]{1,2,3,4});
    v.Level(0,2,3,0f,3.41807795f,0f,1.13747025f,-0.229038775f,new int[]{1,2,3,4});
   v.Finish(true);
  }
  static void SandglassBodyMat0(View v,int i,int s){
   var m=v.Slot(i,s,"-1083431527607672346","SG04_Hub_moss_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Hub_moss_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat1(View v,int i,int s){
   var m=v.Slot(i,s,"-2751667715622093628","SG04_Ash_sage_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Ash_sage_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat2(View v,int i,int s){
   var m=v.Slot(i,s,"-3294508766445208877","SG04_Glazed_slate_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Glazed_slate_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat3(View v,int i,int s){
   var m=v.Slot(i,s,"-4083251109065930307","SG04_Deep_shale_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Deep_shale_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat4(View v,int i,int s){
   var m=v.Slot(i,s,"-4466206792414445859","SG04_Rear_lens_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Rear_lens_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Flat",512,512);
  }
  static void SandglassBodyMat5(View v,int i,int s){
   var m=v.Slot(i,s,"-4686520826074811223","SG04_Basalt_olive_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Basalt_olive_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat6(View v,int i,int s){
   var m=v.Slot(i,s,"-7346196261679464254","SG04_Track_oxide_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Track_oxide_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat7(View v,int i,int s){
   var m=v.Slot(i,s,"-7615719311069046394","SG04_Fired_ochre_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Fired_ochre_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat8(View v,int i,int s){
   var m=v.Slot(i,s,"-8884035788304049759","SG04_Vulcan_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Vulcan_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat9(View v,int i,int s){
   var m=v.Slot(i,s,"1341938564472762040","SG05_Ash");
   v.Map(m,"_BaseColorMap","SG05_Ash",768,768);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat10(View v,int i,int s){
   var m=v.Slot(i,s,"1530597463572322361","SG04_Amber_lens_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Amber_lens_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Flat",512,512);
  }
  static void SandglassBodyMat11(View v,int i,int s){
   var m=v.Slot(i,s,"1854864741848372381","SG04_Burnished_edges_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Burnished_edges_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat12(View v,int i,int s){
   var m=v.Slot(i,s,"5224626373461245538","SG04_Pale_lens_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Pale_lens_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Flat",512,512);
  }
  static void SandglassBodyMat13(View v,int i,int s){
   var m=v.Slot(i,s,"6409610594152269288","SG05_Charcoal");
   v.Map(m,"_BaseColorMap","SG05_Charcoal",768,768);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat14(View v,int i,int s){
   var m=v.Slot(i,s,"6661340042051192762","SG05_Cinder");
   v.Map(m,"_BaseColorMap","SG05_Cinder",768,768);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBodyMat15(View v,int i,int s){
   var m=v.Slot(i,s,"8483731090168008594","SG04_Black_seam_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Black_seam_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassBody(View v,bool seat){
    v.Node(-1,".",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"dust01",true,0f,0.419999987f,-3.03999996f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"exhaust01",true,0.889999986f,1.45000005f,-3.92000008f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"rotator",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(3,"Sandglass_WheelArtRig",true,0f,0f,0f,0f,-0.707106829f,0f,0.707106829f,1f,1f,1f);
    v.Node(3,"mesh",true,0f,0f,0f,0f,-0.707106829f,0f,0.707106829f,1f,1f,1f);
    v.Node(3,"mesh_destroyed",false,0f,0f,0f,0f,-0.707106829f,0f,0.707106829f,1f,1f,1f);
    v.Node(4,"ArtPad_L01",true,-3.49901152f,0.683069825f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L02",true,-3.57282948f,0.883989453f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L03",true,-3.52624559f,1.11058354f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L04",true,-3.38721895f,1.29552925f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L05",true,-3.1824069f,1.40329278f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L06",true,-2.9484489f,1.43245709f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L07",true,-2.71040034f,1.43347692f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L08",true,-2.47234774f,1.43444061f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L09",true,-2.23429537f,1.43540418f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L10",true,-1.99624276f,1.43636787f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L11",true,-1.75819075f,1.43733144f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L12",true,-1.52013803f,1.43829513f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L13",true,-1.28208566f,1.43925881f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L14",true,-1.04403305f,1.44022238f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L15",true,-0.805980742f,1.44118607f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L16",true,-0.567928553f,1.44214964f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L17",true,-0.329875857f,1.44311333f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L18",true,-0.0918232948f,1.4440769f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L19",true,0.146228969f,1.44504058f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L20",true,0.384281635f,1.44600415f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L21",true,0.622333944f,1.44696784f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L22",true,0.860386491f,1.44793153f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L23",true,1.09843874f,1.44889498f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L24",true,1.33649147f,1.44985878f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L25",true,1.57454371f,1.45082235f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L26",true,1.81259632f,1.45178592f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L27",true,2.05064845f,1.45274973f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L28",true,2.2887013f,1.45371318f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L29",true,2.52675343f,1.45467687f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L30",true,2.76480603f,1.45564055f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L31",true,3.00268531f,1.45387495f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L32",true,3.23324609f,1.41373038f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L33",true,3.42809772f,1.28954303f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L34",true,3.55110049f,1.09394085f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L35",true,3.5786128f,0.86450237f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L36",true,3.47986841f,0.677197158f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L37",true,3.27523017f,0.571976304f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L38",true,3.05513144f,0.481276244f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L39",true,2.83503294f,0.390576273f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L40",true,2.64688993f,0.258688509f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L41",true,2.47047734f,0.108417064f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L42",true,2.2471056f,0.0439060852f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L43",true,2.00967407f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L44",true,1.77161956f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L45",true,1.53356504f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L46",true,1.29551065f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L47",true,1.05745614f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L48",true,0.819401801f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L49",true,0.581347466f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L50",true,0.343293071f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L51",true,0.105238646f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L52",true,-0.132815868f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L53",true,-0.370870203f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L54",true,-0.608924568f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L55",true,-0.846979022f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L56",true,-1.08503342f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L57",true,-1.32308793f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L58",true,-1.56114233f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L59",true,-1.79919672f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L60",true,-2.03725123f,0.0365803726f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L61",true,-2.2741394f,0.0475279987f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L62",true,-2.49430847f,0.12123318f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L63",true,-2.6695919f,0.273374319f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L64",true,-2.86237335f,0.397180289f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L65",true,-3.08440089f,0.483050466f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_L66",true,-3.30642843f,0.568920612f,1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R01",true,-3.49901152f,0.683069825f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R02",true,-3.57282948f,0.883989453f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R03",true,-3.52624559f,1.11058354f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R04",true,-3.38721895f,1.29552925f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R05",true,-3.1824069f,1.40329278f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R06",true,-2.9484489f,1.43245709f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R07",true,-2.71040034f,1.43347692f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R08",true,-2.47234774f,1.43444061f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R09",true,-2.23429537f,1.43540418f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R10",true,-1.99624276f,1.43636787f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R11",true,-1.75819075f,1.43733144f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R12",true,-1.52013803f,1.43829513f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R13",true,-1.28208566f,1.43925881f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R14",true,-1.04403305f,1.44022238f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R15",true,-0.805980742f,1.44118607f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R16",true,-0.567928553f,1.44214964f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R17",true,-0.329875857f,1.44311333f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R18",true,-0.0918232948f,1.4440769f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R19",true,0.146228969f,1.44504058f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R20",true,0.384281635f,1.44600415f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R21",true,0.622333944f,1.44696784f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R22",true,0.860386491f,1.44793153f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R23",true,1.09843874f,1.44889498f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R24",true,1.33649147f,1.44985878f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R25",true,1.57454371f,1.45082235f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R26",true,1.81259632f,1.45178592f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R27",true,2.05064845f,1.45274973f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R28",true,2.2887013f,1.45371318f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R29",true,2.52675343f,1.45467687f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R30",true,2.76480603f,1.45564055f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R31",true,3.00268531f,1.45387495f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R32",true,3.23324609f,1.41373038f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R33",true,3.42809772f,1.28954303f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R34",true,3.55110049f,1.09394085f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R35",true,3.5786128f,0.86450237f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R36",true,3.47986841f,0.677197158f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R37",true,3.27523017f,0.571976304f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R38",true,3.05513144f,0.481276244f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R39",true,2.83503294f,0.390576273f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R40",true,2.64688993f,0.258688509f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R41",true,2.47047734f,0.108417064f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R42",true,2.2471056f,0.0439060852f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R43",true,2.00967407f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R44",true,1.77161956f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R45",true,1.53356504f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R46",true,1.29551065f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R47",true,1.05745614f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R48",true,0.819401801f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R49",true,0.581347466f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R50",true,0.343293071f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R51",true,0.105238646f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R52",true,-0.132815868f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R53",true,-0.370870203f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R54",true,-0.608924568f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R55",true,-0.846979022f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R56",true,-1.08503342f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R57",true,-1.32308793f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R58",true,-1.56114233f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R59",true,-1.79919672f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R60",true,-2.03725123f,0.0365803726f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R61",true,-2.2741394f,0.0475279987f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R62",true,-2.49430847f,0.12123318f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R63",true,-2.6695919f,0.273374319f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R64",true,-2.86237335f,0.397180289f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R65",true,-3.08440089f,0.483050466f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtPad_R66",true,-3.30642843f,0.568920612f,-1.55603552f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_L1",true,3.05445719f,0.918166101f,1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_L2",true,2.17652941f,0.642899156f,1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_L3",true,1.0882647f,0.642899156f,1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_L4",true,0f,0.642899156f,1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_L5",true,-1.0882647f,0.642899156f,1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_L6",true,-2.17652941f,0.642899156f,1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_L7",true,-3.04531193f,0.8934744f,1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_R1",true,3.05445719f,0.918166101f,-1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_R2",true,2.17652941f,0.642899156f,-1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_R3",true,1.0882647f,0.642899156f,-1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_R4",true,0f,0.642899156f,-1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_R5",true,-1.0882647f,0.642899156f,-1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_R6",true,-2.17652941f,0.642899156f,-1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(4,"ArtWheel_R7",true,-3.04531193f,0.8934744f,-1.60496163f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(5,"Normal_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(5,"Normal_LOD1",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(5,"Normal_LOD2",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(5,"Normal_LOD3",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(5,"chassis_mount_01",true,-0.373613179f,2.03020811f,0f,0f,0.707106829f,0f,0.707106829f,1f,1f,1f);
    v.Node(5,"damage",true,-2.43122053f,2.15012002f,-0.284398556f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(6,"Wreck_LOD0",true,0f,0f,0f,0f,0.707106829f,0f,0.707106829f,1f,1f,1f);
    v.Node(6,"Wreck_LOD1",true,0f,0f,0f,0f,0.707106829f,0f,0.707106829f,1f,1f,1f);
    v.Node(6,"Wreck_LOD2",true,0f,0f,0f,0f,0.707106829f,0f,0.707106829f,1f,1f,1f);
    v.Node(6,"Wreck_LOD3",true,0f,0f,0f,0f,0.707106829f,0f,0.707106829f,1f,1f,1f);
    v.Node(6,"damage",true,-2.32997108f,2.61080766f,-0.165900707f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(153,"G04_Links_L0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(153,"G04_Rollers_L0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(153,"G04_Shell_L0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(154,"G04_Links_L1",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(154,"G04_Rollers_L1",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(154,"G04_Shell_L1",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(155,"G04_Links_L2",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(155,"G04_Rollers_L2",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(155,"G04_Shell_L2",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(156,"G04_Rollers_L3",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(156,"G04_Shell_L3",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(159,"Wreck_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(160,"Wreck_LOD1",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(161,"Wreck_LOD2",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(162,"Wreck_LOD3",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Draw(164,"G04_Links_L0",50688,new int[]{74448},0,4,new int[]{7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,128,129,130,131,132,133,134,135,136,137,138});
    SandglassBodyMat6(v,164,0);
    v.Draw(165,"G04_Rollers_L0",113425,new int[]{64344,23016,9240,116520,87696},0,4,new int[]{139,140,141,142,143,144,145,146,147,148,149,150,151,152});
    SandglassBodyMat11(v,165,0);
    SandglassBodyMat3(v,165,1);
    SandglassBodyMat7(v,165,2);
    SandglassBodyMat0(v,165,3);
    SandglassBodyMat8(v,165,4);
    v.Draw(166,"G04_Shell_L0",149057,new int[]{2640,1140,20604,29676,62436,94920,3300,1320,1320,10404},-1,-1,new int[]{});
    SandglassBodyMat10(v,166,0);
    SandglassBodyMat1(v,166,1);
    SandglassBodyMat5(v,166,2);
    SandglassBodyMat15(v,166,3);
    SandglassBodyMat11(v,166,4);
    SandglassBodyMat3(v,166,5);
    SandglassBodyMat2(v,166,6);
    SandglassBodyMat12(v,166,7);
    SandglassBodyMat4(v,166,8);
    SandglassBodyMat8(v,166,9);
    v.Draw(167,"G04_Links_L1",12672,new int[]{17424},0,4,new int[]{7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,128,129,130,131,132,133,134,135,136,137,138});
    SandglassBodyMat6(v,167,0);
    v.Draw(168,"G04_Rollers_L1",61146,new int[]{26712,9912,3864,60072,42000},0,4,new int[]{139,140,141,142,143,144,145,146,147,148,149,150,151,152});
    SandglassBodyMat11(v,168,0);
    SandglassBodyMat3(v,168,1);
    SandglassBodyMat7(v,168,2);
    SandglassBodyMat0(v,168,3);
    SandglassBodyMat8(v,168,4);
    v.Draw(169,"G04_Shell_L1",54050,new int[]{1104,276,6216,12588,12216,38184,1380,552,552,3444},-1,-1,new int[]{});
    SandglassBodyMat10(v,169,0);
    SandglassBodyMat1(v,169,1);
    SandglassBodyMat5(v,169,2);
    SandglassBodyMat15(v,169,3);
    SandglassBodyMat11(v,169,4);
    SandglassBodyMat3(v,169,5);
    SandglassBodyMat2(v,169,6);
    SandglassBodyMat12(v,169,7);
    SandglassBodyMat4(v,169,8);
    SandglassBodyMat8(v,169,9);
    v.Draw(170,"G04_Links_L2",3168,new int[]{4752},0,4,new int[]{7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,128,129,130,131,132,133,134,135,136,137,138});
    SandglassBodyMat6(v,170,0);
    v.Draw(171,"G04_Rollers_L2",7328,new int[]{15960,7896},0,4,new int[]{139,140,141,142,143,144,145,146,147,148,149,150,151,152});
    SandglassBodyMat0(v,171,0);
    SandglassBodyMat8(v,171,1);
    v.Draw(172,"G04_Shell_L2",6600,new int[]{84,1596,4524,924,2376,540},-1,-1,new int[]{});
    SandglassBodyMat1(v,172,0);
    SandglassBodyMat5(v,172,1);
    SandglassBodyMat15(v,172,2);
    SandglassBodyMat11(v,172,3);
    SandglassBodyMat3(v,172,4);
    SandglassBodyMat8(v,172,5);
    v.Draw(173,"G04_Rollers_L3",3978,new int[]{7896,3864},0,4,new int[]{139,140,141,142,143,144,145,146,147,148,149,150,151,152});
    SandglassBodyMat0(v,173,0);
    SandglassBodyMat8(v,173,1);
    v.Draw(174,"G04_Shell_L3",2899,new int[]{84,1092,1920,924,372},-1,-1,new int[]{});
    SandglassBodyMat1(v,174,0);
    SandglassBodyMat5(v,174,1);
    SandglassBodyMat15(v,174,2);
    SandglassBodyMat3(v,174,3);
    SandglassBodyMat8(v,174,4);
    v.Draw(175,"Wreck_LOD0",153502,new int[]{24207,234345,231732},-1,-1,new int[]{});
    SandglassBodyMat9(v,175,0);
    SandglassBodyMat14(v,175,1);
    SandglassBodyMat13(v,175,2);
    v.Draw(176,"Wreck_LOD1",99933,new int[]{8607,105399,92214},-1,-1,new int[]{});
    SandglassBodyMat9(v,176,0);
    SandglassBodyMat14(v,176,1);
    SandglassBodyMat13(v,176,2);
    v.Draw(177,"Wreck_LOD2",18557,new int[]{3459,12690,21261},-1,-1,new int[]{});
    SandglassBodyMat9(v,177,0);
    SandglassBodyMat14(v,177,1);
    SandglassBodyMat13(v,177,2);
    v.Draw(178,"Wreck_LOD3",7592,new int[]{2847,4830,9015},-1,-1,new int[]{});
    SandglassBodyMat9(v,178,0);
    SandglassBodyMat14(v,178,1);
    SandglassBodyMat13(v,178,2);
    v.Level(3,0,4,0.449999988f,9.20000362f,0f,1.10513783f,0f,new int[]{166,165,164,175});
    v.Level(3,1,4,0.180000007f,9.20000362f,0f,1.10513783f,0f,new int[]{169,168,167,176});
    v.Level(3,2,4,0.075000003f,9.20000362f,0f,1.10513783f,0f,new int[]{172,171,170,177});
    v.Level(3,3,4,0f,9.20000362f,0f,1.10513783f,0f,new int[]{174,173,178});
   if(!seat){
    v.Node(157,"pv_turret_mbt",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(179,"EmptyShell_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(179,"EmptyShell_LOD1",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(179,"EmptyShell_LOD2",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(179,"EmptyShell_LOD3",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(179,"Root",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(184,"Yaw",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(185,"turret_mount_03",true,-0.00645900005f,1.03860605f,-1.33099997f,0f,0f,0f,1f,1f,1f,1f);
    v.Draw(180,"SG12_EmptyShell_LOD0",50899,new int[]{4704,10206,8400,27540,20382,2640,4050},-1,-1,new int[]{});
    SandglassBodyMat1(v,180,0);
    SandglassBodyMat5(v,180,1);
    SandglassBodyMat15(v,180,2);
    SandglassBodyMat11(v,180,3);
    SandglassBodyMat3(v,180,4);
    SandglassBodyMat7(v,180,5);
    SandglassBodyMat8(v,180,6);
    v.Draw(181,"SG12_EmptyShell_LOD1",17768,new int[]{1536,2988,3672,5532,8262,1104,2034},-1,-1,new int[]{});
    SandglassBodyMat1(v,181,0);
    SandglassBodyMat5(v,181,1);
    SandglassBodyMat15(v,181,2);
    SandglassBodyMat11(v,181,3);
    SandglassBodyMat3(v,181,4);
    SandglassBodyMat7(v,181,5);
    SandglassBodyMat8(v,181,6);
    v.Draw(182,"SG12_EmptyShell_LOD2",3163,new int[]{372,756,1248,528,834,978},-1,-1,new int[]{});
    SandglassBodyMat1(v,182,0);
    SandglassBodyMat5(v,182,1);
    SandglassBodyMat15(v,182,2);
    SandglassBodyMat11(v,182,3);
    SandglassBodyMat3(v,182,4);
    SandglassBodyMat8(v,182,5);
    v.Draw(183,"SG12_EmptyShell_LOD3",1414,new int[]{372,504,144,246,822},-1,-1,new int[]{});
    SandglassBodyMat1(v,183,0);
    SandglassBodyMat5(v,183,1);
    SandglassBodyMat11(v,183,2);
    SandglassBodyMat3(v,183,3);
    SandglassBodyMat8(v,183,4);
    v.Level(179,0,4,0.449999988f,4.25747728f,0f,0.689261556f,0.214250565f,new int[]{180});
    v.Level(179,1,4,0.180000007f,4.25747728f,0f,0.689261556f,0.214250565f,new int[]{181});
    v.Level(179,2,4,0.075000003f,4.25747728f,0f,0.689261556f,0.214250565f,new int[]{182});
    v.Level(179,3,4,0f,4.25747728f,0f,0.689261556f,0.214250565f,new int[]{183});
   }
   v.Seat(157,seat,5.01982395e-08f,2.03020811f,-0.373613229f);
   v.Wheels(3,"SG07_Sandglass",new string[]{"SG07_WheelLoop","SG07_Reverse","SG07_Hold","SG07_Forward"},new float[]{6.5999999f,1f,1f,1f});
   v.Finish(false);
  }
  static void SandglassShellMat0(View v,int i,int s){
   var m=v.Slot(i,s,"-2751667715622093628","SG04_Ash_sage_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Ash_sage_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassShellMat1(View v,int i,int s){
   var m=v.Slot(i,s,"-4083251109065930307","SG04_Deep_shale_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Deep_shale_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassShellMat2(View v,int i,int s){
   var m=v.Slot(i,s,"-4686520826074811223","SG04_Basalt_olive_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Basalt_olive_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassShellMat3(View v,int i,int s){
   var m=v.Slot(i,s,"-7615719311069046394","SG04_Fired_ochre_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Fired_ochre_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassShellMat4(View v,int i,int s){
   var m=v.Slot(i,s,"-8884035788304049759","SG04_Vulcan_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Vulcan_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassShellMat5(View v,int i,int s){
   var m=v.Slot(i,s,"1854864741848372381","SG04_Burnished_edges_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Burnished_edges_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassShellMat6(View v,int i,int s){
   var m=v.Slot(i,s,"8483731090168008594","SG04_Black_seam_BaseColor");
   v.Map(m,"_BaseColorMap","SG04_Black_seam_BaseColor",512,512);
   v.Map(m,"_MaskMap","SG04_NeutralMask",1,1);
   v.Map(m,"_NormalMap","SG04_Normal",512,512);
  }
  static void SandglassShell(View v){
    v.Node(-1,".",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"Shell_LOD0",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"Shell_LOD1",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"Shell_LOD2",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Node(0,"Shell_LOD3",true,0f,0f,0f,0f,0f,0f,1f,1f,1f,1f);
    v.Draw(1,"SG09_Shell_LOD0",49843,new int[]{4596,10206,7920,27252,20136,2640,3624},-1,-1,new int[]{});
    SandglassShellMat0(v,1,0);
    SandglassShellMat2(v,1,1);
    SandglassShellMat6(v,1,2);
    SandglassShellMat5(v,1,3);
    SandglassShellMat1(v,1,4);
    SandglassShellMat3(v,1,5);
    SandglassShellMat4(v,1,6);
    v.Draw(2,"SG09_Shell_LOD1",16930,new int[]{1428,2988,3312,5292,8064,1104,1704},-1,-1,new int[]{});
    SandglassShellMat0(v,2,0);
    SandglassShellMat2(v,2,1);
    SandglassShellMat6(v,2,2);
    SandglassShellMat5(v,2,3);
    SandglassShellMat1(v,2,4);
    SandglassShellMat3(v,2,5);
    SandglassShellMat4(v,2,6);
    v.Draw(3,"SG09_Shell_LOD2",2547,new int[]{276,756,1008,336,684,744},-1,-1,new int[]{});
    SandglassShellMat0(v,3,0);
    SandglassShellMat2(v,3,1);
    SandglassShellMat6(v,3,2);
    SandglassShellMat5(v,3,3);
    SandglassShellMat1(v,3,4);
    SandglassShellMat4(v,3,5);
    v.Draw(4,"SG09_Shell_LOD3",1014,new int[]{276,504,0,144,564},-1,-1,new int[]{});
    SandglassShellMat0(v,4,0);
    SandglassShellMat2(v,4,1);
    SandglassShellMat5(v,4,2);
    SandglassShellMat1(v,4,3);
    SandglassShellMat4(v,4,4);
    v.Level(0,0,4,0.449999988f,4.15369606f,0f,0.689261556f,0.16236186f,new int[]{1});
    v.Level(0,1,4,0.180000007f,4.15369606f,0f,0.689261556f,0.16236186f,new int[]{2});
    v.Level(0,2,4,0.075000003f,4.15369606f,0f,0.689261556f,0.16236186f,new int[]{3});
    v.Level(0,3,4,0f,4.15369606f,0f,0.689261556f,0.16236186f,new int[]{4});
   v.Finish(true);
  }
 }
}
