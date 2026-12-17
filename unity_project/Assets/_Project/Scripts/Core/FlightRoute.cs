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
            // Wind through different corners of the perimeter on each stage without
            // overlapping the twelve placement pads. Keep the opening lesson's timing.
            switch ((stage - 1) % 8)
            {
                case 1:
                    knots[2].y = 4.11f; knots[4].x = 3.37f;
                    knots[6].y = -2.99f; knots[8].x = -4.38f; break;
                case 2:
                    knots[1].y = 4.02f; knots[2].y = 5.1f;
                    knots[4].x = 4.45f; knots[7] = new Vector3(-3.15f,-3.08f); break;
                case 4:
                    knots[3] = new Vector3(3.33f,3.91f); knots[4].x = 4.47f;
                    knots[6].y = -2.88f; knots[8].x = -3.34f; break;
                case 5:
                    knots[0].x = -4.4f; knots[3].y = 4.04f; knots[5].x = 3.4f;
                    knots[7].x = -4.49f; knots[9].y = 2.87f; break;
                case 6:
                    knots[1].y=4.05f; knots[3].x=3.5f; knots[4].x=4.32f;
                    knots[6].y=-3.74f; knots[9].x=-3.32f; break;
            }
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
                // Short, irregularly colored stone joints follow the same tangent as the enemies.
                float seam=14;
                int joint=0;
                for(int j=1;j<path.Count;j++)
                {
                    Vector2 step=(path[j]-path[j-1])*100;
                    Vector2 tangent=step.normalized;
                    Vector2 cross=new Vector2(-tangent.y,tangent.x);
                    for(;seam<step.magnitude;seam+=36)
                    {
                        Vector2 center=(Vector2)path[j-1]*100+tangent*seam;
                        Vector2 a=center-cross*28-tangent*3;
                        Vector2 b=center+cross*28+tangent*3;
                        int vertex=mesh.currentVertCount;
                        Color32 grout=new Color32(129,68,38,(byte)(joint++%3==0 ? 76 : 53));
                        mesh.AddVert(a,grout,Vector2.zero);
                        mesh.AddVert(b,grout,Vector2.zero);
                        mesh.AddVert(b+2.8f*tangent,grout,Vector2.zero);
                        mesh.AddVert(a+2.8f*tangent,grout,Vector2.zero);
                        mesh.AddTriangle(vertex,vertex+1,vertex+2);
                        mesh.AddTriangle(vertex,vertex+2,vertex+3);
                    }
                    seam-=step.magnitude;
                }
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
