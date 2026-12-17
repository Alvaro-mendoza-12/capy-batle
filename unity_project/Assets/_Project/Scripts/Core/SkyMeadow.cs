using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CapyMergeDefense.Core
{
    // Clusters share one mesh. UV.y is the displacement weight at the tip of each blade.
    internal static class SkyMeadow
    {
        internal static Mesh Plant(Transform parent, SkyRoyale game, Material leaves)
        {
            var seed=new System.Random(471);
            var points=new List<Vector3>(200000);
            var colors=new List<Color32>(200000);
            var indices=new List<int>(275000);
            var weight=new List<Vector2>(200000);
            float Rand(float min,float max)=>min+(float)seed.NextDouble()*(max-min);
            Vector3 Axis(float angle)=>new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            void Triangle(Vector3 a,Vector3 b,Vector3 c,Color32 bottom,Color32 top,float bend)
            {
                int v=points.Count;
                points.Add(a);points.Add(b);points.Add(c);
                indices.Add(v);indices.Add(v+1);indices.Add(v+2);
                colors.Add(bottom);colors.Add(bottom);colors.Add(top);
                weight.Add(Vector2.zero);weight.Add(Vector2.zero);weight.Add(new Vector2(0,bend));
            }
            Color32 green=new Color32(66,119,42,255);
            Color32 dark=new Color32(23,80,65,255);
            Color32 sun=new Color32(227,246,106,255);
            Color32 copper=new Color32(255,149,39,255);
            Color32 snow=new Color32(252,255,234,255);
            // Avoid growing reeds on the bridge decks or the central court.
            for(int i=0;i<3850;i++)
            {
                float x=Rand(-60,60),z=Rand(-60,60);
                if(Mathf.Abs(Mathf.Abs(z)-16)<1.46f || x*x+z*z<36) continue;
                bool wet=Mathf.Abs(Mathf.Abs(z)-16)<2.13f;
                if(wet && (Mathf.Abs(x)<2 || Mathf.Abs(Mathf.Abs(x)-26)<2)) continue;
                var center=new Vector3(x,SkyWorld.Elevation(z),z);
                float size=wet?.47f:Rand(.08f,.28f);
                int blades=wet?24:10;
                var tint=Color.Lerp(green,sun,Rand(.25f,1));
                for(int k=0;k<blades;k++)
                {
                    var basePos=center+Axis(Rand(0,6.28f))*Rand(0,.45f);
                    basePos.y=SkyWorld.Elevation(basePos.z)-.011f;
                    var side=Axis(Rand(0,6.28f))*Rand(.017f,.039f);
                    var tip=basePos+Vector3.up*size*Rand(.58f,1.35f)+Axis(k)*size*.42f;
                    Triangle(basePos-side,basePos+side,tip,green,tint,size*.33f);
                }
                if(i%5!=0 && !wet) continue;
                for(int k=0;k<3;k++)
                {
                    var stem=center+Axis(k*2)*Rand(.08f,.36f);
                    var head=stem+Vector3.up*(size+.09f+Rand(-.025f,.09f));
                    Triangle(stem-Vector3.right*.014f,stem+Vector3.right*.014f,head,green,sun,.012f);
                    Color32 petal=i%3==0?copper:i%3==1?snow:new Color32(171,163,253,255);
                    for(int j=0;j<5;j++)
                    {
                        var edge=head+Axis(j*1.257f)*.066f+Vector3.up*Rand(.015f,.053f);
                        var span=Axis(j*1.257f+1.57f)*.035f;
                        Triangle(edge-span,edge+span,head,petal,copper,.009f);
                    }
                }
            }
            // Flat, overlapping leaf clusters catch the light independently of the trunk.
            foreach(var b in game.Blocks)
            {
                if(b.Kind!=3) continue;
                Vector3 center=new Vector3(b.Pos.x*.02f,0,b.Pos.y*.02f);
                center.y=SkyWorld.Elevation(center.z)+.74f;
                bool north=center.z>0;
                bool amber=center.x<0 && !north;
                for(int k=0;k<13;k++)
                {
                    float angle=k*2.39996f;
                    var r=Axis(angle);
                    float h=1.98f+k*.151f;
                    float radius=north?1.34f-.069f*k:Rand(.74f,1.57f);
                    var bunch=center+Vector3.up*h+r*radius;
                    for(int j=0;j<54;j++)
                    {
                        Vector3 d=Axis(j*2.4f);
                        float rise=Rand(-.36f,.5f);
                        var p=bunch+d*Rand(.08f,north?.52f:.78f)+Vector3.up*rise;
                        var span=Axis(Rand(0,6.28f))*.205f;
                        Color32 low=amber?new Color32(163,52,20,255):dark;
                        Color32 high=amber?copper:north?new Color32(89,202,142,255):sun;
                        Color32 bright=Color.Lerp(low,high,Mathf.Clamp01(.51f+rise+.11f*(h-3)+Rand(-.13f,.13f)));
                        Triangle(p-span,p+span,p+Vector3.up*Rand(.24f,.49f)+d*.32f,bright,Color.Lerp(bright,high,.44f),.095f);
                        Triangle(p-span,p+span,p-Vector3.up*.29f-r*.12f,bright,Color.Lerp(bright,low,.2f),.066f);
                    }
                }
            }
            var mesh=new Mesh {name="Hierbas, flores y hojas",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0,weight);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var obj=new GameObject("Prados de Ámbar",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=leaves;
            return mesh;
        }
    }
}
