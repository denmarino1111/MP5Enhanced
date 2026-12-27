// The actual driver is linked by LightTests.csproj. Only the game API is simulated.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Denmarino.MP5K.Client;
using UnityEngine;
using EFT;
namespace UnityEngine.Rendering { public enum LightShadowResolution { Medium } }
namespace UnityEngine
{
    public class Object
    {
        public bool dead;
        public static implicit operator bool(Object o) => o != null && !o.dead;
        public static void Destroy(Object o) => o.dead=true;
    }
    public class Component:Object
    {
        public GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:Component=>gameObject.parts.OfType<T>().FirstOrDefault();
    }
    public class MonoBehaviour:Component { public MonoBehaviour(){} protected MonoBehaviour(IntPtr ptr){} public bool enabled=true; }
    public class GameObject:Object
    {
        public List<Component> parts=new();
        public Transform transform;
        public GameObject(string name,Transform parent=null)
        {
            transform=AddComponent<Transform>();transform.name=name;transform.parent=parent;
            parent?.children.Add(transform);
        }
        public T AddComponent<T>() where T:Component
        {
            var c=(T)(typeof(T)==typeof(SurefireAnchor)?(object)new SurefireAnchor(IntPtr.Zero):Activator.CreateInstance(typeof(T)));c.gameObject=this;parts.Add(c);return c;
        }
    }
    public class Transform:Component
    {
        public List<Transform> children=new();
        public string name;
        public Transform parent;
        public bool active=true;
        public Transform Find(string n)=>children.FirstOrDefault(t=>t.name==n);
        public bool IsChildOf(Transform p)=>this==p || (parent && parent.IsChildOf(p));
        public T[] GetComponentsInChildren<T>(bool all) where T:Component =>
            all||active?gameObject.parts.OfType<T>().Concat(children.SelectMany(c=>c.GetComponentsInChildren<T>(all))).ToArray():Array.Empty<T>();
    }
    public static class Time {public static int frameCount;}
    public enum LightType {Spot}
    public enum TextureFormat {RGBA32}
    public enum TextureWrapMode {Clamp}
    public enum LightRenderMode {ForcePixel}
    public enum LightShadows {Soft}
    public struct Color {public static Color white;}
    public struct Color32 {public byte a; public Color32(byte r,byte g,byte b,byte alpha){a=alpha;} }
    public static class Mathf
    {
        public static float Exp(float x)=>MathF.Exp(x);
        public static float SmoothStep(float a,float b,float t)
        {
            t=Math.Clamp(t,0,1);return a+(b-a)*t*t*(3-2*t);
        }
    }
    public class Texture2D:Object
    {
        public Texture2D(int w,int h,TextureFormat fmt,bool mips,bool linear){}
        public Color32[] data;
        public string name;
        public TextureWrapMode wrapMode;
        public void SetPixels32(Color32[] p)=>data=p;
        public void Apply(bool a,bool b){}
    }
    public class Light:MonoBehaviour
    {
        public LightType type; public Color color; public LightRenderMode renderMode;
        public LightShadows shadows;
        public Rendering.LightShadowResolution shadowResolution;
        public float intensity,range,spotAngle,innerSpotAngle,shadowStrength,shadowBias,shadowNormalBias,shadowNearPlane;
        public int cullingMask;
        public Texture2D cookie;
    }
}
namespace EFT
{
    public class Player:MonoBehaviour
    {
        public bool IsYourPlayer;
        public MonoBehaviour HandsController;
        public class FirearmController:MonoBehaviour { public GameObject ControllerGameObject;public Transform WeaponRoot; }
    }
}
class Program
{
    static void Check(bool test,string name)
    {
        if(!test) throw new Exception(name);
        Console.WriteLine("PASS "+name);
    }
    static void Main()
    {
        var model=new GameObject("held");
        var gun=new Player.FirearmController{ControllerGameObject=model,WeaponRoot=model.transform};
        var p=new Player{HandsController=gun,IsYourPlayer=true};
        bool Press(){Time.frameCount++;return SurefireAnchor.Toggle(p);}
        Check(!Press(),"other weapon");
        var hg=new GameObject("dm_mp5_sf328lmf",model.transform);
        var lens=new GameObject(SurefireAnchor.Node,hg.transform);
        Check(!Press(),"unrelated transform ignored");
        var lod=new GameObject("dm_mp5_sf328lmf_LOD0",hg.transform);
        lod.transform.active=false;
        p.IsYourPlayer=false;
        Check(!Press(),"non-local ignored");
        p.IsYourPlayer=true;
        hg.transform.active=false;Check(!Press(),"inactive ignored");hg.transform.active=true;
        Check(Press(),"held model, even if LOD0 hidden");
        var light=lens.transform.GetComponent<Light>();
        var driver=lens.transform.GetComponent<SurefireAnchor>();
        void Event(string method)=>driver.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(driver,null);
        Check(!SurefireAnchor.Toggle(p) && light.enabled,"one toggle per frame");
        Check(light.range==30 && light.spotAngle==65 && light.innerSpotAngle==6 && light.intensity==1.5f && light.cookie.data[0].a==0 && light.cookie.data[64*128+64].a>=250,"XC1 values and projected falloff");
        Event("LateUpdate"); Check(light.enabled && Press() && !light.enabled,"second press off");
        gun.ControllerGameObject=null;Check(Press() && light.enabled,"weapon root fallback");
        p.HandsController=null;Event("LateUpdate");Check(!light.enabled && !Press(),"unequip");
        p.HandsController=gun;
        foreach(var evt in new[]{"OnDisable","OnTransformParentChanged","ResetLight"})
        {
            if(!Press())throw new Exception("toggle");
            Event(evt);Check(!light.enabled,evt);
        }
        for(int i=0;i<100;i++)if(!Press()||!light.enabled||!Press()||light.enabled)throw new Exception("reuse");
        Check(lens.parts.OfType<Light>().Count()==1 && lens.parts.OfType<SurefireAnchor>().Count()==1,"100 cycles, single light");
        Event("OnDestroy");Check(!light && !light.cookie,"cleanup");
    }
}
