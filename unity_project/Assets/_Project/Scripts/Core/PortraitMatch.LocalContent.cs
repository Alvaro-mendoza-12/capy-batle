using System;
using System.Linq;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _wardrobe, _inventory, _petPark, _purchasePrompt;
        private Text _wardrobeBalance, _skinAction, _inventoryBody, _parkTitle, _confirmBody, _confirmAction;
        private Button _wardrobeButton, _pantryButton, _parkPrev, _parkNext, _confirmButton, _invStockTab, _invHistoryTab;
        private RawImage _skinPreview, _parkWaterfall;
        private Action _pendingConfirmation;
        private readonly RawImage[] _parkPortraits = new RawImage[4];
        private readonly Text[] _parkNames = new Text[4];
        private readonly Button[] _parkButtons = new Button[4];
        private string[] _parkRoster = Array.Empty<string>();
        private readonly float[] _parkTouchedAt = new float[4];
        private int _parkPage;
        private bool _inventoryHistory;
        private const string MoonSkin = "capi_archer_moon";

        private void CreateLocalContent()
        {
            CreateConfirmationPrompt();
            CreateWardrobe();
            CreateInventory();
            CreatePetPark();
            CreateGardenTrail();
            CreateDailyChallenge();
        }

        private void CreateConfirmationPrompt()
        {
            _purchasePrompt = HubPanel("Confirmación", out var page, 655);
            Label("Título", page, "Confirmar", new Vector2(-25, 222), new Vector2(793, 83), 55, Cream, true);
            AddClose("Cancelar acción del refugio", page, 427, 240,
                () => { _pendingConfirmation = null; _purchasePrompt.gameObject.SetActive(false); });
            _confirmBody = Label("Coste y efecto", page, "", new Vector2(0, 41), new Vector2(841, 189), 41, Cream);
            _confirmButton = MakeButton("Confirmar acción del refugio", page, new Vector2(0, -190), new Vector2(735, 103), Saffron,
                () =>
                {
                    Action confirm = _pendingConfirmation;
                    _pendingConfirmation = null;
                    _purchasePrompt.gameObject.SetActive(false);
                    confirm?.Invoke();
                }, out _confirmAction);
        }

        private void OpenConfirmation(string title, string description, bool available, Action confirm)
        {
            _pendingConfirmation = confirm;
            _confirmBody.text = description;
            _confirmAction.text = available ? title : "Requisitos insuficientes";
            _confirmButton.interactable = available;
            _purchasePrompt.SetAsLastSibling();
            _purchasePrompt.gameObject.SetActive(true);
        }

        private void ConfirmPetTraining(int attribute)
        {
            var unit = _catalog[_petCardId];
            var progress = PlayerProgression.Find(_profile, _petCardId);
            int level = JourneyRules.AttributeRank(progress, attribute);
            int cost = JourneyRules.FeedCost(level);
            string gain = attribute switch
            {
                0 => $"+{level * 5}% → +{(level + 1) * 5}% poder",
                1 => $"-{level * 4}% → -{(level + 1) * 4}% duración del aturdimiento",
                _ => $"{level} → {level + 1} golpes de aguante ante hondistas"
            };
            OpenConfirmation("Alimentar", $"{TrainingNames[attribute]} · {level} → {level + 1}\n{gain}\n{cost} frutas · Tienes {_profile.journey.food}",
                IsUnitUnlocked(unit) && level < JourneyRules.AttributeLimit && _profile.journey.food >= cost,
                () => FeedPet(attribute));
        }

        private void OpenPetEvolution()
        {
            string id = _petCardId;
            var unit = _catalog[id];
            int stage = PlayerProgression.EvolutionStage(_profile, id);
            if (stage >= PlayerProgression.MaxEvolutionStage)
            {
                OpenConfirmation("", "Esta mascota ya está en su etapa máxima.", false, null);
                return;
            }
            int bonus = Mathf.RoundToInt((PlayerProgression.EvolutionPowerMultiplier(stage + 1) - 1) * 100);
            string requirements = $"{EvolutionStageTitle(id, stage + 1)}\n+{bonus}% de poder frente a la forma base\nNv. {PlayerProgression.EvolutionRequiredLevel(stage)} · {PlayerProgression.EvolutionGoldCost(stage):N0} oro · {PlayerProgression.EvolutionFragmentCost(stage)} frag. · {PlayerProgression.EvolutionEssenceCost(stage)} esencias";
            if (id == "fenec") requirements += $"\n{_profile.journey.fennecWins}/{PlayerProgression.FennecRequiredWins(stage)} victorias";
            OpenConfirmation("Evolucionar", requirements, IsUnitUnlocked(unit) && PlayerProgression.CanEvolve(_profile, id), () =>
            {
                if (!PlayerProgression.TryEvolve(_profile, id)) return;
                _economy.permanentGold = _profile.gold;
                GrantSeasonXp(60);
                LocalContentRules.Record(_profile.localContent, $"{ShortHeroName(id)} evolucionó · Etapa {stage + 2}");
                SaveProfile();
                RefreshPetCard();
                RefreshJourneyProfile();
                RefreshHud();
                PlayCue(2);
            });
        }

        private void CreateWardrobe()
        {
            _wardrobe = HubPanel("Vestidor de combate", out var page, 1310);
            AddClose("Cerrar vestidor", page, 427, 568, () => _wardrobe.gameObject.SetActive(false));
            var wTitle = Label("Título", page, "Vestidor de combate", new Vector2(-35, 566), new Vector2(816, 97), 59, GoldStar, true);
            AddLabelOutline(wTitle, PlumInk, 3);
            var scenic = ScenePreview(page, StoryImage("Refuge"), new Vector2(0, 153), new Vector2(894, 590));
            scenic.color = new Color(.64f, .76f, .80f);
            _skinPreview = AddArt(Rect("Vista de la skin", page, new Vector2(0, 119), Vector2.one * 456), null, Color.white);
            var wName = Label("Nombre", page, "Arquero de la luna", new Vector2(0, -208), new Vector2(855, 90), 48, GoldStar, true);
            AddLabelOutline(wName, PlumInk, 2);
            _wardrobeBalance = Label("Precio", page, "", new Vector2(0, -316), new Vector2(845, 109), 34, Parchment);
            _wardrobeButton = MakeButton("Acción de skin lunar", page, new Vector2(0, -466), new Vector2(786, 111),
                Saffron, WardrobeAction, out _skinAction);
            MakeButton("Abrir vestidor del mercado", _offersGroup, new Vector2(0, -448), new Vector2(904, 102), Moss,
                OpenWardrobe, out var shop);
            shop.text = "Vestidor · Skins de combate";
        }

        private void OpenWardrobe()
        {
            RefreshWardrobe();
            _wardrobe.SetAsLastSibling();
            _wardrobe.gameObject.SetActive(true);
        }

        private void RefreshWardrobe()
        {
            var items = _profile.localContent;
            bool asset = _stripLib.Get(MoonSkin + "_attack") != null;
            _wardrobeBalance.text = items.ownsMoonArcher
                ? $"{(items.equipsMoonArcher ? "Equipada" : "En inventario")} · Cosmética para el Arquero"
                : $"{LocalContentRules.MoonArcherPrice} gemas · Tu saldo {_economy.gems:N0}\nCapa lunar con animación propia";
            _skinAction.text = !asset ? "Aspecto no disponible" : !items.ownsMoonArcher ? "Ver compra"
                : items.equipsMoonArcher ? "Volver al aspecto clásico" : "Equipar";
            _wardrobeButton.interactable = asset;
        }

        private void WardrobeAction()
        {
            if (_profile.localContent.ownsMoonArcher)
            {
                LocalContentRules.EquipMoonArcher(_profile.localContent);
                SaveProfile();
                RefreshWardrobe();
                return;
            }
            int price = LocalContentRules.MoonArcherPrice;
            OpenConfirmation("Comprar aspecto", $"Arquero de la luna · {price} gemas\nTe quedarán {Mathf.Max(0, _economy.gems - price)} gemas",
                _economy.gems >= price, () =>
                {
                    _profile.gems = _economy.gems;
                    if (!LocalContentRules.PurchaseMoonArcher(_profile)) return;
                    _economy.gems = _profile.gems;
                    SaveProfile();
                    RefreshWardrobe();
                    RefreshMarket();
                    RefreshHud();
                    PlayCue(2);
                });
        }

        private void ApplyOwnedCombatSkin(UnitView slot)
        {
            if (slot.Unit?.unitId != "capi_archer" || !_profile.localContent.equipsMoonArcher) return;
            // Evolution chooses the stats. The selected cosmetic replaces only the art.
            var attack = _stripLib.Get(MoonSkin + "_attack");
            if (attack == null) return;
            slot.AttackStrip = attack;
            slot.IdleStrip = _stripLib.Get(MoonSkin + "_idle");
            FrameStripLibrary.ApplyFrame(slot.Art, slot.IdleStrip ?? attack, 0);
        }

        private void CreateInventory()
        {
            _inventory = HubPanel("Inventario del refugio", out var page, 1320);
            AddClose("Cerrar inventario", page, 425, 570, () => _inventory.gameObject.SetActive(false));
            var iTitle = Label("Título", page, "Inventario del refugio", new Vector2(-39, 567), new Vector2(815, 96), 58, GoldStar, true);
            AddLabelOutline(iTitle, PlumInk, 3);
            _invStockTab = MakeButton("Inventario suministros", page, new Vector2(-228, 425), new Vector2(442, 90), Moss,
                () => { _inventoryHistory = false; RefreshInventory(); }, out var stock);
            stock.text = "Suministros";
            _invHistoryTab = MakeButton("Inventario historial", page, new Vector2(228, 425), new Vector2(442, 90), DeepTeal,
                () => { _inventoryHistory = true; RefreshInventory(); }, out var history);
            history.text = "Historial";
            var list = HubCard("Contenido", page, new Vector2(0, 5), new Vector2(899, 654), HubSlate, HubAccent);
            _inventoryBody = Label("Estado", list, "", Vector2.zero, new Vector2(807, 585), 40, Parchment);
            _inventoryBody.alignment = TextAnchor.UpperLeft;
            _pantryButton = MakeButton("Abrir cofre de inventario", page, new Vector2(0, -405), new Vector2(796, 104), Saffron,
                () =>
                {
                    if (!LocalContentRules.OpenPantryChest(_profile)) return;
                    SaveProfile();
                    RefreshInventory();
                    RefreshHud();
                    PlayCue(2);
                }, out var pantry);
            pantry.text = "Abrir cofre del huerto";
            MakeButton("Vestidor desde inventario", page, new Vector2(0, -528), new Vector2(796, 86), Moss,
                OpenWardrobe, out var wardrobe);
            wardrobe.text = "Ir al vestidor";
            MakeButton("Inventario desde perfil", _ownerProfile, new Vector2(234, -760), new Vector2(445, 82), Saffron,
                OpenInventory, out var profile);
            profile.text = "Inventario";
        }

        private void OpenInventory()
        {
            _inventoryHistory = false;
            RefreshInventory();
            _inventory.SetAsLastSibling();
            _inventory.gameObject.SetActive(true);
        }

        private void RefreshInventory()
        {
            var items = _profile.localContent;
            ApplyTabStyle(_invStockTab, !_inventoryHistory);
            ApplyTabStyle(_invHistoryTab, _inventoryHistory);
            bool hasChest = items.pantryChests > 0;
            _pantryButton.interactable = hasChest;
            ApplyButtonSkin(_pantryButton, hasChest ? "BtnGold" : "TabInactive",
                hasChest ? Color.white : new Color32(182, 184, 210, 220), darkText: hasChest);
            _inventoryBody.text = _inventoryHistory
                ? items.history.Count == 0 ? "Aún no hay movimientos." : string.Join("\n\n", items.history.Take(6))
                : $"MONEDAS\n{_economy.permanentGold:N0} oro  ·  {_economy.gems:N0} gemas\n\nENTRENAMIENTO\n{_profile.journey.food} frutas  ·  {_profile.evolutionEssence} esencias\n{_profile.units.Sum(unit => (long)unit.fragments)} fragmentos en cartas\n\nPREMIOS\n{_profile.journey.tickets} semillas  ·  {items.pantryChests} cofres\n\nVESTIDOR\n{(items.ownsMoonArcher ? "Arquero de la luna disponible" : "Aspecto lunar por desbloquear")}";
        }

        private void CreatePetPark()
        {
            _petPark = HubPanel("Jardín de mascotas", out var page, 1580);
            AddClose("Cerrar jardín", page, 428, 697, () => _petPark.gameObject.SetActive(false));
            _parkTitle = Label("Título", page, "", new Vector2(-31, 691), new Vector2(841, 96), 54, GoldStar, true);
            AddLabelOutline(_parkTitle, PlumInk, 3);
            var scene = ScenePreview(page, StoryImage("PetPark") ?? StoryImage("JourneyMap"), new Vector2(0, 92), new Vector2(940, 1040));
            scene.color = new Color(.88f, .94f, .88f, 1);
            _parkWaterfall = AddArt(Rect("Cascada cuadro a cuadro", page, new Vector2(49, 131), new Vector2(83, 96)),
                StoryImage(HouseArt + "Water"), new Color(.78f, .95f, 1f, .74f));
            DrawCel(_parkWaterfall, 0);
            for (int i = 0; i < _parkButtons.Length; i++)
            {
                int index = i;
                Vector2 at = new Vector2((i % 2 * 2 - 1) * 210, 292 - i / 2 * 442);
                var artParent = Rect("Área de mascota " + i, page, at, new Vector2(375, 389));
                _parkPortraits[i] = AddArt(Rect("Animal", artParent, new Vector2(0, 23), Vector2.one * 260), null, Color.white);
                _parkPortraits[i].raycastTarget = true;
                _parkPortraits[i].gameObject.AddComponent<LobbyActorTap>().OnTapped =
                    () => { _parkTouchedAt[index] = Time.unscaledTime; PlayCue(0); };
                _parkButtons[i] = MakeButton("Ver mascota del jardín " + i, artParent, new Vector2(0, -127),
                    new Vector2(335, 88), DeepTeal, () =>
                    {
                        int pick = _parkPage * 4 + index;
                        if (pick < _parkRoster.Length) OpenPetCard(_parkRoster[pick]);
                    }, out _parkNames[i]);
            }
            _parkPrev = MakeButton("Jardín página anterior", page, new Vector2(-225, -634), new Vector2(408, 98),
                Moss, () => SetParkPage(_parkPage - 1), out var previous);
            previous.text = "Anterior";
            _parkNext = MakeButton("Jardín página siguiente", page, new Vector2(225, -634), new Vector2(408, 98),
                Moss, () => SetParkPage(_parkPage + 1), out var next);
            next.text = "Siguiente";
            MakeButton("Historia desde jardín", page, new Vector2(-292, -502), new Vector2(262, 90), DeepTeal,
                OpenRoomStory, out var history);
            history.text = "Historia";
            MakeButton("Jugar paseo de huellas", page, new Vector2(0, -502), new Vector2(276, 90), Saffron,
                OpenGardenTrail, out var trail);
            trail.text = "Paseo";
            MakeButton("Juegos desde jardín", page, new Vector2(292, -502), new Vector2(262, 90), Moss,
                () => OpenOrchardArcade(false), out var games);
            games.text = "Minijuegos";

            MakeButton("Jardín desde perfil", _ownerProfile, new Vector2(-234, -760), new Vector2(445, 82),
                Moss, OpenPetPark, out var go);
            go.text = "Jardín de mascotas";
        }

        private void OpenPetPark()
        {
            _parkRoster = _catalogOrder.OrderByDescending(IsUnitUnlocked).Select(unit => unit.unit_id).ToArray();
            SetParkPage(0);
            _petPark.SetAsLastSibling();
            _petPark.gameObject.SetActive(true);
        }

        private void SetParkPage(int page)
        {
            _parkPage = Mathf.Clamp(page, 0, Mathf.Max(0, (_parkRoster.Length - 1) / 4));
            _parkPrev.interactable = _parkPage > 0;
            _parkNext.interactable = (_parkPage + 1) * 4 < _parkRoster.Length;
            _parkTitle.text = $"Jardín · {_parkPage + 1}/{Mathf.Max(1, (_parkRoster.Length + 3) / 4)}";
            for (int i = 0; i < _parkButtons.Length; i++)
            {
                int pick = _parkPage * 4 + i;
                bool display = pick < _parkRoster.Length;
                _parkTouchedAt[i] = -100f;
                _parkPortraits[i].transform.parent.gameObject.SetActive(display);
                if (!display) continue;
                string id = _parkRoster[pick];
                bool owned = IsUnitUnlocked(_catalog[id]);
                _parkPortraits[i].texture = HeroPortrait(id);
                _parkPortraits[i].uvRect = WholeImage;
                _parkPortraits[i].color = owned ? Color.white : new Color(.46f, .52f, .50f, .79f);
                _parkNames[i].text = owned ? ShortHeroName(id) : "Descubrir · " + ShortHeroName(id);
            }
        }

        private void AnimateLocalContent(float now)
        {
            AnimateGardenTrail(now);
            if (_wardrobe.gameObject.activeInHierarchy)
                FrameStripLibrary.ApplyLoop(_skinPreview, _stripLib.Get(MoonSkin + "_attack"), now, 4.5f);
            if (!_petPark.gameObject.activeInHierarchy) return;
            DrawCel(_parkWaterfall, (int)(now * 14f));
            for (int i = 0; i < _parkButtons.Length && _parkPage * 4 + i < _parkRoster.Length; i++)
            {
                string id = _parkRoster[_parkPage * 4 + i];
                if (!IsUnitUnlocked(_catalog[id])) continue;
                int stage = PlayerProgression.EvolutionStage(_profile, id);
                var strip = id == "capi_archer" && _profile.localContent.equipsMoonArcher
                    ? _stripLib.Get(MoonSkin + "_attack")
                    : TryGetEvolutionStrip(id, stage) ?? _stripLib.Get(id + "_attack");
                float touched = now - _parkTouchedAt[i];
                if (touched < 1f) FrameStripLibrary.ApplyNormalized(_parkPortraits[i], strip, touched);
                else if (Mathf.Repeat(now + i * 1.4f, 6f) < .78f)
                    FrameStripLibrary.ApplyLoop(_parkPortraits[i], strip, Mathf.Repeat(now + i * 1.4f, 6f), 5f);
                else FrameStripLibrary.ApplyFrame(_parkPortraits[i], strip, 0);
            }
        }

        private bool BackFromLocalContent()
        {
            if (_purchasePrompt.gameObject.activeSelf) { _pendingConfirmation = null; _purchasePrompt.gameObject.SetActive(false); }
            else if (_journeyPet.gameObject.activeSelf) _journeyPet.gameObject.SetActive(false);
            else if (_wardrobe.gameObject.activeSelf) _wardrobe.gameObject.SetActive(false);
            else if (_inventory.gameObject.activeSelf) _inventory.gameObject.SetActive(false);
            else if (_gardenTrail.gameObject.activeSelf) CloseGardenTrail();
            else if (_petPark.gameObject.activeSelf && _journeyArcade.gameObject.activeSelf) return false;
            else if (_petPark.gameObject.activeSelf && _roomStory.gameObject.activeSelf) _roomStory.gameObject.SetActive(false);
            else if (_petPark.gameObject.activeSelf) _petPark.gameObject.SetActive(false);
            else if (_dailyChallengePanel.gameObject.activeSelf) _dailyChallengePanel.gameObject.SetActive(false);
            else return false;
            return true;
        }

        private void CloseLocalOverlays()
        {
            _pendingConfirmation = null;
            _purchasePrompt.gameObject.SetActive(false);
            _wardrobe.gameObject.SetActive(false);
            _inventory.gameObject.SetActive(false);
            _petPark.gameObject.SetActive(false);
            CloseGardenTrail();
            _dailyChallengePanel.gameObject.SetActive(false);
        }
    }
}
