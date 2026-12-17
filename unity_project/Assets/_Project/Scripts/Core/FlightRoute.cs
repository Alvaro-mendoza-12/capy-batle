using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    // Positions are in combat units. Rendering and enemy movement share this exact polyline.
    internal static class FlightRoute
    {
        internal static int WindSlot(int stage, int wave) => ((stage - 1) * 7 + (wave - 1) * 5 + 2) % 12;

        internal static List<Vector3> Build(int stage)
        {
            var trail = new List<Vector3>(32);
            float side = stage % 2 == 0 ? -1 : 1;
            float bulge = (stage % 3 - 1) * .41f;
            var knots = new []
            {
                new Vector3(-3.86f, 4.43f), new Vector3(-1.25f, 4.88f + bulge * .48f),
                new Vector3(1.86f, 4.63f - bulge), new Vector3(4.17f, 4.58f),
                new Vector3(3.92f + bulge, .83f), new Vector3(4.13f, -3.47f),
                new Vector3(.64f, -3.37f + bulge), new Vector3(-3.97f,-3.43f),
                new Vector3(-4.14f - bulge, -.36f), new Vector3(-3.76f, 1.94f)
            };
            for (int i=0; i<knots.Length; ++i) knots[i].x *= side;
            trail.Add(knots[0]);
            for (int i=1; i<knots.Length-1; ++i)
            {
                Vector3 a = Vector3.Lerp(knots[i], knots[i-1], .33f);
                Vector3 b = Vector3.Lerp(knots[i], knots[i+1], .33f);
                for (int k=0;k<=4;k++)
                {
                    float t=k/4f;
                    trail.Add(Vector3.Lerp(Vector3.Lerp(a,knots[i],t),Vector3.Lerp(knots[i],b,t),t));
                }
            }
            trail.Add(knots[knots.Length-1]);
            return trail;
        }
    }

    // One canvas mesh for the entire route, including the brass edges and direction markers.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class AirLaneGraphic : MaskableGraphic
    {
        private List<Vector3>[] _tracks;
        internal void Draw(List<Vector3>[] tracks)
        {
            _tracks = tracks;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_tracks == null) return;
            foreach (var path in _tracks)
            {
                Ribbon(mesh,path,42,-6,new Color32(13,38,46,165));
                Ribbon(mesh,path,40,0,new Color32(74,55,48,255));
                Ribbon(mesh,path,37,0,new Color32(255,218,143,255));
                Ribbon(mesh,path,32,0,new Color32(195,125,70,255));
                Ribbon(mesh,path,29,0,new Color32(244,183,103,255));
                float next=115;
                for(int i=1;i<path.Count;i++)
                {
                    Vector2 delta=(path[i]-path[i-1])*100;
                    Vector2 d=delta.normalized, normal=new Vector2(-d.y,d.x);
                    for(;next<delta.magnitude;next+=124)
                    {
                        Vector2 p=(Vector2)path[i-1]*100+d*next;
                        int n=mesh.currentVertCount;
                        Color32 c=new Color32(132,69,39,146);
                        mesh.AddVert(p-10*d+14*normal,c,Vector2.zero);
                        mesh.AddVert(p+10*d,c,Vector2.zero);
                        mesh.AddVert(p-10*d-14*normal,c,Vector2.zero);
                        mesh.AddVert(p-2*d,c,Vector2.zero);
                        mesh.AddTriangle(n,n+1,n+3);
                        mesh.AddTriangle(n+3,n+1,n+2);
                    }
                    next-=delta.magnitude;
                }
            }
        }

        private static void Ribbon(VertexHelper mesh, List<Vector3> path, float radius, float y, Color32 tint)
        {
            for (int i=0;i<path.Count;i++)
            {
                Vector2 p=(Vector2)path[i]*100 + Vector2.up*y;
                Vector2 direction=(path[Mathf.Min(i+1,path.Count-1)]-path[Mathf.Max(0,i-1)]).normalized;
                Vector2 normal=new Vector2(-direction.y,direction.x)*radius;
                int n=mesh.currentVertCount;
                mesh.AddVert(p+normal,tint,Vector2.zero);
                mesh.AddVert(p-normal,tint,Vector2.zero);
                if (i==0) continue;
                mesh.AddTriangle(n-2,n,n-1);
                mesh.AddTriangle(n-1,n,n+1);
            }
        }
    }
}
