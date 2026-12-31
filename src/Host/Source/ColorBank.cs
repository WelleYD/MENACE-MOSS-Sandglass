// PCN06. Sole prepublication owner. Work on private inactive sources only.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using G=UnityEngine.GameObject;
using U=UnityEngine.Object;
using Paint=YD.Art.VL01.ModelSet;
#if UNITY_EDITOR
using BodyMap=PCM.Fixture.BodyMap;
using Bundle=UnityEngine.AssetBundle;
using Loader=UnityEngine.AssetBundle;
#else
using Il2CppInterop.Runtime;
using BodyMap=Il2CppMenace.Tactical.MaterialReplacements;
using Bundle=UnityEngine.Il2CppAssetBundle;
using Loader=UnityEngine.Il2CppAssetBundleManager;
#endif
namespace PCM {
 internal sealed partial class ColorBank {
  static void Q(bool test,string at){RootPlan.Must(test,"bank "+at);}
  static int Id(U o){Q(o,"lost object");return o.GetInstanceID();}
  readonly List<Material> made=new();
  readonly RootPlan.ShellSet[] sets=new RootPlan.ShellSet[2];
  readonly List<(int family,G host,G local)> links=new();
  readonly HashSet<int> hosts=new(),locals=new();
  readonly RootPlan.ShellSet[] extras=new RootPlan.ShellSet[2];
  readonly List<(int key,int item,G host,G local)> details=new();
  readonly int[] families=new int[2];
  readonly G[] bodies=new G[4];
  readonly List<(G obj,int id,int parent)> owned=new();
  readonly List<(Renderer r,int slot,Material want)> slots=new();
  readonly List<(BodyMap map,Material[] pairs)> tables=new();
  readonly List<(Material mat,int[] tex)> assets=new();
  readonly Dictionary<string,Texture2D> images=new();
  Bundle layers,lit;
  Transform upper;
  Paint paint;
  G depot;
  int scene,second;
  bool began,prepared,applied,closed;
  static G Clone(G src,Transform p){
   Q(src&&p&&src.activeSelf&&!p.gameObject.activeSelf,"clone input");
#if UNITY_EDITOR
   var o=U.Instantiate(src,p,false);
#else
   var o=U.Instantiate(src,p,false).TryCast<G>();
#endif
   Q(o&&o!=src&&o.transform.parent==p&&o.activeSelf&&!o.activeInHierarchy&&
     o.scene.handle==p.gameObject.scene.handle,"clone parent");
   o.name=src.name;return o;
  }
  void Load(string dir){
   Q(Path.IsPathFullyQualified(dir)&&Directory.Exists(dir),"directory");
   layers=Loader.LoadFromFile(Path.Combine(dir,"vl01_layers.art"));
   Q(layers!=null,"layers");
   lit=Loader.LoadFromFile(Path.Combine(dir,"yd_vl01_submit01_lit.art"),680341987u);
   Q(lit!=null,"lit");
   foreach(string key in layers.GetAllAssetNames()){
    var tex=layers.LoadAsset<Texture2D>(key);
    Q(tex,"layer "+key);images.Add(key,tex);
   }
   var proto=lit.LoadAsset<Material>("vl03/lit");
   var plan=lit.LoadAsset<TextAsset>("vl03/slots");
   var recipes=lit.LoadAsset<TextAsset>("vl03/recipes");
   Q(proto&&plan&&recipes&&images.Count==6,"resources");
   var pad=proto.GetTexture("_A03Pad");
   Q(pad&&pad.width==2048&&pad.height==512&&pad.wrapMode==TextureWrapMode.Clamp&&proto.HasProperty("_ArtA"),"ArtA pad");
   var wear=proto.GetTexture("_DamageMap");
   Q(wear&&wear.width==512&&wear.height==512&&wear.wrapMode==TextureWrapMode.Repeat,"MAT01 texture");
   paint=new Paint(proto,plan.text,recipes.text,images);
   Q(paint.AssetsAlive,"shader");
   proto.hideFlags|=HideFlags.DontUnloadUnusedAsset;
   foreach(var tex in images.Values)tex.hideFlags|=HideFlags.DontUnloadUnusedAsset;
  }
  static readonly string[] maps={"_CoatTex","_SoilTex","_ReliefTex","_Insignia","_MaskMap","_NormalMap","_BaseColorMap","_DamageMap","_A03Pad"};
  static int Texture(Material m,string prop){var t=m.GetTexture(prop);return t?Id(t):0;}
  static void Compare(G a,G b){
   var rr=a.GetComponentsInChildren<Renderer>(true);var rv=b.GetComponentsInChildren<Renderer>(true);
   Q(rr.Length>0&&rr.Length==rv.Length,"copy renderer count");
   for(int i=0;i<rr.Length;i++){
    var va=rr[i];var vb=rv[i];
    Q(va&&vb&&va!=vb&&va.name==vb.name&&va.enabled==vb.enabled,"copy renderer");
    if(va.GetComponent<ParticleSystemRenderer>()){Q(vb.GetComponent<ParticleSystemRenderer>(),"copy FX");continue;}
    var u=va.sharedMaterials;var v=vb.sharedMaterials;
    Q(u.Length==v.Length,"copy width");
    for(int j=0;j<u.Length;j++)Q(u[j]&&u[j]==v[j],"copy slots");
   }
  }
  static void Table(BodyMap b,Material[] expected){
   Q(b&&b.m_Replacements!=null&&b.m_Replacements.Count*2==expected.Length,"row count");
   for(int j=0;j<expected.Length;j+=2)RootPlan.Confirm(b.m_Replacements[j/2],expected[j],expected[j+1]);
  }
  void CaptureSlots(G obj){
   foreach(var r in obj.GetComponentsInChildren<Renderer>(true)){
    var v=r.sharedMaterials;
    for(int j=0;j<v.Length;j++){Q(v[j],"slot");slots.Add((r,j,v[j]));}
   }
  }
  G Body(G raw,int n,string key,int rows,int count,RootPlan.ShellSet set,Transform test,ref int kept,G donor){
   var obj=Clone(raw,depot.transform);bodies[n]=obj;
   BodyMap map;Material[] expect;
   try{
   kept+=RootPlan.Bind(obj,raw,depot.transform,key,false,Plan.Lines,paint,made,rows,count,set,set==null?null:extras);
   map=obj.GetComponent<BodyMap>();int size=rows+(set==null?0:set.Rows.Count+5);
   Q(map&&map.m_Replacements.Count==size,"body count "+key);
   expect=new Material[2*size];
   for(int j=0;j<size;j++){
    var r=map.m_Replacements[j];expect[j*2]=r.Original;expect[j*2+1]=r.OnRogueArmySpawnReplacement;
   }
   Table(map,expect);tables.Add((map,expect));CaptureSlots(obj);
   NativePort.Bind(donor,obj,n,depot.transform);
   }finally{foreach(var t in obj.GetComponentsInChildren<Transform>(true))owned.Add((t.gameObject,Id(t.gameObject),Id(t.parent)));}
   // Detect non-serialized fields or Unity versions which clone the list by reference.
   var copy=Clone(obj,test);var map2=copy.GetComponent<BodyMap>();
   Q(map2&&map2!=map&&map2.gameObject==copy,"second generation");
   Table(map2,expect);Compare(obj,copy);
   var liveIds=new List<int>();var testIds=new List<int>();
   NativePort.Verify(obj,n,liveIds);NativePort.Verify(copy,n,testIds);
   foreach(int id in liveIds)Q(!testIds.Contains(id),"shared FX");
#if UNITY_EDITOR
   Q(!ReferenceEquals(map.m_Replacements,map2.m_Replacements),"shared table");
#else
   Q(map.m_Replacements.Pointer!=map2.m_Replacements.Pointer,"shared table");
#endif
   second++;return obj;
  }
  internal void Prepare(string artDir,Transform parking,G[] empty,G[] seat,G[] shell,G[] art,G[] originals){
   Q(!began&&!closed&&parking&&!parking.gameObject.activeSelf&&!parking.parent&&
     empty.Length==2&&seat.Length==2&&shell.Length==2&&art.Length==2&&Plan.Lines.Length==244,"prepare");
   began=true;upper=parking;scene=upper.gameObject.scene.handle;
   Load(artDir);
   depot=new G("PCN06_Bodies");depot.SetActive(false);U.DontDestroyOnLoad(depot);
   Q(scene!=0&&depot.scene.handle==scene,"session");
   var scratch=new G("PCN06_DiscardBeforePublish");scratch.SetActive(false);
   int kept=0;
   try{
    for(int i=0;i<2;i++){
     bool first=i==0;string name=first?"v2/m75":"v2/at88";
     var part=extras[i]=new RootPlan.ShellSet(name,art[i]);
     var probe=Clone(art[i],scratch.transform);
     kept+=RootPlan.Bind(probe,art[i],scratch.transform,name,true,Plan.Lines,paint,made,first?3:2,first?6:8,part);
    }
    for(int i=0;i<2;i++){
     bool m=i==0;string id=m?"moss":"sg";string k="v3/"+id+"/shell";
     var s=sets[i]=new RootPlan.ShellSet(k,shell[i]);
     var donor=Clone(shell[i],scratch.transform);
     kept+=RootPlan.Bind(donor,shell[i],scratch.transform,k,true,Plan.Lines,paint,made,m?3:7,m?4:24,s);
     var path="v3w02/"+id+"/";
     Body(empty[i],i*2,path+"empty",m?9:23,m?13:73,null,scratch.transform,ref kept,originals[0]);
     Body(seat[i],i*2+1,path+"seat",m?5:16,m?8:48,s,scratch.transform,ref kept,originals[1]);
    }
   }finally{U.Destroy(scratch);}
   Q(kept==60&&made.Count==136&&second==4&&tables.Count==4&&slots.Count==184,"material inventory");
   var unique=new HashSet<int>();
   foreach(var m in made){
    Q(m.GetTexture("_DamageMap")==paint.Wear,"wear map");Q(unique.Add(Id(m)),"shared pair");var refs=new int[maps.Length];
    for(int i=0;i<refs.Length;i++)refs[i]=Texture(m,maps[i]);
    assets.Add((m,refs));
   }
   for(int i=0;i<2;i++){empty[i]=bodies[2*i];seat[i]=bodies[2*i+1];}
   prepared=true;
  }
  internal void Track(int i,G host,G local){
   Q(prepared&&!applied&&!closed&&(i==0||i==1)&&host&&local&&host!=local&&
    host.activeSelf&&host.transform.parent==upper&&local.transform.IsChildOf(host.transform)&&
    hosts.Add(Id(host))&&locals.Add(Id(local))&&families[i]<21,"shell owner");
   families[i]++;links.Add((i,host,local));
  }
  internal void Apply(){
   Q(prepared&&!applied&&!closed&&links.Count==42&&families[0]==21&&families[1]==21,"coverage");
   foreach(var link in links){
    sets[link.family].Apply(link.host,upper,link.local);
    CaptureSlots(link.local);
   }
   ApplyDetails();applied=true;
  }
  internal bool Matches(int i,G empty,G seat)=>applied&&!closed&&(i==0||i==1)&&empty&&seat&&empty==bodies[i*2]&&seat==bodies[i*2+1];
  internal G BodyAt(int n)=>bodies[n];
  void CheckOwned(){
   Q(depot&&!depot.activeSelf&&!depot.transform.parent&&depot.scene.handle==scene,"body owner");
   Q(depot.GetComponentsInChildren<Transform>(true).Length==owned.Count+1,"foreign child");
   foreach(var n in owned)Q(n.obj&&Id(n.obj)==n.id&&Id(n.obj.transform.parent)==n.parent,"body tree");
  }
  internal void Audit(List<int> ids){
   Q(applied&&!closed&&paint.AssetsAlive&&upper&&!upper.gameObject.activeSelf&&upper.gameObject.scene.handle==scene,"lifetime");
   CheckOwned();ids.Add(Id(depot));
   Q(depot.transform.childCount==4,"body sources");
   for(int i=0;i<4;i++){
    var g=bodies[i];var t=tables[i];NativePort.Verify(g,i,ids);
    Q(g&&g.activeSelf&&!g.activeInHierarchy&&g.transform.parent==depot.transform&&g.scene.handle==scene&&
      g.GetComponentsInChildren<BodyMap>(true).Length==1&&g.GetComponent<BodyMap>()==t.map,"body "+i);
    Table(t.map,t.pairs);ids.Add(Id(g));ids.Add(Id(t.map));
    foreach(var mat in t.pairs)ids.Add(Id(mat));
   }
   foreach(var a in assets){
    Q(a.mat&&a.mat.shader&&a.mat.shader.isSupported,"material");
    ids.Add(Id(a.mat.shader));
    for(int j=0;j<maps.Length;j++)Q(Texture(a.mat,maps[j])==a.tex[j],"texture "+maps[j]);
   }
   foreach(var t in links){
    Q(t.host&&t.host.transform.parent==upper&&t.local&&t.local.transform.IsChildOf(t.host.transform)&&
       t.local.activeSelf&&!t.local.activeInHierarchy,"local owner");
    ids.Add(Id(t.host));ids.Add(Id(t.local));
   }
   foreach(var d in details){
    Q(d.host&&d.host.transform.parent==upper&&d.local&&d.local.transform.IsChildOf(d.host.transform)&&
      d.local.activeSelf&&!d.local.activeInHierarchy,"detail lifetime");
    ids.Add(Id(d.host));ids.Add(Id(d.local));
   }
   AuditDetails(ids);
   Renderer current=null;
   Material[] block=null;
   foreach(var s in slots){
    if(!current||current!=s.r){
     Q(s.r,"lost slot owner");current=s.r;var a=current.sharedMaterials;
     block=new Material[a.Length];for(int j=0;j<a.Length;j++)block[j]=a[j];
    }
    Q(s.want&&s.slot<block.Length&&block[s.slot]==s.want,"slot drift");
    ids.Add(Id(s.want));
   }
  }
  // Only after the caller proves that no private source is published or held by another owner.
  internal void Close(){
   Q(!closed,"repeat cleanup");
   if(depot){CheckOwned();U.Destroy(depot);}
   foreach(var m in made)if(m)U.Destroy(m);
   if(lit!=null)lit.Unload(true);
   if(layers!=null)layers.Unload(true);
   closed=true;
  }
 }
}
