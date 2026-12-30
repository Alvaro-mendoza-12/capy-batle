using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const string CrewMode = "CAPY_ALISIOS_CREW_MODE";
        private static readonly string[] CrewPowers = {
            "Marea celeste", "Sol de obsidiana", "Catedral de hielo", "Corona del ocaso",
            "Loto del alba", "Fénix carmesí", "Rey del abismo"
        };
        private static readonly string[] CrewModes = { "Individual · 50", "Dúos · 60", "Escuadra · 60" };
        internal int EquippedCrew => Mathf.Clamp(PlayerPrefs.GetInt(CrewPreference,0),0,AlisiosDeck.Heroes.Length-1);
        internal int SelectedMode => Mathf.Clamp(PlayerPrefs.GetInt(CrewMode,0),0,CrewModes.Length-1);
        private RectTransform _crewPage, _crewPanel, _crewChoices;
        private AlisiosDeck _inspection;
        private Text _crewTitle, _crewDetails, _crewAction, _crewCount, _crewScale, _crewModeText;
        private Button _crewEquip, _crewHeroes, _crewArms;
        private int _candidate, _weaponSlot;
        private bool _showArms, _zoomCrew;
        private bool InspectingCrew => _crewPage!=null && _crewPage.gameObject.activeSelf;

        private void OpenCrewGallery()
        {
            if (_playing || _alisiosBusy || InspectingCrew) return;
            if (_crewPage==null) BuildCrewGallery();
            _candidate=EquippedCrew;
            _weaponSlot=0;
            _showArms=false;
            _crewPage.SetAsLastSibling();
            _crewPage.gameObject.SetActive(true);
            _deckModel.enabled=false;
            FitCrewGallery();
            RefreshInspection();
        }

        private readonly Dictionary<RectTransform,(Vector2 center,Vector2 size)> _portraitGallery =
            new Dictionary<RectTransform,(Vector2,Vector2)>();
        private RawImage _galleryBackground;
        private bool _galleryWide;

        private void FitCrewGallery()
        {
            var safe=CurrentPortraitSafeBounds();
            bool wide=safe.width>safe.height;
            _crewPage.sizeDelta=safe.size+Vector2.one*800;
            _crewPanel.localScale=Vector3.one*(wide ? Mathf.Min(safe.width/1920,safe.height/1080) :
                Mathf.Min(safe.width/1020f,safe.height/1590f));
            _crewChoices.gameObject.SetActive(wide && !_showArms);
            if (wide==_galleryWide) return;
            _galleryWide=wide;
            _crewPanel.sizeDelta=wide ? new Vector2(1920,1080) : new Vector2(1000,1560);
            _galleryBackground.texture=FlightArt(wide ? "PortWide" : "Port");
            if (!wide)
            {
                foreach (var item in _portraitGallery)
                {
                    item.Key.anchoredPosition=item.Value.center;
                    item.Key.sizeDelta=item.Value.size;
                }
                return;
            }
            void Place(string name,float x,float y,float w=0,float h=0)
            {
                var item=(RectTransform)_crewPanel.Find(name);
                _portraitGallery[item]=(item.anchoredPosition,item.sizeDelta);
                item.anchoredPosition=new Vector2(x,y);
                if (w>0) item.sizeDelta=new Vector2(w,h);
            }
            Place("Cubierta",0,0,1920,1080);
            Place("Cabecera",-480,0,960,1080);
            Place("Título de galería",-690,434);
            Place("Cerrar galería 3D",-170,434);
            Place("Personajes de cubierta",-712,285);
            Place("Armas de cubierta",-248,285);
            Place("Inspección 3D",480,0,944,944);
            Place("Anterior en galería",82,0);
            Place("Siguiente en galería",878,0);
            Place("Índice",130,451);
            Place("Acercar modelo",815,451);
            Place("Rotación",480,-478);
            Place("Datos de la pieza",-480,-355,960,370);
            Place("Pieza",-480,61,894,128);
            Place("Habilidad o ficha",-480,-65,880,100);
            Place("Equipar en cubierta",-480,-241);
            Place("Modo de Alisios",-702,-418);
            Place("Practicar con Ala Azul",-258,-418);
        }

        private void BuildCrewGallery()
        {
            _crewPage=Rect("Galería de cubierta",_stage,Vector2.zero,_stage.sizeDelta);
            Surface(_crewPage,new Color32(4,17,39,240)).raycastTarget=true;
            _crewPanel=Rect("Vitrina",_crewPage,Vector2.zero,new Vector2(1000,1560));
            var p=_crewPanel;
            _galleryBackground=AddArt(Rect("Cubierta",p,Vector2.zero,p.sizeDelta),FlightArt("Port"),Color.white);
            _galleryBackground.raycastTarget=true;
            Surface(Rect("Cabecera",p,new Vector2(0,644),new Vector2(1000,272)),FlightInk);
            Label("Título de galería",p,"GALERÍA",new Vector2(-292,698),new Vector2(370,116),84,Cream,true);
            MakeButton("Cerrar galería 3D",p,new Vector2(349,700),new Vector2(244,100),DeepTeal,CloseCrewGallery,out var close);
            close.text="Volver";
            _crewHeroes=MakeButton("Personajes de cubierta",p,new Vector2(-232,575),new Vector2(446,104),
                DeepTeal,()=>{ _showArms=false; RefreshInspection(); },out var heroes);
            heroes.text="Personajes";
            _crewArms=MakeButton("Armas de cubierta",p,new Vector2(232,575),new Vector2(446,104),
                DeepTeal,()=>{ _showArms=true; RefreshInspection(); },out var arms);
            arms.text="Armas";
            _crewChoices=Rect("Elegir tripulante",p,new Vector2(-480,179),new Vector2(908,84));
            for (int i=0;i<AlisiosDeck.Heroes.Length;i++)
            {
                int hero=i;
                string name=AlisiosDeck.Heroes[hero];
                MakeButton("Elegir a "+name,_crewChoices,new Vector2((i-3)*131,0),new Vector2(122,84),
                    DeepTeal,()=>{ _candidate=hero; EquipCrew(); },out var choice);
                choice.text=name;
                choice.fontSize=choice.resizeTextMaxSize=30;
                choice.rectTransform.sizeDelta=new Vector2(114,68);
            }
            var view=AddArt(Rect("Inspección 3D",p,new Vector2(0,96),Vector2.one*793),null,Color.white);
            _inspection=view.gameObject.AddComponent<AlisiosDeck>();
            MakeButton("Anterior en galería",p,new Vector2(-418,74),new Vector2(128,160),DeepTeal,()=>StepCrew(-1),out var prev);
            MakeButton("Siguiente en galería",p,new Vector2(418,74),new Vector2(128,160),DeepTeal,()=>StepCrew(1),out var next);
            prev.text="‹"; next.text="›";
            prev.fontSize=next.fontSize=prev.resizeTextMaxSize=next.resizeTextMaxSize=78;
            _crewCount=Label("Índice",p,"",new Vector2(-363,422),new Vector2(220,70),39,Cream,true);
            AddLabelOutline(_crewCount,FlightInk,3);
            MakeButton("Acercar modelo",p,new Vector2(360,421),new Vector2(228,96),DeepTeal,()=>{
                _zoomCrew=!_zoomCrew; _inspection.SetZoom(_zoomCrew);
                _crewScale.text=_zoomCrew ? "Alejar" : "Acercar";
            },out _crewScale);
            var rotate=Label("Rotación",p,"Arrastra el modelo para girarlo",new Vector2(0,-260),new Vector2(780,66),33,Cream,true);
            AddLabelOutline(rotate,FlightInk,3);
            Surface(Rect("Datos de la pieza",p,new Vector2(0,-540),new Vector2(1000,480)),FlightInk);
            _crewTitle=Label("Pieza",p,"",new Vector2(0,-380),new Vector2(960,121),87,Cream,true);
            _crewDetails=Label("Habilidad o ficha",p,"",new Vector2(0,-476),new Vector2(932,75),38,FlightSun,true);
            _crewEquip=MakeButton("Equipar en cubierta",p,new Vector2(0,-587),new Vector2(876,121),Saffron,EquipCrew,out _crewAction);
            MakeButton("Modo de Alisios",p,new Vector2(-222,-711),new Vector2(428,96),DeepTeal,CycleCrewMode,out _crewModeText);
            MakeButton("Practicar con Ala Azul",p,new Vector2(222,-711),new Vector2(428,96),DeepTeal,()=>{
                CloseCrewGallery(); OpenAlisios(true);
            },out var bird);
            bird.text="Desafiar a Ala Azul";
        }

        private void CycleCrewMode()
        {
            PlayerPrefs.SetInt(CrewMode,(SelectedMode+1)%CrewModes.Length);
            PlayerPrefs.Save();
            _crewModeText.text=CrewModes[SelectedMode];
        }
        private void StepCrew(int step)
        {
            if (_showArms) _weaponSlot=(_weaponSlot+step+15)%15;
            else _candidate=(_candidate+step+7)%7;
            RefreshInspection();
        }
        private void RefreshInspection()
        {
            _crewModeText.text=CrewModes[SelectedMode];
            _crewChoices.gameObject.SetActive(_galleryWide && !_showArms);
            _crewHeroes.interactable=_showArms;
            _crewArms.interactable=!_showArms;
            if (_showArms)
            {
                _inspection.InspectWeapon(_weaponSlot);
                _crewTitle.text=_inspection.WeaponTitle;
                _crewDetails.text=_inspection.WeaponDetails;
                _crewCount.text=$"{_weaponSlot+1:00} / 15";
                _crewAction.text="Las armas se recogen en la isla";
            }
            else
            {
                _inspection.Equip(_candidate);
                _crewTitle.text=AlisiosDeck.Heroes[_candidate];
                _crewDetails.text=CrewPowers[_candidate];
                _crewCount.text=$"{_candidate+1:00} / 07";
                _crewAction.text="Elegir a "+AlisiosDeck.Heroes[_candidate]+" y volver";
            }
            _crewEquip.interactable=!_showArms;
            _zoomCrew=false; _inspection.SetZoom(false); _crewScale.text="Acercar";
        }
        private void EquipCrew()
        {
            if (_showArms) return;
            PlayerPrefs.SetInt(CrewPreference,_candidate);
            PlayerPrefs.Save();
            CloseCrewGallery();
            ShowHome();
        }
        private void CloseCrewGallery()
        {
            if (!InspectingCrew) return;
            _crewPage.gameObject.SetActive(false);
            _deckModel.enabled=_hubPage==HubPage.Home;
        }
    }
}
