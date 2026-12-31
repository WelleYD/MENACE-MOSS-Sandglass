// Copyright (C) 2026 GaoHuan93. SPDX-License-Identifier: GPL-3.0-only
// Test-only stand-ins for the native object/API boundary. Never included in a game DLL.
using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppMenace.Strategy;
using GO=UnityEngine.GameObject;
using T=UnityEngine.Transform;
using Ent=Il2CppMenace.Tactical.EntityTemplate;
using Row=Il2CppMenace.Strategy.ModularVehicleWeaponSetup;
using Arr=Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppMenace.Strategy.ModularVehicleWeaponSetup>;
using Roots=Il2CppSystem.Collections.Generic.List<UnityEngine.GameObject>;

namespace Il2CppInterop.Runtime.InteropTypes {
 public class Il2CppObjectBase {
  static int next;
  public IntPtr Pointer=new IntPtr(++next);
  public X TryCast<X>() where X:Il2CppObjectBase=>this as X;
 }
}
namespace Il2CppInterop.Runtime.InteropTypes.Arrays {
 public class Il2CppReferenceArray<X>:Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase {
  readonly X[] data;
  public Il2CppReferenceArray(X[] xs){data=(X[])xs.Clone();}
  public int Length=>data.Length;
  public X this[int i]{get=>data[i];set=>data[i]=value;}
  public X[] Copy()=>data.ToArray();
 }
}
namespace Il2CppSystem.Collections.Generic {
 public class List<X>:Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase {
  readonly System.Collections.Generic.List<X> a=new();
  public void Add(X x)=>a.Add(x);
  public int Count=>a.Count;
  public X this[int i]=>a[i];
 }
}
namespace UnityEngine {
 public class Object:Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase {
  public string name="";
  public static implicit operator bool(Object o)=>o!=null&&o.Pointer!=IntPtr.Zero;
  public int GetInstanceID()=>Pointer.ToInt32();
  public string GetID()=>name;
  public static void DontDestroyOnLoad(GO obj){obj.scene.handle=1;}
 }
 public static class Resources {
  public static readonly List<Object> all=new();
  public static X[] FindObjectsOfTypeAll<X>()=>all.OfType<X>().ToArray();
 }
 public struct Scene {public int handle;public bool IsValid()=>handle!=0;}
 public class GameObject:Object {
  public Scene scene;
  public T transform;
  public bool activeSelf=true,activeInHierarchy=false;
  public GameObject(){transform=new T{gameObject=this};}
 }
 public class Transform:Object {
  public GO gameObject;
  public T parent;
  public int childCount;
  public T GetChild(int i)=>throw new NotSupportedException();
  public bool IsChildOf(T o)=>throw new NotSupportedException();
  public X[] GetComponentsInChildren<X>(bool b)=>throw new NotSupportedException();
  public X[] GetComponentsInParent<X>(bool b)=>throw new NotSupportedException();
 }
 public class Animator:Object{}
 public class Renderer:Object{public bool enabled;}
 public class LODGroup:Object{}
 public static class Time{public static int frameCount;}
}
namespace Jiangyu.Sdk {
 public class PatchInfo {public object Instance,Result; public object[] Args; public bool IsResultOverridden;}
}
namespace Il2CppMenace.Strategy {
 public enum ModularVehicleType:int{}
 public enum HeavyWalkerSlot:int{}
 public class ModularVehicleTemplate:UnityEngine.Object{public ModularVehicleType Type;}
 public class ModularVehicleWeaponSetup:Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase {
  public ModularVehicleType Vehicle;
  public HeavyWalkerSlot HeavyWalkerSlot;
  public GO StandaloneModel,BarrelOnlyModel,OverrideChassisModel;
  public Row Duplicate()=>new Row{Vehicle=Vehicle,HeavyWalkerSlot=HeavyWalkerSlot,StandaloneModel=StandaloneModel,
   BarrelOnlyModel=BarrelOnlyModel,OverrideChassisModel=OverrideChassisModel};
 }
 public class ModularVehicleWeaponTemplate:UnityEngine.Object{
  public static Action<ModularVehicleWeaponTemplate> OnSet;
  public static int Writes;
  Arr rows;
  public Arr Setups {get=>rows;set{rows=value;Writes++;OnSet?.Invoke(this);}}
  public Row GetSetup(ModularVehicleTemplate model)=>Setups.Copy().FirstOrDefault(r=>r.Vehicle==model.Type);
 }
 public class ModularVehicleSystem {public void VisuallyMountWeapons(){} public void AttachPrefab(){}}
}
namespace Il2CppMenace.Items {
 public class VehicleItemTemplate:UnityEngine.Object {public Ent EntityTemplate;}
 public class ItemContainer:Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase{public ItemContainer m_ModularVehicle;public Ent m_Template;}
}
namespace Il2CppMenace.Tactical {
 public class EntityTemplate:UnityEngine.Object{public ModularVehicleTemplate ModularVehicle;public Roots Prefabs=new();}
 public class EntityVisuals{public void DetermineArmorPrefab(){}}
 public class Element:UnityEngine.Object{public T transform;public Element GetEntity()=>this;public Ent GetTemplate()=>throw new NotSupportedException();}
}
namespace Il2CppUI.PrefabControllers {
 public class ArmoryElement:UnityEngine.Object {public Ent m_Template;public T transform;}
}
namespace PreC.F01 {
 static class Receiver {public static void Validate(string a,GO b,GO c,GO d){}}
}
namespace PreC.Unified {
 internal class ProofOwnership {
  public T Parking=new GO{activeSelf=false}.transform;
  public int CreatedRoots,Accepted,Retired=0;
  public static ProofOwnership Open()=>new ProofOwnership();
  public void BeginCase(){}
  public void CheckTree(){}
  public void Accept(GO a,GO b){CreatedRoots++;Accepted++;}
  public void ApplyGeometry(int x,int y){}
  public void Seal(){}
  public void Close(Action<GO> cb){}
  public void Detach(){}

 }
 internal static class FamilyUpper {
  public static GO Prepare(string car,string id,GO source,GO shell,T park,out GO fitted){var g=new GO();g.transform.parent=park;park.childCount++;g.scene=park.gameObject.scene;return fitted=g;}
 }
 internal static class CustomArt {
  public static GO PrepareLocal(string id,int key,GO source,GO art,T park,GO donor,out GO local){
   local=new GO();
   if(key==16194||key==16195)return source;
   if(key!=0&&key!=2&&key!=7)throw new Exception("unmanaged artwork");
   var g=new GO();g.transform.parent=park;park.childCount++;g.scene=park.gameObject.scene;return g;
  }
 }
 internal class Seam06 {
  public void Track(GO a,GO b,GO c,T p){}
  public void Apply(){}
  public void Audit(List<int> ids){}
 }
 internal static class DisplayRecord{public static void Add(GO g,List<int> v)=>v.Add(g.GetInstanceID());}
}
namespace PreC.Unified.PCM {
 internal class ColorBank{
  GO[] bodies;
  public void Prepare(string dir,T p,GO[] e,GO[] s,GO[] a,GO[] b,GO[] c){bodies=e.Concat(s).ToArray();}
  public void Track(int i,GO a,GO b){}
  public void Detail(int k,int i,GO g,GO detail){}
  public void Apply(){}
  public void Close(){}
  public void Audit(List<int> ids){}
  public GO BodyAt(int i)=>bodies[i];
  public bool Matches(int i,GO e,GO o)=>bodies[i]==e&&bodies[2+i]==o;
 }
}
