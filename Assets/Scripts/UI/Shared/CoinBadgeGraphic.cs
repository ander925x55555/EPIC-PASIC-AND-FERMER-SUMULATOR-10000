using UnityEngine;
using UnityEngine.UI;

// Векторная монета с медовой ячейкой: не размывается при масштабировании HUD.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CoinBadgeGraphic : MaskableGraphic
{
    private Vector2 Point(float x,float y) => rectTransform.rect.center+
        new Vector2(x,y)*Mathf.Min(rectTransform.rect.width,rectTransform.rect.height);
    private void Triangle(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Color tint)
    {
        int first=mesh.currentVertCount;
        mesh.AddVert(a,tint,Vector2.zero);mesh.AddVert(b,tint,Vector2.zero);mesh.AddVert(c,tint,Vector2.zero);
        mesh.AddTriangle(first,first+1,first+2);
    }
    private void Disc(VertexHelper mesh,float radius,Color top,Color bottom)
    {
        const int segments=48;int first=mesh.currentVertCount;
        mesh.AddVert(Point(0,0),Color.Lerp(bottom,top,.5f),Vector2.zero);
        for(int i=0;i<=segments;i++)
        {
            float angle=i*Mathf.PI*2/segments;float y=Mathf.Sin(angle);
            mesh.AddVert(Point(Mathf.Cos(angle)*radius,y*radius),Color.Lerp(bottom,top,y*.5f+.5f),Vector2.zero);
            if(i>0)mesh.AddTriangle(first,first+i,first+i+1);
        }
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Disc(mesh,.47f,new Color32(192,118,29,255),new Color32(126,69,22,255));
        Disc(mesh,.425f,new Color32(255,235,160,255),new Color32(224,154,42,255));
        Disc(mesh,.34f,new Color32(255,211,93,255),new Color32(242,173,45,255));
        var ink=new Color32(155,91,21,255);
        for(int i=0;i<6;i++)
        {
            float a=(30+i*60)*Mathf.Deg2Rad,b=(30+(i+1)*60)*Mathf.Deg2Rad;
            Vector2 outerA=Point(Mathf.Cos(a)*.22f,Mathf.Sin(a)*.22f),outerB=Point(Mathf.Cos(b)*.22f,Mathf.Sin(b)*.22f);
            Vector2 innerA=Point(Mathf.Cos(a)*.165f,Mathf.Sin(a)*.165f),innerB=Point(Mathf.Cos(b)*.165f,Mathf.Sin(b)*.165f);
            Triangle(mesh,outerA,outerB,innerB,ink);Triangle(mesh,outerA,innerB,innerA,ink);
        }
        Triangle(mesh,Point(-.27f,.25f),Point(-.18f,.33f),Point(-.08f,.29f),new Color32(255,251,214,230));
    }
}
