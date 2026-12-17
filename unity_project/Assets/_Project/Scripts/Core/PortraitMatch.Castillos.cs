using CapyMergeDefense.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _cupPicker, _cupPanel, _cupPause, _cupEnd, _cupHud, _radarPin;
        private Text _cupRecord, _cupReadout, _cupSkill, _cupNotice, _cupFinish, _cupStats, _cupLife;
        private RoyaleBoundary _radarZone;
        private RoyaleStick _walkStick, _castStick;
        private RectTransform _cupHealth, _cupShield, _cupXp;
        private SkyRoyale _cup;
        internal SkyRoyale CurrentCup => _cup;
        internal int? PreviewSeed { private get; set; }
        private bool _castSpecial;
        private float _lastHealth, _noticeUntilCup;
        private int _lastFound, _lastLevel, _lastKills;
        private readonly RawImage[] _magePreview = new RawImage[3];
        private Text _region;
        private readonly RectTransform[] _dots = new RectTransform[16], _markers = new RectTransform[16], _lifeBars = new RectTransform[16];
        private Text _jumpLabel, _focusLabel;
        private RawImage _view;
        private SkyWorld _sky;
        private SkyLook _look;
        private int _lastFocus;
        private static readonly string[] MagicNames = { "Brasa", "Escarcha", "Céfiro" };
        private static readonly string[] MagicSkills = { "Estallido", "Nova", "Impulso" };
        private static readonly Color[] MagicColors = { new Color32(255,104,36,255),new Color32(69,209,255,255),new Color32(59,255,167,255) };
        private bool RoyaleVisible => (_cupPicker != null && _cupPicker.gameObject.activeSelf)
            || (_cupPanel != null && _cupPanel.gameObject.activeSelf);

        private void CreateRoyaleEntry()
        {
            var start=MakeButton("Iniciar partida",_home,new Vector2(342,-684),new Vector2(310,126),Clay,OpenRoyale,out var title);
            PinPortraitEdge((RectTransform)start.transform,false);
            title.text="INICIAR PARTIDA";
            title.font=_flightFont;
            title.fontSize=title.resizeTextMaxSize=42;
            title.rectTransform.anchoredPosition=new Vector2(0,16);
            Label("Modalidad",start.transform,"CASTILLOS  /  15 BOTS",new Vector2(0,-29),new Vector2(283,36),21,Cream,true);

            _cupPicker=FullHubPage("Copa de las nubes");
            var banner=AddArt(Rect("Puerto aéreo",_cupPicker,new Vector2(0,490),new Vector2(1080,940)),FlightArt("Bazaar"),Color.white);
            banner.uvRect=new Rect(0,.48f,1,.5f);
            Weather(_cupPicker,FlightWeather.Sky.Launch);
            var board=HubCard("Elección de mago",_cupPicker,new Vector2(0,-313),new Vector2(1032,1180),HubCoal,HubAccent);
            AddClose("Salir de la copa",_cupPicker,438,846,CloseRoyale);
            OutlinedTitle("Título de la copa",_cupPicker,"CASTILLOS DEL CIELO",new Vector2(0,402),new Vector2(986,151),106,Cream);
            Label("Reglas",board,"Tú contra 15 bots   /   Sobrevive dentro del círculo",new Vector2(0,514),new Vector2(960,70),38,FlightSun,true);
            Label("Cómo jugar",board,"Pasa sobre el botín para recogerlo. Las runas suben tu nivel. Para cruzar el río a toda velocidad, usa un puente o una pluma dorada.",new Vector2(0,415),new Vector2(916,129),33,Cream);
            string[] desc={"Lanza chispas en todas direcciones.","Enfría a los rivales cercanos.","Escapa con una ráfaga de viento."};
            for(int i=0;i<3;i++)
            {
                int role=i;
                var row=HubCard(MagicNames[i],board,new Vector2(0,224-i*207),new Vector2(943,188),HubSlate,HubAccent);
                var avatar=AddArt(Rect("Hechicero",row,new Vector2(-364,0),Vector2.one*176),FlightArt("Mages"),Color.white);
                MageCel(avatar,i,0);
                _magePreview[i]=avatar;
                var name=Label("Afinidad",row,MagicNames[i].ToUpperInvariant()+"   /   "+MagicSkills[i],new Vector2(-50,38),new Vector2(430,75),53,MagicColors[i],true);
                name.alignment=TextAnchor.MiddleLeft;
                var detail=Label("Talento",row,desc[i],new Vector2(-50,-36),new Vector2(430,82),29,Cream);
                detail.alignment=TextAnchor.MiddleLeft;
                MakeButton("Jugar con "+MagicNames[i],row,new Vector2(311,0),new Vector2(241,108),Saffron,()=>StartRoyale(role),out var play);
                play.text="Jugar";
            }
            Label("Mandos",board,"WASD mueve · Arrastra la vista o usa las flechas · Clic dispara · F apunta y dispara · Espacio salta · E activa el talento · G saluda",new Vector2(0,-374),new Vector2(915,152),29,Cream);
            BuildActorGallery();
            _cupRecord=Label("Registro",board,"",new Vector2(0,-504),new Vector2(966,86),29,NovvinAqua,true);
        }

        private static void MageCel(RawImage art,int row,int frame)
        {
            art.uvRect=new Rect(.25f*(frame%4)+.002f,.25f*(3-row)+.002f,.246f,.246f);
        }

        private void OpenRoyale()
        {
            if(_playing) return;
            var p=_profile.journey;
            _cupRecord.text=$"Victorias  {p.cupWins}     /     Partidas  {p.cupGames}     /     Mejor puesto  {(p.cupRecord==0?"—":"#"+p.cupRecord)}";
            _hubNav.gameObject.SetActive(false);
            _home.gameObject.SetActive(false);
            _cupPicker.gameObject.SetActive(true);
            _cupPicker.SetAsLastSibling();
        }

        private RoyaleStick CreateStick(string title, Vector2 at,Color tint)
        {
            var pad=Rect(title,_cupHud,at,Vector2.one*243);
            var backdrop=Surface(pad,FlightInk);
            backdrop.raycastTarget=true;
            AddArt(Rect("Aro",pad,Vector2.zero,Vector2.one*243),_pulseTexture??CreateRingTexture(),tint);
            var stick=pad.gameObject.AddComponent<RoyaleStick>();
            stick.Handle=Rect("Mando",pad,Vector2.zero,Vector2.one*82);
            Surface(stick.Handle,tint);
            Label("Gesto",pad,title,new Vector2(0,-99),new Vector2(202,43),23,Cream,true);
            return stick;
        }

        private RectTransform Gauge(Transform parent,string title,Vector2 at,float w,float h,Color color)
        {
            var track=Rect(title,parent,at,new Vector2(w,h));
            Surface(track,new Color32(6,19,36,234));
            var fill=Rect("Valor",track,Vector2.left*w*.5f,new Vector2(w,h));
            fill.pivot=new Vector2(0,.5f);
            Surface(fill,color);
            return fill;
        }

        private void CreateCupArena()
        {
            _cupPanel=Rect("Castillos del cielo",_stage.parent,Vector2.zero,new Vector2(1920,1080));
            Surface(_cupPanel,FlightInk).raycastTarget=true;
            _view=Rect("Ventana al reino",_cupPanel,Vector2.zero,_stage.sizeDelta).gameObject.AddComponent<RawImage>();
            _look=_view.gameObject.AddComponent<SkyLook>();
            _sky=_cupPanel.gameObject.AddComponent<SkyWorld>();
            _cupHud=Rect("Vuelo",_cupPanel,Vector2.zero,_stage.sizeDelta);
            var top=_topBar=HubCard("Marcador",_cupHud,Vector2.zero,new Vector2(631,88),HubCoal,HubAmber);
            _cupReadout=Label("Supervivientes",top,"",new Vector2(-65,0),new Vector2(475,62),32,Cream,true);
            MakeButton("Pausa de la copa",top,new Vector2(245,0),new Vector2(122,69),DeepTeal,()=>PauseRoyale(true),out var pause);
            pause.text="Pausa";
            var mini=_miniMap=Rect("Radar",_cupHud,new Vector2(389,658),Vector2.one*228);
            mini.gameObject.AddComponent<RectMask2D>();
            AddArt(mini,FlightArt("Land"),new Color(.61f,.72f,.7f));
            CreateRiver(mini,228);
            _radarZone=Rect("Zona segura",mini,Vector2.zero,Vector2.one*800).gameObject.AddComponent<RoyaleBoundary>();
            _radarZone.Radar=true;
            _radarZone.raycastTarget=false;
            for(int i=0;i<16;i++)
            {
                var dot=Rect("Posición",mini,Vector2.zero,Vector2.one*(i==0?17:10));
                Surface(dot,i==0?Color.white:new Color32(255,55,29,255));
                if(i==0)
                {
                    var compass=Label("Rumbo",dot,"▲",new Vector2(0,17),new Vector2(32,32),26,Color.white,true);
                    AddLabelOutline(compass,FlightInk,2);
                }
                _dots[i]=dot;
                if(i==0) continue;
                var mark=Rect("Marcador rival",_cupHud,Vector2.zero,new Vector2(145,44));
                _markers[i]=mark;
                _lifeBars[i]=Gauge(mark,"Vida",Vector2.down*18,104,8,Peach);
                var bot=Label("Rival",mark,"BOT",Vector2.zero,new Vector2(118,30),22,Cream,true);
                AddLabelOutline(bot,FlightInk,2);
            }
            _radarPin=_dots[0];
            _radarPin.SetAsLastSibling();
            var bar=_heroBar=HubCard("Estado del mago",_cupHud,Vector2.zero,new Vector2(582,108),HubCoal,HubAmber);
            _cupLife=Label("Estado",bar,"",new Vector2(0,28),new Vector2(552,40),26,Cream,true);
            _cupHealth=Gauge(bar,"Salud",new Vector2(0,-2),522,14,new Color32(65,222,157,255));
            _cupShield=Gauge(bar,"Escudo",new Vector2(0,-20),522,9,NovvinAzure);
            _cupXp=Gauge(bar,"Runas",new Vector2(0,-35),522,7,FlightSun);
            _region=Label("Zona",_cupHud,"",new Vector2(-162,574),new Vector2(300,67),29,Cream,true);
            AddLabelOutline(_region,FlightInk,3);
            _cupNotice=Label("Avisos",_cupHud,"",new Vector2(0,486),new Vector2(680,69),31,FlightSun,true);
            AddLabelOutline(_cupNotice,FlightInk,3);
            _walkStick=CreateStick("MOVER",new Vector2(-346,-729),NovvinAqua);
            _castStick=CreateStick("MAGIA",new Vector2(346,-729),FlightSun);
            _talentKey=(RectTransform)MakeButton("Talento de la copa",_cupHud,Vector2.zero,new Vector2(208,86),Clay,()=>_castSpecial=true,out _cupSkill).transform;
            _jumpKey=(RectTransform)MakeButton("Saltar en la copa",_cupHud,Vector2.zero,new Vector2(152,86),DeepTeal,()=>_cup?.Jump(),out _jumpLabel).transform;
            _poseKey=(RectTransform)MakeButton("Gesto",_cupHud,Vector2.zero,new Vector2(161,86),DeepTeal,()=>_sky.Salute(),out var gesture).transform;
            gesture.text=Application.isMobilePlatform?"Saludar":"G   Saludar";
            gesture.fontSize=gesture.resizeTextMaxSize=26;
            _jumpLabel.fontSize=_jumpLabel.resizeTextMaxSize=29;
            _cupSkill.fontSize=_cupSkill.resizeTextMaxSize=32;
            _focusLabel=Label("Foco equipado",_cupHud,"",new Vector2(0,-625),new Vector2(270,61),31,FlightSun,true);
            AddLabelOutline(_focusLabel,FlightInk,3);
            var reticle=Label("Mira",_cupHud,"+",new Vector2(-37,32),new Vector2(67,67),39,Cream,true);
            AddLabelOutline(reticle,FlightInk,2);
            _cupPause=CupDialog("Pausa de vuelo","Partida en pausa","Continuar",()=>PauseRoyale(false),out _,out var tip);
            tip.text="Arrastra para girar. WASD mueve, F apunta y dispara, Espacio salta, E activa el talento y G saluda.";
            _cupEnd=CupDialog("Fin de la copa","","Otra partida",()=>{ LeaveLandscape(); _cupPanel.gameObject.SetActive(false); OpenRoyale(); },out _cupFinish,out _cupStats);
        }

        private RectTransform CupDialog(string id,string header,string action,UnityEngine.Events.UnityAction accept,out Text title,out Text detail)
        {
            var panel=Rect(id,_cupPanel,Vector2.zero,new Vector2(4200,1080));
            AddPortraitShade(panel,new Color(.03f,.09f,.16f,.77f));
            var body=HubCard("Bitácora",panel,Vector2.zero,new Vector2(928,724),HubCoal,HubAmber);
            FlightIcon(body,0,new Vector2(0,233),216);
            title=Label("Resultado",body,header,new Vector2(0,82),new Vector2(833,111),77,FlightSun,true);
            detail=Label("Resumen",body,"",new Vector2(0,-52),new Vector2(824,148),33,Cream);
            MakeButton(id+" aceptar",body,new Vector2(0,-190),new Vector2(752,99),Saffron,accept,out var play);
            play.text=action;
            MakeButton(id+" salir",body,new Vector2(0,-300),new Vector2(752,84),DeepTeal,CloseRoyale,out var exit);
            exit.text="Volver a cubierta";
            panel.gameObject.SetActive(false);
            return panel;
        }

        private void StartRoyale(int role)
        {
            if (!_cupPicker.gameObject.activeSelf) return;
            if (_cupPanel == null) CreateCupArena();
            _cupPicker.gameObject.SetActive(false);
            EnterLandscape();
            _cupPanel.gameObject.SetActive(true);
            _cupPanel.SetAsLastSibling();
            _cupPause.gameObject.SetActive(false);
            _cupEnd.gameObject.SetActive(false);
            _cupHud.gameObject.SetActive(true);
            _cup = new SkyRoyale(PreviewSeed ?? System.Environment.TickCount, role);
            _lastHealth = 100;
            _lastKills = _lastFound = 0;
            _lastLevel = 1;
            _castSpecial = false;
            _noticeUntilCup = 5;
            _cupNotice.text = "Busca un cofre y mantente dentro del círculo";
            _audioManager?.SetMusic(MusicTrack.Battle);
            _lastFocus=0;
            _sky.StartRound(_view,_cup);
            LayoutSky();
            DrawRoyale();
        }

        private void PauseRoyale(bool pause)
        {
            if (_cup==null || _cup.Finished || !_cupPanel.gameObject.activeSelf) return;
            _look.ResetInput();
            _cupPause.gameObject.SetActive(pause);
            _cupHud.gameObject.SetActive(!pause);
            _castSpecial=false;
        }

        private void CloseRoyale()
        {
            LeaveLandscape();
            if (_cupPanel!=null) _cupPanel.gameObject.SetActive(false);
            _cupPicker.gameObject.SetActive(false);
            _cup=null;
            ShowHome();
            RefreshHud();
        }

        private void TickRoyale()
        {
            PumpNovvinAuth();
            if (_cupPicker.gameObject.activeSelf)
            {
                if (_gallery != null && _gallery.gameObject.activeSelf)
                {
                    var actor = _actors[_actorIndex];
                    PreviewActor(_gallerySprite, actor.id, _actorStage, Time.unscaledTime, actor.walkMs);
                    if (Input.GetKeyDown(KeyCode.Escape)) _gallery.gameObject.SetActive(false);
                    return;
                }
                for(int i=0;i<_magePreview.Length;i++)
                    if (!PreviewActor(_magePreview[i], MageIds[i], 0, Time.unscaledTime + i))
                        MageCel(_magePreview[i], i, (int)(Time.unscaledTime*7)+i);
                if (Input.GetKeyDown(KeyCode.Escape)) CloseRoyale();
                return;
            }
            LayoutSky();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_cup.Finished) CloseRoyale();
                else PauseRoyale(!_cupPause.gameObject.activeSelf);
                return;
            }
            if (_cup.Finished || _paused || _cupPause.gameObject.activeSelf) return;
            var dir=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            if (_walkStick.Held) dir=_walkStick.Direction;
            float h=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);
            float v=(Input.GetKey(KeyCode.DownArrow)?1:0)-(Input.GetKey(KeyCode.UpArrow)?1:0);
            Vector2 drag=_look.Consume();
            _sky.Orbit(drag.x+Time.deltaTime*(120*h+110*_castStick.Direction.x),
                      -drag.y+Time.deltaTime*(55*v-50*_castStick.Direction.y));
            var front=_sky.Forward;
            dir=front*dir.y+new Vector2(front.y,-front.x)*dir.x;
            bool auto=Input.GetKey(KeyCode.F) || (_castStick.Held && _castStick.Direction.sqrMagnitude<.12f);
            bool fire=auto || _castStick.Held || _look.Firing;
            if(Input.GetKeyDown(KeyCode.Space)) _cup.Jump();
            if(Input.GetKeyDown(KeyCode.G)) _sky.Salute();
            AdvanceCup(Time.deltaTime,dir,auto?Vector2.zero:front,fire,_castSpecial||Input.GetKeyDown(KeyCode.E));
            _castSpecial=false;
        }

        internal void AdvanceCup(float delta, Vector2 dir, Vector2 aim, bool fire, bool skill)
        {
            if (_cup==null || _cup.Finished || _cupPause.gameObject.activeSelf || !_cupPanel.gameObject.activeSelf) return;
            var player=_cup.Fighters[0];
            float castBefore=player.AttackFlash, skillBefore=player.SkillCooldown;
            _cup.Tick(delta,dir,aim,fire,skill);
            if (player.AttackFlash>castBefore) _audioManager?.PlaySfx("sfx_fire_cast",.4f,.05f);
            if (player.SkillCooldown>skillBefore) _audioManager?.PlaySfx("sfx_pulse",.88f);
            if (player.Hp<_lastHealth) _audioManager?.PlaySfx("sfx_crystal_hit",.6f);
            _lastHealth=player.Hp;
            if (player.Collected>_lastFound || player.Level>_lastLevel || player.Kills>_lastKills)
            {
                _cupNotice.text=player.Focus!=_lastFocus?"Foco equipado   /   "+SkyRoyale.FocusName(player.Focus):player.Level>_lastLevel?$"¡Nivel {player.Level}!":
                    player.Kills>_lastKills?$"Rivales vencidos   {player.Kills}":"¡Botín recogido!";
                _noticeUntilCup=_cup.Elapsed+1.45f;
                _lastLevel=player.Level;
                _lastFocus=player.Focus;
                _lastFound=player.Collected;
                _lastKills=player.Kills;
                _audioManager?.PlaySfx("sfx_gift_open",.64f);
            }
            DrawRoyale();
            if (!_cup.Finished) return;
            var stats=_profile.journey;
            stats.cupGames++;
            if (_cup.Placement==1) stats.cupWins++;
            if (stats.cupRecord==0 || _cup.Placement<stats.cupRecord) stats.cupRecord=_cup.Placement;
            int day=UtcDay();
            if (day>stats.cupRewardDay) { stats.cupRewardDay=day; stats.cupRewards=0; }
            int gold=0;
            if (day==stats.cupRewardDay && stats.cupRewards<4 && (_cup.Elapsed>=25 || player.Kills>0))
            {
                stats.cupRewards++;
                gold=20+(16-_cup.Placement)*3+Mathf.Min(25,player.Kills*5);
                stats.experience+=5+(16-_cup.Placement);
                _economy.AddPermanentGold(gold);
            }
            SaveProfile();
            _cupHud.gameObject.SetActive(false);
            _cupEnd.gameObject.SetActive(true);
            _cupFinish.text=_cup.Placement==1?"¡CAMPEÓN DEL CIELO!":$"PUESTO   {_cup.Placement} / 16";
            _cupStats.text=$"Nivel {player.Level}   ·   {player.Kills} rivales   ·   {player.Collected} objetos\n"+
                (gold>0?$"+{gold} oro    ·    +{21-_cup.Placement} EXP":stats.cupRewards>=4?"Premios diarios completados":"Sobrevive 25 s o vence a un rival para ganar oro");
            _audioManager?.PlaySfx(_cup.Placement==1?"sfx_victory":"sfx_defeat",.8f);
        }

        private void DrawRoyale()
        {
            var hero=_cup.Fighters[0];
            _sky.Present();
            _focusLabel.text=SkyRoyale.FocusName(hero.Focus);
            _jumpLabel.text=hero.JumpCooldown>.01f?$"{hero.JumpCooldown:0.0} s":Application.isMobilePlatform?"Saltar":"Espacio";
            _region.text=SkyRoyale.Region(hero.Pos)+(hero.Feather>0?$"    /    Pluma   {Mathf.CeilToInt(hero.Feather)} s":SkyRoyale.InWater(hero.Pos)?"    /    Corriente lenta":"");
            const float radar=228/(SkyRoyale.MapHalf*2);
            _radarZone.rectTransform.anchoredPosition=_cup.Center*radar;
            _radarZone.Radius=_cup.Radius*radar;
            _radarPin.localRotation=Quaternion.Euler(0,0,-_sky.Yaw);
            _radarZone.SetVerticesDirty();
            for(int i=0;i<_dots.Length;i++)
            {
                var f=_cup.Fighters[i];
                _dots[i].gameObject.SetActive(f.Alive);
                _dots[i].anchoredPosition=f.Pos*radar;
                if(i==0) continue;
                Vector2 p=default;
                bool visible=f.Alive && _sky.Project(f.Pos,out p);
                _markers[i].gameObject.SetActive(visible);
                if(!visible) continue;
                _markers[i].anchoredPosition=p;
                _lifeBars[i].localScale=new Vector3(f.Hp/f.MaxHp,1,1);
            }
            _cupHealth.localScale=new Vector3(Mathf.Clamp01(hero.Hp/hero.MaxHp),1,1);
            _cupShield.localScale=new Vector3(hero.Shield/50f,1,1);
            _cupXp.localScale=new Vector3(hero.NextXp>0?(float)hero.Xp/hero.NextXp:1,1,1);
            int sec=Mathf.CeilToInt(_cup.TimeLeft);
            _cupReadout.text=$"{_cup.Remaining} en pie     /     {hero.Kills} bajas     /     {sec/60}:{sec%60:00}";
            _cupLife.text=$"{MagicNames[hero.Class]}  Nv. {hero.Level}    ·    Vida {Mathf.CeilToInt(Mathf.Max(0,hero.Hp))}    ·    Escudo {Mathf.CeilToInt(hero.Shield)}";
            _cupSkill.text=(Application.isMobilePlatform?"":"E   ")+MagicSkills[hero.Class]+(hero.SkillCooldown>0?$"  {Mathf.CeilToInt(hero.SkillCooldown)} s":"");
            if((_cup.Center-hero.Pos).magnitude>_cup.Radius)
            {
                _cupNotice.text="¡Vuelve al círculo del minimapa!";
                _noticeUntilCup=0;
            }
            else if (_cup.Elapsed>_noticeUntilCup) _cupNotice.text="";
        }
    }
}
