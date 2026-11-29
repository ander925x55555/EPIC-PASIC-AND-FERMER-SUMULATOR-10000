using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Отдельная 3D-витрина. Запасы принадлежат DachaShed; здесь создаются только их визуальные копии.
internal sealed class WarehouseShelfPreview
{
    private sealed class Slot
    {
        public Transform Content, Sign, Symbol, EmptyMark;
        public GameObject Item;
    }
    private readonly GameObject root;
    private readonly DachaShed shed;
    private readonly Slot[] slots = new Slot[DachaShed.CombCapacity];
    private readonly List<Material> materials = new List<Material>();
    private readonly int[] previousCounts = { -1, -1, -1 };
    private readonly Material pink, blue, yellow, dark;
    private int previousPage = -1;
    internal RenderTexture Texture { get; }
    internal int VisibleCount { get; private set; }

    internal WarehouseShelfPreview(DachaShed shed)
    {
        this.shed = shed;
        if (shed.ShelvesModel == null) throw new InvalidOperationException("Не назначена модель полок у DachaShed.");
        root = new GameObject("Витрина склада · 3D-полки") { layer = 5 };
        root.transform.position = new Vector3(0,-240,0);
        Texture = new RenderTexture(1080,615,24,RenderTextureFormat.ARGB32)
        {
            name="Склад сарая · полки",antiAliasing=4
        };
        var camera = Child("Камера полок",root.transform,new Vector3(-.45f,1.11f,3.8f)).gameObject.AddComponent<Camera>();
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(65,78,68,255);
        camera.orthographic=true;camera.orthographicSize=.96f;camera.nearClipPlane=.05f;camera.farClipPlane=8;
        camera.cullingMask=1<<5;camera.targetTexture=Texture;camera.depth=-26;
        camera.transform.LookAt(root.transform.TransformPoint(new Vector3(0,.86f,0)));

        var wall=Material(new Color32(66,80,69,255));
        var floor=Material(new Color32(112,77,45,255));
        var paper=Material(new Color32(255,238,193,255));
        var border=Material(new Color32(91,56,29,255));
        var muted=Material(new Color32(170,154,114,255));
        pink=Material(new Color32(190,101,137,255));blue=Material(new Color32(88,128,209,255));
        yellow=Material(new Color32(246,183,51,255));dark=Material(new Color32(90,58,30,255));
        Shape(root.transform,PrimitiveType.Cube,wall,new Vector3(0,.9f,-.3f),new Vector3(4,2.2f,.04f));
        Shape(root.transform,PrimitiveType.Cube,floor,new Vector3(0,-.023f,.2f),new Vector3(4,.04f,2));

        var rack=PlaceModel(shed.ShelvesModel,root.transform,"Полки из сарая");
        // Для витрины растягиваем только ширину деревянного стеллажа, сохраняя высоту его уровней.
        rack.transform.localScale=Vector3.Scale(rack.transform.localScale,new Vector3(2.5f,1,1));
        var levels=rack.GetComponentsInChildren<MeshRenderer>()
            .Where(r=>r.name.StartsWith("Полка ",StringComparison.Ordinal))
            .Select(r=>(float)Math.Round(r.bounds.max.y-root.transform.position.y,3)).Distinct().OrderByDescending(y=>y).ToArray();
        if(levels.Length!=4)throw new InvalidOperationException("У модели полок ожидается четыре уровня.");
        int index=0;
        for(int row=0;row<4;row++)
        {
            int columns=row<2?3:2;
            for(int column=0;column<columns;column++)
            {
                float x=columns==3?(column-1)*.72f:(column==0?-.48f:.48f);
                float y=levels[row];
                var slot=slots[index++]=new Slot();
                slot.Content=Child("Место "+index,root.transform,new Vector3(x,y+.002f,0));
                slot.Sign=Child("Значок сорта "+index,root.transform,new Vector3(x,y-.041f,.205f));
                Shape(slot.Sign,PrimitiveType.Cube,border,Vector3.zero,new Vector3(.235f,.102f,.014f));
                Shape(slot.Sign,PrimitiveType.Cube,paper,new Vector3(0,0,.009f),new Vector3(.219f,.086f,.004f));
                slot.Symbol=Child("Цветок",slot.Sign,new Vector3(0,0,.016f));
                slot.EmptyMark=Shape(slot.Sign,PrimitiveType.Cube,muted,new Vector3(0,0,.017f),new Vector3(.055f,.006f,.003f));
            }
        }
        AddLight(new Vector3(-1.5f,2.1f,2.4f),new Color32(255,235,194,255),8f);
        AddLight(new Vector3(1.6f,1.4f,1.3f),new Color32(228,240,255,255),5f);
        SetOpen(false);
    }

    internal void SetOpen(bool open) => root.SetActive(open);

    internal void Refresh(bool jars,HoneyHive[] choices)
    {
        var stock=jars?shed.Jars:shed.Stock;
        bool changed=previousPage!=(jars?1:0);
        for(int i=0;i<choices.Length;i++)
        {
            int count=stock.CountFor(choices[i].Bed);
            if(previousCounts[i]!=count)changed=true;
            previousCounts[i]=count;
        }
        if(!changed)return;
        previousPage=jars?1:0;
        foreach(var slot in slots)
        {
            if(slot.Item!=null){slot.Item.SetActive(false);UnityEngine.Object.Destroy(slot.Item);slot.Item=null;}
            foreach(Transform child in slot.Symbol){child.gameObject.SetActive(false);UnityEngine.Object.Destroy(child.gameObject);}
            slot.Sign.gameObject.SetActive(!jars);slot.EmptyMark.gameObject.SetActive(true);
        }
        int visible=0;
        for(int type=0;type<choices.Length;type++)
        for(int item=0;item<previousCounts[type]&&visible<slots.Length;item++)
        {
            var slot=slots[visible++];
            slot.Item=PlaceModel(jars?shed.JarModel(type):shed.CombModel,slot.Content,jars?"Готовая банка":"Сота");
            var model=slot.Item.transform;
            var bounds=BoundsOf(slot.Item);model.localScale*=.273f/Mathf.Max(.001f,bounds.size.y);
            bounds=BoundsOf(slot.Item);
            model.position+=slot.Content.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            if(!jars)
            {
                slot.EmptyMark.gameObject.SetActive(false);
                Symbol(slot.Symbol,choices[type].Bed.FlowerName);
            }
        }
        VisibleCount=visible;
    }

    private void Symbol(Transform parent,string species)
    {
        if(species=="Клевер")
        {
            foreach(var point in new[]{new Vector3(-.018f,-.012f,0),new Vector3(.018f,-.012f,0),new Vector3(0,.018f,0)})
                Shape(parent,PrimitiveType.Sphere,pink,point,new Vector3(.033f,.033f,.006f));
            return;
        }
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.PI/4;var direction=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
            var petal=Shape(parent,species=="Подсолнух"?PrimitiveType.Sphere:PrimitiveType.Cube,
                species=="Подсолнух"?yellow:blue,direction*.024f,new Vector3(.037f,.014f,.006f));
            petal.localRotation=Quaternion.Euler(0,0,i*45);
        }
        if(species=="Подсолнух")Shape(parent,PrimitiveType.Sphere,dark,new Vector3(0,0,.004f),new Vector3(.033f,.033f,.007f));
    }

    private static Bounds BoundsOf(GameObject model)
    {
        var renderers=model.GetComponentsInChildren<Renderer>(true);var bounds=renderers[0].bounds;
        foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);return bounds;
    }

    private static GameObject PlaceModel(GameObject source,Transform parent,string name)
    {
        var model=UnityEngine.Object.Instantiate(source,parent,false);model.name=name;model.SetActive(true);
        model.transform.localPosition=Vector3.zero;
        foreach(var part in model.GetComponentsInChildren<Transform>(true))part.gameObject.layer=5;
        foreach(var collider in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.Destroy(collider);
        foreach(var script in model.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.Destroy(script);
        return model;
    }

    private static Transform Child(string name,Transform parent,Vector3 at)
    {
        var go=new GameObject(name){layer=5};go.transform.SetParent(parent,false);go.transform.localPosition=at;return go.transform;
    }

    private static Transform Shape(Transform parent,PrimitiveType type,Material material,Vector3 at,Vector3 scale)
    {
        var shape=GameObject.CreatePrimitive(type);shape.layer=5;shape.transform.SetParent(parent,false);
        shape.transform.localPosition=at;shape.transform.localScale=scale;shape.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.Destroy(shape.GetComponent<Collider>());return shape.transform;
    }

    private Material Material(Color color)
    {
        var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.18f);
        materials.Add(material);return material;
    }

    private void AddLight(Vector3 at,Color color,float intensity)
    {
        var light=Child("Свет витрины",root.transform,at).gameObject.AddComponent<Light>();
        light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=6;light.cullingMask=1<<5;
    }

    internal void Dispose()
    {
        // При выгрузке сцены Unity может удалить объекты раньше OnDestroy владельца интерфейса.
        if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}
        if(Texture!=null){Texture.Release();UnityEngine.Object.Destroy(Texture);}
        foreach(var material in materials)UnityEngine.Object.Destroy(material);
    }
}
