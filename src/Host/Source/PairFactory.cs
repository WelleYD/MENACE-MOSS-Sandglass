#nullable disable
using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using U=UnityEngine.Object;
namespace YD.Art.VL01 {
 // Caller owns identification, side, and lifecycle. This code never searches scenes.
 public sealed partial class ModelSet {
    static void Must(bool ok,string note){if(!ok)throw new InvalidOperationException("VL01 "+note);}
    static readonly string[] Borrow={"_BaseColorMap","_NormalMap","_MaskMap"};
    static readonly string[] Levels={"_Metallic","_Smoothness","_NormalScale","_MetallicRemapMin","_MetallicRemapMax","_SmoothnessRemapMin","_SmoothnessRemapMax","_AORemapMin","_AORemapMax"};
    static readonly string[] Layers={"_CoatTex","_SoilTex","_ReliefTex","_Insignia"};
    static readonly string[] Vectors={"_Role","_Finish","_Align","_BindX","_BindY","_BindZ","_NormX","_NormY","_NormZ"};
    static readonly string[] Identities={"player_vehicle.ydmoss_mbt","player_vehicle.ydsandglassg07_mbt"};
    static readonly string[] Seat={"rotator/mesh/pv_mbt_chassis/Root/Chassis/chassis_mount_01","rotator/mesh/chassis_mount_01"};
    static string[][] Rows(string data,int count,int columns){
       var items=data.Replace("\r","").Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries);var rows=new string[items.Length][];for(int i=0;i<items.Length;i++)rows[i]=items[i].Split('\t');
       Must(rows.Length==count,"table");foreach(var row in rows)Must(row.Length==columns,"columns");return rows;
    }
    static float F(string s){return float.Parse(s,CultureInfo.InvariantCulture);}
    static Vector4 Vec(string s){
       var v=s.Split(' ');Must(v.Length==4,"vector");return new Vector4(F(v[0]),F(v[1]),F(v[2]),F(v[3]));
    }
    readonly Material template;
    internal Texture Wear=>template.GetTexture("_DamageMap");
    static readonly string[] WearChannels={"North","East","South","West","Top","Global"};
    static void FreshWear(Material m,Texture map){
       Must(m&&map&&m.HasProperty("_DamageMap")&&m.GetTexture("_DamageMap")==map,"wear mask");
       Must(!m.IsKeywordEnabled("_DISABLE_DIRECTIONAL_DMG"),"unexpected global-only keyword");
       foreach(var side in WearChannels){
          string h="_Health"+side,b="_Burn"+side;
          Must(m.HasFloat(h)&&m.HasFloat(b)&&m.GetFloat(h)==1f&&m.GetFloat(b)==0f,"wear defaults "+side);
       }
    }
    readonly string[][] rows;
    readonly Dictionary<string,string[]> configs;
    readonly Dictionary<string,Texture2D> textures;
    internal bool AssetsAlive{
      get{
        try{
          if(!template||!template.shader||!template.shader.isSupported)return false;
          foreach(var t in textures.Values)if(!t)return false;
          return true;
        }catch(Exception){return false;}
      }
    }
    public ModelSet(Material prototype,string slots,string recipes,Dictionary<string,Texture2D> images){
      Must(prototype&&prototype.shader&&prototype.shader.name=="YD/VL01/VehicleLitSubmit01"&&prototype.shader.isSupported,"shader");
      Must(images.Count==6,"map count");foreach(var t in images.Values)Must(t,"missing layer");
      Must(prototype.HasProperty("_VL03Lip")&&prototype.GetFloat("_VL03Lip")==0,"Submit01 material");
      template=prototype;FreshWear(template,Wear);rows=Rows(slots,128,11);
      configs=new Dictionary<string,string[]>();foreach(var c in Rows(recipes,60,16))configs.Add(c[0],c);
      textures=new Dictionary<string,Texture2D>(images);
      var ids=new HashSet<string>();int overrides=0;
      foreach(var row in rows){
        Must(ids.Add(row[0]),"duplicate row");
        int f=SubmitRules.Lip(row,0),ra=SubmitRules.Lip(row,1);
        bool declared=row[9]=="Sandglass_Field_16"||row[10]=="Sandglass_RA_16";
        Must(declared?(f==1&&ra==2):(f==0&&ra==0),"surface crosscheck "+row[0]);
        if(declared)overrides++;
        Must(configs[row[9]][1]=="0"&&configs[row[10]][1]=="1","teams");
        Must(row[2]=="hull"||row[2]=="empty"||row[2]=="fitted","state");
      }
      Must(overrides==4,"four paired LODs");
      foreach(var c in configs.Values)for(int i=3;i<=6;i++)Must(c[i]=="-"||textures.ContainsKey(c[i]),"art key");
    }
    public static Transform Exact(Transform tree,string path){
       foreach(string segment in path.Split('/')){
          Transform hit=null;
          Must(tree&&segment.Length>0,"missing parent");
          for(int i=0;i<tree.childCount;i++){
             var candidate=tree.GetChild(i);
             if(candidate.name!=segment)continue;
             Must(!hit,"duplicate child "+segment);hit=candidate;
          }
          Must(hit,"missing "+segment);tree=hit;
       }
       return tree;
    }
    static void Release(Material m){
       if(!m)return;
#if UNITY_EDITOR
       if(!Application.isPlaying){U.DestroyImmediate(m);return;}
#endif
       U.Destroy(m);
    }
    // Unity may clone a renderer material. Never decide from the suffix alone.
    static bool InstanceOf(Material copy,Material witness){
       if(!copy||!witness||copy==witness||!witness.shader||copy.shader!=witness.shader||
          copy.name!=witness.name+" (Instance)")return false;
       foreach(var p in Borrow)if(!witness.HasProperty(p)||!copy.HasProperty(p)||!witness.GetTexture(p)||
          copy.GetTexture(p)!=witness.GetTexture(p)||copy.GetTextureScale(p)!=witness.GetTextureScale(p)||
          copy.GetTextureOffset(p)!=witness.GetTextureOffset(p))return false;
       foreach(var p in Levels)if(witness.HasProperty(p)&&copy.GetFloat(p)!=witness.GetFloat(p))return false;
       if(witness.HasProperty("_BaseColor")&&copy.GetColor("_BaseColor")!=witness.GetColor("_BaseColor"))return false;
       var a=copy.shaderKeywords;var b=witness.shaderKeywords;if(a.Length!=b.Length)return false;
       foreach(var k in b)if(!copy.IsKeywordEnabled(k))return false;
       return true;
    }
    static bool Approved(Material src,Material witness,string[] row,bool tactical){
       return src&&witness&&witness.name==row[5]&&witness.shader&&witness.shader.name=="Menace/building"&&
           (src==witness||(tactical&&InstanceOf(src,witness)));
    }
    Material Make(Material src,Material witness,string[] row,int team,bool tactical){
       Must(Approved(src,witness,row,tactical),"source "+row[0]);
       var c=configs[row[9+team]];
       Must(template&&template.shader,"expired template "+row[0]);
       var m=U.Instantiate<Material>(template);
       Must(m&&m!=template,"material clone "+row[0]);
       try{
         Must(m.shader&&m.shader==template.shader,"clone shader "+row[0]);
         m.hideFlags=HideFlags.DontSave;
         m.name="VL01_"+c[0]+"_"+row[0]+(tactical?"_live_"+m.GetInstanceID():"");
         foreach(var key in src.shaderKeywords)if(!String.IsNullOrEmpty(key))m.EnableKeyword(key);
         foreach(var key in Levels)if(src.HasProperty(key)&&m.HasProperty(key))m.SetFloat(key,src.GetFloat(key));
         if(src.HasProperty("_BaseColor")&&m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",src.GetColor("_BaseColor"));
         for(int j=0;j<3;j++){
           var prop=Borrow[j];
           Must(src.HasProperty(prop)&&m.HasProperty(prop),"texture property "+prop);
           var t=src.GetTexture(prop);
           Must(t&&t.name==row[6+j],"texture "+row[0]+" "+prop);
           m.SetTexture(prop,t);m.SetTextureScale(prop,src.GetTextureScale(prop));m.SetTextureOffset(prop,src.GetTextureOffset(prop));
         }
         for(int j=0;j<4;j++)if(c[j+3]!="-"){
           var layer=textures[c[j+3]];
           Must(layer,"expired layer "+row[0]);
           m.SetTexture(Layers[j],layer);
           Must(m.GetTexture(Layers[j])==layer,"layer "+row[0]+" "+Layers[j]);
         }
         for(int j=0;j<9;j++){Must(m.HasProperty(Vectors[j]),Vectors[j]);m.SetVector(Vectors[j],Vec(c[7+j]));}
         int choice=SubmitRules.Lip(row,team);
         m.SetFloat("_VL03Lip",choice);
         if(m.HasProperty("_ArtA")){
          Vector4 art;
          switch(int.Parse(row[0])){
case 0: art=new Vector4(0,0,0,0);break;
case 1: art=new Vector4(0,0,0,0);break;
case 2: art=new Vector4(0,0,0,0);break;
case 3: art=new Vector4(0,0,0,0);break;
case 4: art=new Vector4(0,0,0,0);break;
case 5: art=new Vector4(0,0,0,0);break;
case 6: art=new Vector4(0,0,0,0);break;
case 7: art=new Vector4(0,0,0,0);break;
case 8: art=new Vector4(0,0,0,0);break;
case 9: art=new Vector4(0,0,0,0);break;
case 10: art=new Vector4(0,0,0,0);break;
case 11: art=new Vector4(0,0,0,0);break;
case 12: art=new Vector4(0,0,0,0);break;
case 13: art=new Vector4(0,0,0,0);break;
case 14: art=new Vector4(0,0,0,0);break;
case 15: art=new Vector4(0,0,0,0);break;
case 16: art=new Vector4(0,0,0,0);break;
case 17: art=new Vector4(0,0,0,0);break;
case 18: art=new Vector4(0,0,0,0);break;
case 19: art=new Vector4(0,0,0,0);break;
case 20: art=new Vector4(0,0,0,0);break;
case 21: art=new Vector4(0,0,0,0);break;
case 22: art=new Vector4(0,0,0,0);break;
case 23: art=new Vector4(1,1,0,0);break;
case 24: art=new Vector4(1,1,0,0);break;
case 25: art=new Vector4(2,1,0,0);break;
case 26: art=new Vector4(3,1,0,0);break;
case 27: art=new Vector4(11,1,0,0);break;
case 28: art=new Vector4(0,1,0,0);break;
case 29: art=new Vector4(0,1,0,0);break;
case 30: art=new Vector4(1,1,0,0);break;
case 31: art=new Vector4(1,1,0,0);break;
case 32: art=new Vector4(2,1,0,0);break;
case 33: art=new Vector4(3,1,0,0);break;
case 34: art=new Vector4(11,1,0,0);break;
case 35: art=new Vector4(0,1,0,0);break;
case 36: art=new Vector4(0,1,0,0);break;
case 37: art=new Vector4(1,1,0,0);break;
case 38: art=new Vector4(1,1,0,0);break;
case 39: art=new Vector4(2,1,0,0);break;
case 40: art=new Vector4(3,1,0,0);break;
case 41: art=new Vector4(11,1,0,0);break;
case 42: art=new Vector4(0,1,0,0);break;
case 43: art=new Vector4(1,1,0,0);break;
case 44: art=new Vector4(1,1,0,0);break;
case 45: art=new Vector4(3,1,0,0);break;
case 46: art=new Vector4(11,1,0,0);break;
case 47: art=new Vector4(0,1,0,0);break;
case 48: art=new Vector4(0,1,0,0);break;
case 49: art=new Vector4(1,1,0,0);break;
case 50: art=new Vector4(1,1,0,0);break;
case 51: art=new Vector4(2,1,0,0);break;
case 52: art=new Vector4(3,1,0,0);break;
case 53: art=new Vector4(11,1,0,0);break;
case 54: art=new Vector4(0,1,0,0);break;
case 55: art=new Vector4(0,1,0,0);break;
case 56: art=new Vector4(0,1,0,0);break;
case 57: art=new Vector4(10,1,1,0);break;
case 58: art=new Vector4(5,1,0,0);break;
case 59: art=new Vector4(6,1,0,0);break;
case 60: art=new Vector4(7,1,0,0);break;
case 61: art=new Vector4(8,1,0,0);break;
case 62: art=new Vector4(9,1,0,0);break;
case 63: art=new Vector4(4,1,0,0);break;
case 64: art=new Vector4(0,1,0,0);break;
case 65: art=new Vector4(1,1,0,0);break;
case 66: art=new Vector4(1,1,0,0);break;
case 67: art=new Vector4(2,1,0,0);break;
case 68: art=new Vector4(3,1,0,0);break;
case 69: art=new Vector4(11,1,0,0);break;
case 70: art=new Vector4(0,1,0,0);break;
case 71: art=new Vector4(0,1,0,0);break;
case 72: art=new Vector4(0,1,0,0);break;
case 73: art=new Vector4(10,1,1,0);break;
case 74: art=new Vector4(5,1,0,0);break;
case 75: art=new Vector4(6,1,0,0);break;
case 76: art=new Vector4(7,1,0,0);break;
case 77: art=new Vector4(8,1,0,0);break;
case 78: art=new Vector4(9,1,0,0);break;
case 79: art=new Vector4(4,1,0,0);break;
case 80: art=new Vector4(1,1,0,0);break;
case 81: art=new Vector4(1,1,0,0);break;
case 82: art=new Vector4(2,1,0,0);break;
case 83: art=new Vector4(3,1,0,0);break;
case 84: art=new Vector4(11,1,0,0);break;
case 85: art=new Vector4(10,1,1,0);break;
case 86: art=new Vector4(8,1,0,0);break;
case 87: art=new Vector4(9,1,0,0);break;
case 88: art=new Vector4(4,1,0,0);break;
case 89: art=new Vector4(1,1,0,0);break;
case 90: art=new Vector4(1,1,0,0);break;
case 91: art=new Vector4(2,1,0,0);break;
case 92: art=new Vector4(11,1,0,0);break;
case 93: art=new Vector4(10,1,1,0);break;
case 94: art=new Vector4(8,1,0,0);break;
case 95: art=new Vector4(9,1,0,0);break;
case 96: art=new Vector4(0,1,0,0);break;
case 97: art=new Vector4(0,1,0,0);break;
case 98: art=new Vector4(0,1,0,0);break;
case 99: art=new Vector4(0,1,0,0);break;
case 100: art=new Vector4(0,1,0,0);break;
case 101: art=new Vector4(0,1,0,0);break;
case 102: art=new Vector4(0,1,0,0);break;
case 103: art=new Vector4(0,1,0,0);break;
case 104: art=new Vector4(1,1,0,0);break;
case 105: art=new Vector4(1,1,0,0);break;
case 106: art=new Vector4(2,1,0,0);break;
case 107: art=new Vector4(3,1,0,0);break;
case 108: art=new Vector4(11,1,0,0);break;
case 109: art=new Vector4(0,1,0,0);break;
case 110: art=new Vector4(0,1,0,0);break;
case 111: art=new Vector4(1,1,0,0);break;
case 112: art=new Vector4(1,1,0,0);break;
case 113: art=new Vector4(2,1,0,0);break;
case 114: art=new Vector4(3,1,0,0);break;
case 115: art=new Vector4(11,1,0,0);break;
case 116: art=new Vector4(0,1,0,0);break;
case 117: art=new Vector4(0,1,0,0);break;
case 118: art=new Vector4(1,1,0,0);break;
case 119: art=new Vector4(1,1,0,0);break;
case 120: art=new Vector4(2,1,0,0);break;
case 121: art=new Vector4(3,1,0,0);break;
case 122: art=new Vector4(11,1,0,0);break;
case 123: art=new Vector4(0,1,0,0);break;
case 124: art=new Vector4(1,1,0,0);break;
case 125: art=new Vector4(1,1,0,0);break;
case 126: art=new Vector4(11,1,0,0);break;
case 127: art=new Vector4(0,1,0,0);break;
           default:throw new InvalidOperationException("unmapped art row "+row[0]);
          }
          m.SetVector("_ArtA",art);
          var offset=Vec(c[9]);var brush=new Vector4(0,0,0,0);float local=0;
          if(team==0&&c[0].StartsWith("Sandglass_Field_",StringComparison.Ordinal)){
           int id=int.Parse(c[0].Substring(c[0].Length-2));
           if(id<=11&&id!=3&&id!=7)brush=new Vector4(.98f,.915f,1,id<=6?1:0);
           if(id<=6)offset=new Vector4(.55f,-.3f,1.06f,1.25f);
           else if(id<=11){offset=new Vector4(.62f,.21f,2.61f,1.08f);local=2;}
          }
          m.SetVector("_F02Coat",offset);m.SetFloat("_F02Local",local);m.SetVector("_F03Brush",brush);
          Must(m.GetTexture("_A03Pad")==template.GetTexture("_A03Pad")&&m.GetTexture("_A03Pad"),"A03 pad");
         }
         Must(m.GetFloat("_VL03Lip")==choice,"lip selection");
         m.SetFloat("_TeamRA",team);m.SetFloat("_SignSite",F(c[2]));
         if(m.HasProperty("_VLUseMask"))m.SetFloat("_VLUseMask",src.IsKeywordEnabled("_MASKMAP")?1f:0f);
         if(m.HasProperty("_SupportDecals"))m.SetFloat("_SupportDecals",0);
         if(m.HasProperty("_DisableDecals"))m.SetFloat("_DisableDecals",1);
         m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_NORMALMAP_TANGENT_SPACE");m.EnableKeyword("_MASKMAP");m.EnableKeyword("_DISABLE_DECALS");
         Must(m.IsKeywordEnabled("_DISABLE_DECALS")&&m.GetFloat("_TeamRA")==team,"flags");
         foreach(var key in Borrow)Must(m.GetTexture(key)==src.GetTexture(key)&&m.GetTextureScale(key)==src.GetTextureScale(key)&&m.GetTextureOffset(key)==src.GetTextureOffset(key),"texture binding");
         if(m.IsKeywordEnabled("_DISABLE_DIRECTIONAL_DMG"))m.DisableKeyword("_DISABLE_DIRECTIONAL_DMG");
         FreshWear(m,Wear);
         return m;
       }catch{Release(m);throw;}
    }

    internal Material FromVerifiedSource(Material src,int n,int side,string preset,int slot) {
        var row=rows[n];
        Must(row[0]==n.ToString() && row[9+side]==preset && int.Parse(row[4])==slot,"verified key");
        return Make(src,src,row,side,false);
    }
 }
}
