using System;
using CapyMergeDefense.Animation;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private static readonly Vector2 LodgeDoor = new Vector2(-103, 33);
        private const int FrostEventGold = 250;
        private RectTransform _lodge, _lodgeDoor, _lodgeFadeRoot;
        private RawImage _doorArt, _pandaArt;
        private CanvasGroup _lodgeFade;
        private Button _petPlay, _enterHouse;
        private Text _petStatus, _lodgeDailyLabel;
        private LivingCamper _lodgeVisitor;
        private Vector2 _visitStart;
        private float _visitAge, _pandaPlayedAt = -10, _noticeUntil;
        private bool _enteringLodge;

        private bool PandaUnlocked => _economy.currentChapter >= 2 || _profile.bestMergeRank >= 3;
        private bool DailyChestAvailable => _profile.lodgeChestDay < UtcDay();

        private void CreateLodgeDoor()
        {
            _lodgeDoor = Rect("Puerta de la casa", _home, LodgeDoor + new Vector2(0, 22), new Vector2(178, 224));
            _doorArt = AddArt(_lodgeDoor, null, Color.clear);
            var hit = _lodgeDoor.gameObject.AddComponent<Button>();
            var clickable = Rect("Zona de la puerta", _lodgeDoor, Vector2.zero, _lodgeDoor.sizeDelta);
            var area = clickable.gameObject.AddComponent<Image>();
            area.color = Color.clear;
            hit.targetGraphic = area;
            hit.transition = Selectable.Transition.None;
            hit.onClick.AddListener(BeginLodgeVisit);
            _enterHouse = MakeButton("Entrar a la casa", _home, new Vector2(-412,245), new Vector2(175,108), Moss,
                BeginLodgeVisit, out var label);
            DeckShortcut(label,"Cabaña",9);
            label.resizeTextMaxSize = 30;
        }

        private void CreateLodge()
        {
            _lodge = Rect("Casa de las termas", _stage, Vector2.zero, _stage.sizeDelta);
            var inside = FlightArt("Cabin");
            var interior = AddArt(_lodge, inside, inside != null ? Color.white : HubCoal);
            interior.raycastTarget = true;
            _portraitScenes.Add(interior);
            CreateRoomLife();
            var plaque = CedarCard("Nombre de la casa", _lodge, new Vector2(0, 813), new Vector2(905, 125));
            Label("Título", plaque, "Camarote de la tripulación", Vector2.zero, new Vector2(841, 94), 64, Cream, true);

            var actor = AddArt(Rect("Capi en casa", _lodge, new Vector2(-212, -80), Vector2.one * 331),
                HeroPortrait("mascot"), Color.white);
            actor.raycastTarget = true;
            var tap = actor.gameObject.AddComponent<LobbyActorTap>();
            tap.OnTapped = () => { _lodgeMascotPlayedAt = Time.unscaledTime; PlayCue(2); };
            _lodgeMascot = actor;
            ApplyEquippedSkinVisual();
            _pandaArt = AddArt(Rect("Panda rojo", _lodge, new Vector2(228, -81), Vector2.one * 317),
                StoryImage("Lodge/RedPanda"), Color.white);
            _pandaArt.raycastTarget = true;
            _pandaArt.gameObject.AddComponent<LobbyActorTap>().OnTapped = PlayWithPanda;

            CreateRoomControls();
            AddClose("Salir de la casa", _lodge, 456, 815, LeaveLodge);
            _lodge.gameObject.SetActive(false);

            _lodgeFadeRoot = Rect("Transición a la casa", _stage, Vector2.zero, _stage.sizeDelta);
            Surface(_lodgeFadeRoot, new Color32(22, 16, 29, 255)).raycastTarget = true;
            _lodgeFade = _lodgeFadeRoot.gameObject.AddComponent<CanvasGroup>();
            _lodgeFadeRoot.gameObject.SetActive(false);
        }

        private RawImage _lodgeMascot;
        private float _lodgeMascotPlayedAt = -10;

        private void BeginLodgeVisit()
        {
            if (_playing || _hubPage != HubPage.Home || _enteringLodge || _lodge.gameObject.activeSelf) return;
            _lodgeVisitor = _livingCampers.Find(camper => camper.Id == "mascot");
            if (_lodgeVisitor == null) return;
            _visitStart = _lodgeVisitor.Position;
            _visitAge = 0;
            _enteringLodge = true;
            _enterHouse.gameObject.SetActive(false);
            _beachPlayer.gameObject.SetActive(false);
            _lodgeFadeRoot.gameObject.SetActive(true);
            _lodgeFadeRoot.SetAsLastSibling();
            _lodgeFade.alpha = 0;
            _lodgeFade.blocksRaycasts = true;
            _audioManager?.PlaySfx("sfx_door_open", 0.9f, 0.04f);
            PlayCue(0);
        }

        internal void AnimateLodge(float delta, float now)
        {
            if (_enteringLodge)
            {
                _visitAge += Mathf.Min(.1f, delta);
                if (_visitAge < 2f)
                {
                    float step = _visitAge / 1.65f;
                    Vector2 foot = RefugeDoorStep;
                    var camper = _lodgeVisitor;
                    camper.Position = Vector2.Lerp(_visitStart, foot, step);
                    camper.Facing = foot.x > _visitStart.x ? 1 : -1;
                    camper.Image.rectTransform.anchoredPosition = camper.Position;
                    camper.Image.rectTransform.localScale = new Vector3(camper.Facing, 1, 1)
                        * Mathf.Lerp(1, .58f, step);
                    if (camper.WalkStrip != null)
                        FrameStripLibrary.ApplyLoop(camper.Image, camper.WalkStrip, _visitAge, 9);
                    camper.Shadow.rectTransform.anchoredPosition = camper.Position - Vector2.up * 76;
                    Texture2D door = StoryImage("Lodge/Door" + Mathf.Clamp((int)((_visitAge - .92f) * 6), 0, 3));
                    _doorArt.texture = door;
                    _doorArt.color = _refugeDestination == 0 && _visitAge > .92f && door != null ? Color.white : Color.clear;
                    var tint = Color.white;
                    tint.a = 1 - Mathf.InverseLerp(1.46f, 1.83f, _visitAge);
                    camper.Image.color = tint;
                    _lodgeFade.alpha = Mathf.InverseLerp(1.56f, 1.96f, _visitAge);
                }
                else
                {
                    if (!_lodge.gameObject.activeSelf)
                    {
                        _lodgeVisitor.Image.color = _refugeDestination == 2 ? Color.clear : Color.white;
                        _lodgeVisitor.Image.rectTransform.localScale = Vector3.one;
                        _lodgeVisitor.Position = _visitStart;
                        _doorArt.color = Color.clear;
                        _home.gameObject.SetActive(false);
                        _hubNav.gameObject.SetActive(false);
                        RefreshLodge();
                        _lodge.gameObject.SetActive(true);
                        _lodge.SetAsLastSibling();
                        _lodgeFadeRoot.SetAsLastSibling();
                        _audioManager?.SetMusic(Audio.MusicTrack.Lodge);
                        _audioManager?.SetAmbience(Audio.AmbienceTrack.Fireplace);
                    }
                    _lodgeFade.alpha = 1 - Mathf.InverseLerp(2f, 2.38f, _visitAge);
                    if (_visitAge >= 2.38f)
                    {
                        _enteringLodge = false;
                        _lodgeFadeRoot.gameObject.SetActive(false);
                    }
                }
            }

            if (!_lodge.gameObject.activeSelf) return;
            AnimateRoomLife(now);
            if (!AdvanceRoomPet(delta)) AnimateRoomMascot(now);
            AnimateRoomPanda(now);
        }

        private void AnimateRoomMascot(float now)
        {
            float mascotAge = now - _lodgeMascotPlayedAt;
            var strip = _stripLib.Get(mascotAge < 1f ? "mascot_play" : "mascot_sleep");
            if (strip != null) FrameStripLibrary.ApplyLoop(_lodgeMascot, strip, mascotAge < 1f ? mascotAge : now, mascotAge < 1f ? 5 : 2);
        }

        private void AnimateRoomPanda(float now)
        {
            if (!_pandaArt.gameObject.activeSelf || _pandaArt.texture == null) return;
            float age = now - _pandaPlayedAt;
            int frame = age < .68f ? 4 + Mathf.Min(3, (int)(age * 6)) : (int)(now * 2.5f) % 4;
            _pandaArt.uvRect = new UnityEngine.Rect(frame % 4 / 4f, frame < 4 ? .5f : 0, .25f, .5f);
        }

        private void PlayWithPanda()
        {
            if (!PandaUnlocked || !_lodge.gameObject.activeSelf) return;
            _pandaPlayedAt = Time.unscaledTime;
            _audioManager?.PlaySfx("sfx_panda_play", 0.95f, 0.08f);
        }

        private void RefreshLodge()
        {
            bool panda = PandaUnlocked && _pandaArt.texture != null;
            _pandaArt.gameObject.SetActive(panda);
            _petPlay.interactable = panda;
            _petStatus.text = panda ? "Toca el suelo para guiar a Capi. Toca al panda para jugar." : "Toca el suelo para guiar a Capi. El panda se desbloquea en el capítulo 2 o con una fusión de rango 3.";
            ApplyRoomLayout();
            _lodgeDailyLabel.text = DailyChestAvailable ? "Abrir regalo diario" : "Ver cofre";
        }

        private void LeaveLodge()
        {
            _lodge.gameObject.SetActive(false);
            _movePet = false;
            _enterHouse.gameObject.SetActive(true);
            ApplyRefugeDestination();
            _home.gameObject.SetActive(true);
            ShowHubPage(HubPage.Home);
            _audioManager?.SetMusic(Audio.MusicTrack.Refuge);
            _audioManager?.SetAmbience(Audio.AmbienceTrack.ForestStream);
        }

        private void ClaimDailyChest()
        {
            if (_playing || !DailyChestAvailable) return;
            _profile.lodgeChestDay = UtcDay();
            _economy.AddPermanentGold(_economy.DailyRefugeGold);
            _profile.journey.food += 5;
            _profile.journey.tickets++;
            SaveProfile();
            if (_chestPanel.gameObject.activeInHierarchy) RevealChest();
            else _audioManager?.PlaySfx("sfx_gift_open", 0.95f, 0.03f);
            RefreshHud();
            RefreshChest();
            if (_lodge.gameObject.activeSelf) RefreshLodge();
        }

        private void ShowHomeNotice(string text)
        {
            _homeNotice.text = text;
            _noticeUntil = Time.unscaledTime + 2.4f;
        }
    }
}

