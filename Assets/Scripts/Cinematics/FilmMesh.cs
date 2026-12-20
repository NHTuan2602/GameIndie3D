using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

// Small mesh builder for the film set. Coordinates are in metres, actors face -Z.
public sealed class FilmMesh
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> faces = new List<int>();
    public static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);
    static Color32 Paint(int rgb, byte shine) => new Color32((byte)(rgb >> 16),(byte)(rgb >> 8),(byte)rgb,shine);
    void Add(Vector3 point, Color32 color) { vertices.Add(point); colors.Add(color); }
    void Quad(int a,int b,int c,int d)
    {
        faces.Add(a); faces.Add(b); faces.Add(c);
        faces.Add(c); faces.Add(d); faces.Add(a);
    }

    public void Box(int color, Vector3 pos, Vector3 size, Vector3 rotation = default, byte shine=20)
    {
        var q = Quaternion.Euler(rotation);
        var c = Paint(color,shine);
        for (int axis = 0; axis < 3; axis++)
        for (int side = -1; side <= 1; side += 2)
        {
            int start = vertices.Count;
            for (int k = 0; k < 4; k++)
            {
                Vector3 p = default;
                p[axis] = side;
                p[(axis+1)%3] = k == 0 || k == 3 ? -1 : 1;
                p[(axis+2)%3] = (k < 2 ? -1 : 1) * side;
                Add(pos + q * Vector3.Scale(p, size * .5f), c);
            }
            Quad(start,start+1,start+2,start+3);
        }
    }

    public void Patch(int color, Vector3 a,Vector3 b,Vector3 c, Vector3 d)
    {
        int i=vertices.Count;
        var paint=Paint(color,15);
        Add(a,paint); Add(b,paint); Add(c,paint); Add(d,paint);
        if (Vector3.Cross(b-a,c-a).z <= 0) Quad(i,i+1,i+2,i+3);
        else Quad(i+3,i+2,i+1,i);
    }

    // Rings are described by height, horizontal radius, depth radius, and depth offset.
    public void Shape(int color,Vector3 pos, int n, params Vector4[] profile)
        => Rings(color,pos,Quaternion.identity,profile,n,25);

    void Rings(int color,Vector3 pos,Quaternion q,Vector4[] profile,int n,byte shine)
    {
        var paint=Paint(color,shine);
        int start=vertices.Count;
        for (int r=0;r<profile.Length;r++)
        {
            var row=profile[r];
            for (int j=0;j<n;j++)
            {
                float angle=(j+.5f)*Mathf.PI*2/n;
                Add(pos+q*V(row.y*Mathf.Cos(angle),row.x,row.z*Mathf.Sin(angle)+row.w),paint);
                if (r==0) continue;
                int a=start+(r-1)*n+j, b=start+(r-1)*n+(j+1)%n;
                Quad(a,a+n,b+n,b);
            }
        }
    }

    public void Oval(int color,Vector3 center,Vector3 radius,float roll=0,int n=16,byte shine=24)
    {
        int k = Mathf.Max(n/2,5);
        var rows=new Vector4[k+1];
        for (int j=0;j<=k;j++)
        {
            float a=Mathf.PI*(j/(float)k-.5f);
            rows[j]=new Vector4(radius.y*Mathf.Sin(a),radius.x*Mathf.Cos(a),radius.z*Mathf.Cos(a),0);
        }
        Rings(color,center,Quaternion.Euler(0,0,roll),rows,n,shine);
    }

    public void Rod(int color,Vector3 a,Vector3 b,float radius,float tip=-1,int n=12,byte shine=28)
    {
        Vector3 delta=b-a;
        if(delta.sqrMagnitude<.00000001f)return;
        float h=delta.magnitude;
        float end=tip<0? radius:tip;
        var rows=new []{new Vector4(0,0,0,0),new Vector4(0,radius,radius,0),
            new Vector4(h,end,end,0),new Vector4(h,0,0,0)};
        Rings(color,a,Quaternion.FromToRotation(Vector3.up,delta),rows,n,shine);
    }

    public void Rim(int color,Vector3 center,float rx,float ry,float thickness)
    {
        Vector3 last=center+Vector3.right*rx;
        for(int i=1;i<=24;i++)
        {
            float a=i*Mathf.PI/12f;
            Vector3 p=center+V(rx*Mathf.Cos(a),ry*Mathf.Sin(a),0);
            Rod(color,last,p,thickness,-1,6,140);
            last=p;
        }
    }

    public GameObject Make(string name,Transform parent,Material mat)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        go.layer=30;
        go.transform.SetParent(parent,false);
        var mesh=new Mesh {name=name};
        if (vertices.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(faces,0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        return go;
    }
}
