using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;

namespace ShadowRepairer.Editor
{
    // This project drawing uses absolute M, Q, C and Z only. Keep each aperture
    // in its own contour, then fill alternating spans between ordered crossings.
    internal static class StarWhaleGeometry
    {
        const string Source = "Assets/ShadowRepairer/Editor/StarWhale.svg.txt";
        static readonly Vector3 Eye = new(-.75f, 1.9375f, 1);
        static readonly Vector3 Lamp = new(-.0625f, 2.5f, -5);

        internal static Vector3 Point(Vector2 px, float z)
        {
            var glass = new Vector3((px.x-128)*3/256, 2.5f+(128-px.y)*3/256, 4);
            if (z>1) return Eye + (glass-Eye)*((z-1)/3);
            var paper = Eye + (glass-Eye)*(4f/3);
            return Lamp + (paper-Lamp)*((z+5)/10);
        }

        static List<List<Vector2>> Read(string id)
        {
            var path = XDocument.Load(Source).Root.Elements().Single(e=>(string)e.Attribute("id")==id);
            string[] words = path.Attribute("d").Value.Split(new[]{' ','\n','\t','\r'},StringSplitOptions.RemoveEmptyEntries);
            int i=0;
            float Number() => float.Parse(words[i++],CultureInfo.InvariantCulture);
            Vector2 Next() => new Vector2(Number(),Number());
            var result = new List<List<Vector2>>();
            var chain = new List<Vector2>();
            while (i<words.Length)
            {
                string cmd=words[i++];
                if(cmd=="M") { chain = new List<Vector2>{Next()}; continue; }
                if(cmd=="Z") { chain.Add(chain[0]); result.Add(chain); continue; }
                if(cmd!="Q" && cmd!="C") throw new FormatException("Unknown drawing command "+cmd);
                var a=chain[chain.Count-1]; var b=Next(); var c=Next();
                var d=cmd=="C" ? Next() : c;
                for(int j=1;j<=24;j++)
                {
                    float t=j/24f,u=1-t;
                    chain.Add(cmd=="C" ? a*(u*u*u)+b*(3*u*u*t)+c*(3*u*t*t)+d*(t*t*t)
                        : a*(u*u)+b*(2*u*t)+c*(t*t));
                }
            }
            return result;
        }

        internal static Mesh Create(string id,Vector3 pivot)
        {
            var chains=Read(id);
            var ys=chains.SelectMany(c=>c).Select(p=>p.y).Distinct().OrderBy(y=>y).ToArray();
            var vertices=new List<Vector3>();
            var indices=new List<int>();
            var edges=new List<(Vector2 a,Vector2 b)>();
            float depth=pivot.z>1 ? .003f : .012f;
            Vector3 Local(Vector2 p) => Point(p,pivot.z)-pivot;
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int k=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                if ((b-a).sqrMagnitude>1e-14f) { indices.Add(k);indices.Add(k+1);indices.Add(k+2); }
                if ((d-c).sqrMagnitude>1e-14f) { indices.Add(k);indices.Add(k+2);indices.Add(k+3); }
            }
            Vector3 h=Vector3.forward*depth;
            foreach(var chain in chains)
            {
                for(int i=1;i<chain.Count;i++)
                {
                    Vector2 a=chain[i-1],b=chain[i];
                    if ((a-b).sqrMagnitude<1e-9f) continue;
                    var l=Local(a);var r=Local(b);
                    Face(l-h,l+h,r+h,r-h);
                    if(a.y!=b.y) edges.Add((a,b));
                }
            }
            var spans=new List<(float x0,float x1)>();
            for(int j=1;j<ys.Length;j++)
            {
                float y0=ys[j-1],y1=ys[j];
                if(y1-y0<.00001f) continue;
                spans.Clear();
                foreach(var e in edges)
                {
                    if(Mathf.Min(e.a.y,e.b.y)>y0 || Mathf.Max(e.a.y,e.b.y)<y1) continue;
                    float X(float y) => e.a.x+(e.b.x-e.a.x)*((y-e.a.y)/(e.b.y-e.a.y));
                    spans.Add((X(y0),X(y1)));
                }
                spans.Sort((l,r)=>(l.x0+l.x1).CompareTo(r.x0+r.x1));
                if(spans.Count%2!=0) throw new FormatException("Open outline in "+id);
                for(int k=0;k<spans.Count;k+=2)
                {
                    var l=spans[k];var r=spans[k+1];
                    var a=Local(new Vector2(l.x0,y0));var b=Local(new Vector2(r.x0,y0));
                    var c=Local(new Vector2(r.x1,y1));var d=Local(new Vector2(l.x1,y1));
                    Face(a-h,b-h,c-h,d-h);
                    Face(d+h,c+h,b+h,a+h);
                }
            }
            string path="Assets/ShadowRepairer/Art/Meshes/Whale_"+id+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh) { mesh=new Mesh { name="Whale "+id };AssetDatabase.CreateAsset(mesh,path); }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
