using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    // All points live in the same reference space as the map art, including on tall screens.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ChartTrail : MaskableGraphic
    {
        internal Vector2[] stops = new Vector2[8];
        private Vector2[] _original;
        internal int reached;
        private int _progress;
        internal void SetCourse(int biome, int unlocked)
        {
            reached=unlocked;
            _original=biome switch
            {
                1 => new[] {new Vector2(275,-325), new Vector2(-35,-291), new Vector2(-326,-124), new Vector2(-109,101),
                    new Vector2(263,45), new Vector2(318,306), new Vector2(-115,388), new Vector2(-348,527)},
                2 => new[] {new Vector2(-298,-320), new Vector2(-343,-57), new Vector2(-65,-176), new Vector2(274,-318),
                    new Vector2(349,46), new Vector2(7,157), new Vector2(-316,359), new Vector2(151,500)},
                3 => new[] {new Vector2(176,-300), new Vector2(-218,-328), new Vector2(-341,-61), new Vector2(-28,35),
                    new Vector2(326,-23), new Vector2(201,230), new Vector2(-139,277), new Vector2(153,511)},
                4 => new[] {new Vector2(-309,-316), new Vector2(21,-212), new Vector2(337,-309), new Vector2(243,4),
                    new Vector2(-132,29), new Vector2(-328,323), new Vector2(55,300), new Vector2(359,495)},
                _ => new[] {new Vector2(-318,-320),new Vector2(31,-315),new Vector2(351,-154),new Vector2(269,118),
                    new Vector2(-32,55),new Vector2(-350,182),new Vector2(-103,446),new Vector2(315,470)}
            };
            Expand(0);
        }

        internal void Expand(float extra)
        {
            for (int i = 0; i < stops.Length; ++i)
            {
                stops[i] = _original[i];
                stops[i].y += Mathf.Clamp((_original[i].y - 90f) / 452f, -1f, 1f) * extra * .5f;
            }
            SetVerticesDirty();
        }
        internal Vector2 Along(int segment,float t)
        {
            Vector2 a=stops[segment], b=stops[segment+1], d=b-a;
            Vector2 bend=new Vector2(-d.y,d.x).normalized*(segment%2==0 ? 47 : -36);
            return Vector2.Lerp(a,b,t) + bend*(4*t*(1-t));
        }

        private void Update()
        {
            int step = Mathf.FloorToInt(Time.unscaledTime*15);
            if (_progress == step) return;
            _progress = step;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (stops == null) return;
            for (int i=0; i<stops.Length-1; ++i)
            {
                bool open=i<reached;
                int count=Mathf.RoundToInt(Vector2.Distance(stops[i],stops[i+1])/36);
                for (int k=0;k<=count*2;k++)
                {
                    float along=k/(count*2f);
                    Vector2 p=Along(i,along);
                    Vector2 direction=(Along(i,along+.001f)-Along(i,along-.001f)).normalized;
                    var side=new Vector2(-direction.y,direction.x)*(open ? 10 : 7);
                    var ink=new Color32(12,29,47,184);
                    int n=vh.currentVertCount;
                    vh.AddVert(p-side,ink,Vector2.zero);
                    vh.AddVert(p+side,ink,Vector2.zero);
                    if(k==0) continue;
                    vh.AddTriangle(n-2,n,n-1);
                    vh.AddTriangle(n,n+1,n-1);
                }
                for (int j=1; j<count; ++j)
                {
                    float t=j/(float)count;
                    var p = Along(i,t);
                    if (Vector2.Distance(p,stops[i]) < 56 || Vector2.Distance(p,stops[i+1]) < 56) continue;
                    float pulse = open ? Mathf.Pow(.5f+.5f*Mathf.Cos((t-_progress/28f)*6.28f),4) : 0;
                    float r=(open ? 12 : 9)+pulse*5;
                    Gem(vh,p,r+3,new Color32(14,33,51,246));
                    Gem(vh,p,r,open ? new Color32(255,210,81,255) : new Color32(244,244,234,235));
                }
            }
        }
        private static void Gem(VertexHelper vh,Vector2 p,float r,Color32 ink)
        {
            int n=vh.currentVertCount;
            vh.AddVert(p+Vector2.up*r,ink,Vector2.zero);
            vh.AddVert(p+Vector2.right*r,ink,Vector2.zero);
            vh.AddVert(p+Vector2.down*r,ink,Vector2.zero);
            vh.AddVert(p+Vector2.left*r,ink,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);
            vh.AddTriangle(n,n+2,n+3);
        }
    }

    public sealed partial class PortraitMatch
    {
        private ChartTrail _chart;
        private FlightWeather _mapWeather;
        private RawImage _mapCompanion;
        private Sprite _sealSprite;
        private int _visitedStop;
        private readonly Text[] _starsByStop = new Text[Data.JourneyRules.StagesPerRegion];

        private readonly RectTransform[] _stageLocks = new RectTransform[Data.JourneyRules.StagesPerRegion];

        private RectTransform ChartLock(Transform parent, float y)
        {
            var badge = Rect("Candado", parent, Vector2.up * y, new Vector2(50, 54));
            var arc = Surface(Rect("Arco", badge, Vector2.up * 9, Vector2.one * 35), FlightSun);
            arc.sprite = HarborSeal();
            arc.type = Image.Type.Simple;
            var hole = Surface(Rect("Interior", badge, Vector2.up * 9, Vector2.one * 21), FlightInk);
            hole.sprite = HarborSeal();
            hole.type = Image.Type.Simple;
            Surface(Rect("Borde", badge, Vector2.down * 9, new Vector2(49, 35)), FlightInk);
            Surface(Rect("Cierre", badge, Vector2.down * 9, new Vector2(43, 29)), FlightSun);
            Surface(Rect("Llave", badge, Vector2.down * 9, new Vector2(7, 15)), FlightInk);
            return badge;
        }

        private Sprite HarborSeal()
        {
            if (_sealSprite != null) return _sealSprite;
            const int n=160;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float dx=x-79.5f,dy=y-79.5f;
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                float g = r > 75 ? .35f : r > 69 ? 1 : r > 65 ? .46f : Mathf.Lerp(.65f,1,y/(float)n);
                pixels[x+n*y]=new Color(g,g,g,Mathf.Clamp01(79-r));
            }
            var plate=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Sello de puerto"};
            plate.SetPixels32(pixels);
            plate.Apply(false,true);
            _sealSprite=Sprite.Create(plate,new Rect(0,0,n,n),Vector2.one*.5f);
            return _sealSprite;
        }

        private void CreateChartStops(RectTransform page)
        {
            var line=Rect("Ruta punteada",page,Vector2.zero,new Vector2(1080,1920));
            _chart=line.gameObject.AddComponent<ChartTrail>();
            _chart.raycastTarget=false;
            _chart.SetCourse(0,0);
            for(int i=0;i<_chart.stops.Length;i++)
            {
                int index=i;
                float width=i==7 ? 176 : 139;
                var stop=Rect("Nivel de la ruta "+(i+1),page,_chart.stops[i],Vector2.one*width);
                var seal=stop.gameObject.AddComponent<Image>();
                seal.sprite=HarborSeal();
                var shade=stop.gameObject.AddComponent<Shadow>();
                shade.effectDistance=new Vector2(0,-7);
                shade.effectColor=new Color32(18,34,54,196);
                var inside=Rect("Centro",stop,Vector2.zero,Vector2.one*(width*.79f)).gameObject.AddComponent<Image>();
                inside.sprite=HarborSeal();
                inside.raycastTarget=false;
                var button=_mapNodes[i]=stop.gameObject.AddComponent<Button>();
                button.targetGraphic=inside;
                button.transition=Selectable.Transition.None;
                stop.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
                button.onClick.AddListener(()=>{PlayCue(0); SelectMapStage(StageFromNode(index));});
                _mapNodeLabels[i]=Label("Etapa",stop,"",Vector2.up*3,new Vector2(width*.73f,75),46,Cream,true);
                _starsByStop[i]=OutlinedTitle("Distinción",stop,"",Vector2.down*(width*.51f),new Vector2(218,54),34,FlightSun);
                _stageLocks[i] = ChartLock(stop, -width * .38f);
                if (i==7) CompassMark(stop,Vector2.up*87,32);
            }
            _mapCompanion=FlightIcon(page,0,Vector2.zero,110);
        }

        private void PaintStop(int i, bool selected, bool open, int stars, int number)
        {
            var button=_mapNodes[i];
            button.interactable=open;
            _stageLocks[i].gameObject.SetActive(!open);
            ((RectTransform)button.transform).anchoredPosition=_chart.stops[i];
            button.GetComponent<Image>().color=selected && open ? FlightSun : open ? NovvinAqua : new Color32(185,200,212,255);
            button.targetGraphic.color=selected && open ? new Color32(223,76,34,255) : open ? new Color32(7,114,119,255) : FlightInk;
            _mapNodeLabels[i].text=Data.JourneyRules.StageName(number);
            _mapNodeLabels[i].color=open ? Cream : new Color32(191,214,227,255);
            _starsByStop[i].text=!open ? "" : stars>0 ? new string('★',stars) : selected && open ? "JUGAR" : i==7 ? "FINAL" : "";
            _starsByStop[i].font=_hubHeadingFont;
            if (selected) _visitedStop=i;
        }

        private void AnimateChart(float now)
        {
            if (_journeyMap == null || !_journeyMap.gameObject.activeInHierarchy) return;
            RewardCel(_mapCompanion,3,(int)(now*10));
            var point=_chart.stops[_visitedStop];
            _mapCompanion.rectTransform.anchoredPosition=point+new Vector2(point.x > 0 ? -79 : 79,74+10*Mathf.Sin(now*3));
            _mapCompanion.enabled=_mapPlay.interactable;
        }
    }
}
