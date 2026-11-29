using UnityEngine;
using UnityEngine.UI;

// Векторный замок остаётся чётким и не зависит от наличия символов-эмодзи в шрифте.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CameraLockGraphic : MaskableGraphic
{
    private bool isOpen;
    public bool IsOpen
    {
        get => isOpen;
        set { if(isOpen==value)return; isOpen=value; SetVerticesDirty(); }
    }

    private Vector2 Point(Vector2 p) => rectTransform.rect.center + p * Mathf.Min(rectTransform.rect.width,rectTransform.rect.height);
    private void Triangle(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Color tint)
    {
        int first=mesh.currentVertCount;
        mesh.AddVert(Point(a),tint,Vector2.zero);mesh.AddVert(Point(b),tint,Vector2.zero);mesh.AddVert(Point(c),tint,Vector2.zero);
        mesh.AddTriangle(first,first+1,first+2);
    }

    private void Line(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color tint)
    {
        Vector2 d=b-a,side=new Vector2(-d.y,d.x).normalized*width*.5f;
        Triangle(mesh,a-side,a+side,b+side,tint);Triangle(mesh,a-side,b+side,b-side,tint);
    }

    private Vector2 ShacklePoint(Vector2 p)
    {
        if(!isOpen)return p;
        var hinge=new Vector2(.20f,.025f);
        return hinge+(Vector2)(Quaternion.Euler(0,0,-32)*(p-hinge));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Vector2 previous=new Vector2(-.20f,.025f);
        for(int i=0;i<=18;i++)
        {
            float angle=Mathf.PI-i*Mathf.PI/18;
            Vector2 next=new Vector2(Mathf.Cos(angle)*.20f,.20f+Mathf.Sin(angle)*.20f);
            Line(mesh,ShacklePoint(previous),ShacklePoint(next),.09f,color);previous=next;
        }
        Line(mesh,ShacklePoint(previous),new Vector2(.20f,.025f),.09f,color);
        // Скруглённый корпус, затем светлая замочная скважина.
        Vector2 centre=new Vector2(0,-.18f);
        Vector2 last=default,first=default;
        for(int corner=0;corner<4;corner++)
        for(int step=0;step<=4;step++)
        {
            float angle=(corner*90+step*22.5f)*Mathf.Deg2Rad;
            Vector2 at=centre+new Vector2(corner==0||corner==3?.23f:-.23f,corner<2?.16f:-.16f)
                +new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*.06f;
            if(corner==0&&step==0)first=at;else Triangle(mesh,centre,last,at,color);
            last=at;
        }
        Triangle(mesh,centre,last,first,color);
        Line(mesh,new Vector2(0,-.12f),new Vector2(0,-.26f),.065f,WorkshopStyle.Paper);
    }
}
