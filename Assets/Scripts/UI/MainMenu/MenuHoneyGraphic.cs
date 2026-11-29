using UnityEngine;
using UnityEngine.UI;

// Небольшой векторный декор меню: остаётся чётким при любом разрешении.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class MenuHoneyGraphic : MaskableGraphic
{
    public enum Motif { Bee, Rule, Drops }
    [SerializeField] private Motif motif;
    private float emphasis = 1f;
    public void Configure(Motif value) { motif = value; raycastTarget = false; SetVerticesDirty(); }
    public void SetEmphasis(float value)
    {
        if (Mathf.Abs(emphasis-value)<.002f) return;
        emphasis=value; SetVerticesDirty();
    }
    private Vector2 Point(float x,float y) => rectTransform.rect.center + Vector2.Scale(new Vector2(x,y),rectTransform.rect.size);
    private void Triangle(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Color tint)
    {
        tint.a*=emphasis; int first=mesh.currentVertCount;
        mesh.AddVert(a,tint,Vector2.zero);mesh.AddVert(b,tint,Vector2.zero);mesh.AddVert(c,tint,Vector2.zero);
        mesh.AddTriangle(first,first+1,first+2);
    }
    private void Ellipse(VertexHelper mesh,float x,float y,float rx,float ry,Color tint,int segments=32)
    {
        for(int i=0;i<segments;i++)
        {
            float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
            Triangle(mesh,Point(x,y),Point(x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry),Point(x+Mathf.Cos(b)*rx,y+Mathf.Sin(b)*ry),tint);
        }
    }
    private void Quad(VertexHelper mesh,float left,float bottom,float right,float top,Color tint)
    {
        Triangle(mesh,Point(left,bottom),Point(left,top),Point(right,top),tint);
        Triangle(mesh,Point(left,bottom),Point(right,top),Point(right,bottom),tint);
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();Color gold=new Color32(243,180,67,255),light=new Color32(255,232,170,255),ink=new Color32(84,49,27,255);
        if(motif==Motif.Bee)
        {
            Ellipse(mesh,-.17f,.12f,.18f,.23f,new Color(1,.95f,.79f,.85f));
            Ellipse(mesh,.17f,.12f,.18f,.23f,new Color(1,.95f,.79f,.85f));
            Ellipse(mesh,0,-.06f,.18f,.31f,ink);Ellipse(mesh,0,-.035f,.15f,.28f,gold);
            Quad(mesh,-.145f,-.02f,.145f,.035f,ink);Quad(mesh,-.13f,-.17f,.13f,-.11f,ink);
            Ellipse(mesh,0,.24f,.105f,.12f,ink);Ellipse(mesh,-.025f,.275f,.023f,.025f,light);
            Ellipse(mesh,-.2f,.18f,.08f,.1f,new Color(1,1,1,.65f));
            Quad(mesh,-.47f,-.025f,-.3f,-.01f,light);Quad(mesh,.3f,-.025f,.47f,-.01f,light);
        }
        else if(motif==Motif.Rule)
        {
            Quad(mesh,-.46f,-.035f,-.06f,.035f,new Color(light.r,light.g,light.b,.65f));
            Quad(mesh,.06f,-.035f,.46f,.035f,new Color(light.r,light.g,light.b,.65f));
            Ellipse(mesh,0,0,.026f,.28f,gold,6);
        }
        else
        {
            Quad(mesh,-.42f,.1f,.42f,.23f,gold);
            Ellipse(mesh,-.27f,.02f,.018f,.2f,gold);Ellipse(mesh,.24f,-.06f,.026f,.29f,gold);
            Ellipse(mesh,-.277f,.08f,.005f,.09f,light);Ellipse(mesh,.23f,.04f,.007f,.13f,light);
        }
    }
}
