// Offline research. Only operate on caller-owned unpublished copies. No lifecycle hook.
using System;
using System.Collections.Generic;
using UnityEngine;
using Paint=YD.Art.VL01.ModelSet;
#if UNITY_EDITOR
using BodyMap=PCM.Fixture.BodyMap;
using AttachmentMap=PCM.Fixture.AttachmentMap;
using Row=PCM.Fixture.Triplet;
using Rows=System.Collections.Generic.List<PCM.Fixture.Triplet>;
#else
using Il2CppInterop.Runtime;
using BodyMap=Il2CppMenace.Tactical.MaterialReplacements;
using AttachmentMap=Il2CppMenace.Tactical.AttachmentMaterialReplacement;
using Row=Il2CppMenace.Tactical.MaterialReplacement;
using Rows=Il2CppSystem.Collections.Generic.List<Il2CppMenace.Tactical.MaterialReplacement>;
#endif
namespace PCM {
 internal static class RootPlan {
  internal static void Must(bool ok,string check){ if(!ok)throw new InvalidOperationException("PCM "+check); }
  static BodyMap AddBody(GameObject go){
#if UNITY_EDITOR
   return go.AddComponent<BodyMap>();
#else
   return go.AddComponent(Il2CppType.Of<BodyMap>()).TryCast<BodyMap>();
#endif
  }
  internal static void Confirm(Row got,Material field,Material ra){
   Must(got!=null && field && ra && field!=ra && got.Original==field &&
    got.OnRogueArmySpawnReplacement==ra && got.OnDeathReplacement==field,"triplet");
   Must(field.shader==ra.shader && !field.name.Contains("Instance)") && !ra.name.Contains("Instance)") &&
    field.GetFloat("_TeamRA")==0 && ra.GetFloat("_TeamRA")==1,"identity");
  }
  // Caller authenticates the source files, invokes Receiver.Validate and creates the copies.
  // Anything failing this function invalidates the entire pending batch. Never retry in-place.
  internal static int Bind(GameObject root,GameObject witness,Transform parking,string asset,
    bool upper,string[] plan,Paint paint,List<Material> owned,int expectedRows,int expectedSlots,ShellSet shell,ShellSet[] details=null) {
   Must(root && witness && parking && !parking.gameObject.activeSelf && root!=witness &&
    root.scene.IsValid() && !root.activeInHierarchy && root.transform.parent==parking &&
    !witness.scene.IsValid() && !witness.transform.parent && root.name==witness.name,"owner");
   Must(root.GetComponentsInChildren<BodyMap>(true).Length==0 && root.GetComponentsInChildren<AttachmentMap>(true).Length==0,"duplicate");
   bool detail=asset=="v2/m75"||asset=="v2/at88";
   bool seat=asset=="v3w02/moss/seat"||asset=="v3w02/sg/seat";
   Must((details!=null)==seat && (upper||seat)==(shell!=null),"shell contract");
   if(upper)Must(shell.Rows.Count==0 && shell.Slots.Count==0 && witness==shell.Witness,"already prepared");
   if(seat)Must(shell.Key==(asset=="v3w02/moss/seat"?"v3/moss/shell":"v3/sg/shell") &&
       shell.Rows.Count==(asset=="v3w02/moss/seat"?3:7),"wrong shell family");
   var seen=new HashSet<string>();var byGroup=new Dictionary<string,Row>();
   var rows=new Rows();var made=new List<Row>();
   var owners=new Dictionary<string,Material>();int total=0,kept=0,all=0;
   foreach(var v in root.GetComponentsInChildren<Renderer>(true))all+=v.sharedMaterials.Length;
   foreach(string line in plan){
    var t=line.Split('\t'); if(t[0]!=asset)continue;
    Must(t.Length==8 && seen.Add(t[1]+"\t"+t[2]),"duplicate slot");
    var path=t[1];int slot=int.Parse(t[2]),source=int.Parse(t[3]);
    var r=Paint.Exact(root.transform,path).GetComponent<Renderer>();
    var wr=Paint.Exact(witness.transform,path).GetComponent<Renderer>();
    Must(r && wr && r!=wr && r.gameObject!=wr.gameObject,"private renderer");
    var arr=r.sharedMaterials;var was=wr.sharedMaterials;
    Must(arr.Length==was.Length && slot>=0 && slot<arr.Length && arr[slot] && arr[slot]==was[slot],"source");
    if(source<0){Must(t[7]=="wreck"||t[7]=="zero_indices","bad exclusion");kept++;continue;}
    Must(t[7]==(detail?"detail":upper?"shell":"hull")||(!upper&&t[7]=="empty"),"scope");
    Must(upper==(t[7]=="shell"||t[7]=="detail"),"ownership class");
    var src=arr[slot];var key=t[4];
    if(!byGroup.TryGetValue(key,out Row row)){
     var a=paint.FromVerifiedSource(src,source,0,t[5],slot);owned.Add(a);
     var b=paint.FromVerifiedSource(src,source,1,t[6],slot);owned.Add(b);
     a.name="PCM_Field_"+key;b.name="PCM_RA_"+key;
     // Explicit compatibility target for this test only. No damaged texture claimed.
     row=new Row{Original=a,OnRogueArmySpawnReplacement=b,OnDeathReplacement=a};
     Confirm(row,a,b);made.Add(row);owners.Add(key,src);byGroup.Add(key,row);
     if(upper)shell.Rows.Add(row);else rows.Add(row);
    }
    if(upper)shell.Slots.Add((path,slot,src,row.Original));
    Must(owners[key]==src,"row bound to different source");
    arr[slot]=row.Original;r.sharedMaterials=arr;
    Must(r.sharedMaterials[slot]==row.Original && wr.sharedMaterials[slot]==src,"slot receipt");total++;
   }
   Must(made.Count==expectedRows && total==expectedSlots && total+kept==all && all==seen.Count,"coverage");
   if(!upper){
    if(seat){
     Must(details.Length==2 && details[0].Key=="v2/m75" && details[1].Key=="v2/at88" &&
       details[0].Rows.Count==3 && details[1].Rows.Count==2,"missing details");
     foreach(var part in new[]{shell,details[0],details[1]})foreach(var extra in part.Rows){
     Confirm(extra,extra.Original,extra.OnRogueArmySpawnReplacement);
     foreach(var own in made)Must(own.Original!=extra.Original && own.OnRogueArmySpawnReplacement!=extra.OnRogueArmySpawnReplacement,"overlap");
     var entry=new Row{Original=extra.Original,OnRogueArmySpawnReplacement=extra.OnRogueArmySpawnReplacement,OnDeathReplacement=extra.OnDeathReplacement};
     made.Add(entry);rows.Add(entry);
     }
    }
    var body=AddBody(root);Must(body && body.gameObject==root,"root component");
    body.m_Replacements=rows;
    Must(body.m_Replacements.Count==made.Count,"row count");
    for(int i=0;i<made.Count;i++)Confirm(body.m_Replacements[i],made[i].Original,made[i].OnRogueArmySpawnReplacement);
   }else{
    Must(shell.Rows.Count==expectedRows && shell.Slots.Count==expectedSlots && asset==shell.Key,"shell rows");
   }
   return kept;
  }
  internal sealed class ShellSet{
   internal readonly string Key;
   internal readonly GameObject Witness;
   internal readonly List<Row> Rows=new();
   internal readonly List<(string path,int index,Material src,Material dst)> Slots=new();
   internal ShellSet(string k,GameObject w){Key=k;Witness=w;}
   // Caller must also prove the identities of the returned private host and its owned child.
   internal void Apply(GameObject host,Transform parking,GameObject local){
    bool m=Key=="v3/moss/shell";
    bool a=Key=="v2/m75",b=Key=="v2/at88";
    Must((m||Key=="v3/sg/shell"||a||b) && Slots.Count==(a?6:b?8:m?4:24) &&
      Rows.Count==(a?3:b?2:m?3:7),"missing rows");
    Must(parking && !parking.gameObject.activeSelf && host && host.transform.parent==parking &&
     !host.activeInHierarchy && local && local!=host && local!=Witness && local.scene.IsValid() &&
     local.transform.IsChildOf(host.transform) && !local.activeInHierarchy && local.activeSelf &&
     local.GetComponentsInChildren<Renderer>(true).Length==(a?6:4),"foreign object");
    foreach(var t in Slots){
     var r=Paint.Exact(local.transform,t.path).GetComponent<Renderer>();
     var v=Paint.Exact(Witness.transform,t.path).GetComponent<Renderer>();
     Must(r && v && r!=v && r.sharedMaterials.Length==v.sharedMaterials.Length && r.sharedMaterials[t.index]==t.src &&
           v.sharedMaterials[t.index]==t.src && t.dst && t.src!=t.dst,"slot drift");
    }
    foreach(var t in Slots){
     var r=Paint.Exact(local.transform,t.path).GetComponent<Renderer>();
     var slots=r.sharedMaterials;slots[t.index]=t.dst;r.sharedMaterials=slots;
     Must(r.sharedMaterials[t.index]==t.dst,"slot readback");
    }
   }
  }
 }
}
