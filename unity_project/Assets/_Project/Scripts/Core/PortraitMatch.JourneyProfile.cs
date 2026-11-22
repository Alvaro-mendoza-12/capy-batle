using System.Collections.Generic;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _journeyProfile, _ownerProfile, _visitorProfile, _profileList, _journeyPet;
        private InputField _nickname, _visitCode;
        private Text _profileSummary, _profileSetting, _visitSummary, _petTitle, _petDetails;
        private Text _profileLevel, _profileAccountStatus, _profileXpLabel, _profileFeedback;
        private Text _profileRoute, _profileStars, _profileTrophies, _ownTabLabel, _visitTabLabel;
        private static readonly Color ProfileJade = new Color32(17, 48, 43, 255);
        private static readonly Color ProfileMint = new Color32(164, 231, 199, 255);
        private static readonly Color ProfilePaper = new Color32(255, 244, 214, 255);
        private const string VisitHint = "Pega un código para abrir la tarjeta compartida de otro guardián.";
        private RectTransform _profileXpFill;
        private PortraitArtwork _guestArt;
        private RawImage _guestLandscape, _petPortrait;
        private Button _ownTab, _visitTab, _adoptPet, _findFruit;
        private readonly Button[] _feedButtons = new Button[3];
        private readonly Text[] _feedLabels = new Text[3];
        private readonly List<(UnitCatalogEntry Unit, RectTransform Card, Text State)> _profilePets = new();
        private string _petCardId;
        private static readonly string[] TrainingNames = { "Ataque", "Defensa", "Vida" };

        private void CreateJourneyProfile()
        {
            _journeyProfile = FullHubPage("Mi perfil");
            AddHeaderRibbon(_journeyProfile, "Perfil de guardián", new Vector2(-34, 804), new Vector2(760, 124), 50);
            AddClose("Cerrar perfil", _journeyProfile, 453, 804, () => ShowHubPage(HubPage.Home));
            _ownTab = MakeProfileAction("Mi perfil de guardián", "Mi perfil", _journeyProfile,
                new Vector2(-238, 645), new Vector2(451, 90), false, () => ShowVisitorTab(false), out _ownTabLabel);
            _visitTab = MakeProfileAction("Visitar perfil", "Visitar", _journeyProfile,
                new Vector2(238, 645), new Vector2(451, 90), false, () => ShowVisitorTab(true), out _visitTabLabel);

            _ownerProfile = Rect("Mis mascotas", _journeyProfile, Vector2.zero, Vector2.zero);
            // Profile-only palette and geometry: no shared skin or gameplay changes.
            var jade = ProfileJade;
            var mint = ProfileMint;
            var paper = ProfilePaper;
            var banner = ProfileSurface("Registro de jugador", _ownerProfile, new Vector2(0, 410),
                new Vector2(932, 350), jade);
            ProfileSurface("Borde dorado", banner, new Vector2(0, 172), new Vector2(932, 6), GoldStar);
            ProfileText("Identidad", banner, "GUARDIÁN DE JUNCO", new Vector2(110, 145), new Vector2(620, 30), 25, mint, true);
            ProfileSurface("Marco del avatar", banner, new Vector2(-325, 37), new Vector2(222, 222), new Color32(44, 86, 68, 255));
            _profileAvatar = AddArt(Rect("Avatar de CAPY-BATTLE", banner, new Vector2(-325, 37), Vector2.one * 210),
                HeroPortrait(CapyPlayerIdentity.DefaultAvatar), Color.white);
            _profileAvatar.preserveAspect = true;
            MakeProfileAction("Abrir galería de avatares", "Avatares", banner, new Vector2(-325, -109),
                new Vector2(236, 70), false, OpenAvatarGallery, out _);
            _nickname = ProfileInput(banner, "Nombre del guardián", "Tu nombre de guardián", new Vector2(22, 91),
                new Vector2(420, 72), 22);
            _nickname.textComponent.fontSize = 32;
            _nickname.onEndEdit.AddListener(_ => SaveDisplayName());
            MakeProfileAction("Guardar nombre", "Guardar", banner, new Vector2(337, 91), new Vector2(170, 72),
                true, SaveDisplayName, out _);
            _profileLevel = ProfileText("Nivel de guardián", banner, "", new Vector2(110, 27), new Vector2(620, 45), 38, paper, true);
            _profileAccountStatus = ProfileText("Estado de cuenta", banner, "", new Vector2(110, -22), new Vector2(620, 36), 27, mint);
            _profileXpLabel = ProfileText("Experiencia", banner, "", new Vector2(110, -66), new Vector2(620, 34), 26, paper);
            var xpTrack = ProfileSurface("Carril de experiencia", banner, new Vector2(110, -103), new Vector2(610, 18),
                new Color32(61, 88, 76, 255));
            _profileXpFill = ProfileSurface("Avance de experiencia", xpTrack, Vector2.zero, Vector2.zero, mint);
            _profileXpFill.anchorMin = Vector2.zero;
            _profileXpFill.anchorMax = Vector2.one;
            _profileXpFill.offsetMin = _profileXpFill.offsetMax = Vector2.zero;
            _profileSummary = ProfileText("Recursos e identificador", banner, "", new Vector2(110, -145),
                new Vector2(620, 48), 21, paper);

            _profileRoute = ProfileStat("Ruta", -317, paper, jade);
            _profileStars = ProfileStat("Estrellas", 0, paper, jade);
            _profileTrophies = ProfileStat("Trofeos", 317, paper, jade);
            MakeProfileAction("Copiar mi perfil", "Copiar código", _ownerProfile, new Vector2(-310, 40), new Vector2(292, 88),
                true, CopyJourneyProfile, out _);
            var homeAction = MakeProfileAction("Cambiar destino de Inicio", "Cambiar Inicio", _ownerProfile,
                new Vector2(0, 40), new Vector2(292, 88), false, CycleProfileSetting, out var homeTitle);
            homeTitle.rectTransform.anchoredPosition = new Vector2(0, 15);
            homeTitle.rectTransform.sizeDelta = new Vector2(270, 34);
            _profileSetting = ProfileText("Destino actual", homeAction.transform, "", new Vector2(0, -19),
                new Vector2(270, 30), 23, ProfileMint);
            MakeProfileAction("Cuenta NOVVIN perfil", "Vincular NOVVIN", _ownerProfile,
                new Vector2(310, 40), new Vector2(292, 88), false, OpenAccountSettingsFromProfile, out _profileAccountBtnLabel);
            ProfileSurface("Fondo de confirmación", _ownerProfile, new Vector2(0, -38), new Vector2(932, 48), jade);
            _profileFeedback = ProfileText("Confirmación del perfil", _ownerProfile, "", new Vector2(0, -38),
                new Vector2(920, 42), 27, paper);
            var petsHdr = Label("Mascotas", _ownerProfile, "Mis mascotas", new Vector2(-225, -110), new Vector2(455, 76), 44, GoldStar, true);
            AddLabelOutline(petsHdr, PlumInk, 2);
            Label("Comida de entrenamiento", _ownerProfile, "Toca para entrenar", new Vector2(289, -110),
                new Vector2(361, 66), 29, NovvinAqua, true);
            _profileList = VerticalHubList(_ownerProfile, "Colección del perfil", new Vector2(0, -438),
                new Vector2(948, 530), ((_catalogOrder.Count + 2) / 3) * 222);
            foreach (var unit in _catalogOrder)
            {
                var pet = unit;
                var card = HubCard("Mascota " + unit.unit_id, _profileList, Vector2.zero, new Vector2(300, 207),
                    HubSlate, RarityColor(unit.rarity));
                card.anchorMin = card.anchorMax = new Vector2(.5f, 1);
                var art = AddArt(Rect("Mascota", card, new Vector2(0, 37), Vector2.one * 108), HeroPortrait(unit.unit_id), Color.white);
                art.preserveAspect = true;
                var petName = Label("Nombre", card, ShortHeroName(unit.unit_id), new Vector2(0, -36), new Vector2(274, 51), 29, Cream, true);
                AddLabelOutline(petName, PlumInk, 2);
                var state = Label("Estado", card, "", new Vector2(0, -78), new Vector2(276, 35), 24, NovvinAqua);
                var face = card.GetComponent<Image>();
                face.raycastTarget = true;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                card.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
                button.onClick.AddListener(() => OpenPetCard(pet.unit_id));
                _profilePets.Add((unit, card, state));
            }
            CreateVisitorProfile();
            CreatePetCard();
            CreateAvatarGallery();
        }

        private Button MakeProfileAction(string name, string caption, Transform parent, Vector2 center, Vector2 size,
            bool primary, UnityEngine.Events.UnityAction click, out Text captionLabel)
        {
            var frame = ProfileSurface(name, parent, center, size, primary ? ProfileMint : ProfileJade);
            var face = frame.GetComponent<Image>();
            face.raycastTarget = true;
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.ColorTint;
            var states = button.colors;
            states.normalColor = Color.white;
            states.highlightedColor = new Color32(242, 248, 244, 255);
            states.selectedColor = new Color32(222, 236, 228, 255);
            states.pressedColor = new Color32(198, 216, 205, 255);
            states.disabledColor = Color.white;
            states.fadeDuration = .07f;
            button.colors = states;
            frame.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
            ProfileSurface("Borde inferior", frame, new Vector2(0, -size.y * .5f + 3),
                new Vector2(size.x, 6), primary ? GoldStar : ProfileMint);
            captionLabel = Label("Texto", frame, caption, new Vector2(0, 3), size - new Vector2(22, 14),
                30, primary ? ProfileJade : ProfilePaper, true);
            captionLabel.resizeTextMinSize = 25;
            button.onClick.AddListener(() => { PlayCue(0); click(); });
            return button;
        }

        private static void SetProfileTab(Button tab, Text caption, bool active)
        {
            tab.interactable = !active;
            tab.targetGraphic.color = active ? ProfileMint : ProfileJade;
            caption.color = active ? ProfileJade : ProfilePaper;
        }

        private RectTransform ProfileSurface(string name, Transform parent, Vector2 center, Vector2 size, Color color)
        {
            var frame = Rect(name, parent, center, size);
            var face = frame.gameObject.AddComponent<Image>();
            face.color = color;
            face.raycastTarget = false;
            return frame;
        }

        private Text ProfileText(string name, Transform parent, string value, Vector2 center, Vector2 size,
            int fontSize, Color color, bool bold = false)
        {
            var text = Label(name, parent, value, center, size, fontSize, color, bold);
            text.resizeTextMinSize = fontSize;
            text.resizeTextMaxSize = fontSize;
            return text;
        }

        private Text ProfileStat(string caption, float x, Color paper, Color ink)
        {
            var tile = ProfileSurface("Estadística " + caption, _ownerProfile, new Vector2(x, 160), new Vector2(298, 102), paper);
            ProfileText("Categoría", tile, caption.ToUpperInvariant(), new Vector2(0, 26), new Vector2(274, 27), 23, ink, true);
            var value = Label("Valor", tile, "", new Vector2(0, -16), new Vector2(274, 48), 35, ink, true);
            value.resizeTextMinSize = 25;
            return value;
        }

        private InputField ProfileInput(Transform parent, string name, string hint, Vector2 center, Vector2 size, int max)
        {
            var frame = HubCard(name, parent, center, size, HubSlate, HubAccent);
            var text = Label("Texto", frame, "", Vector2.zero, size - new Vector2(39, 16), 38, Cream);
            text.alignment = TextAnchor.MiddleLeft;
            text.resizeTextForBestFit = false;
            var placeholder = Label("Marcador", frame, hint, Vector2.zero, size - new Vector2(39, 16), 34, HubAccent);
            placeholder.alignment = TextAnchor.MiddleLeft;
            var box = frame.gameObject.AddComponent<InputField>();
            box.targetGraphic = frame.GetComponent<Image>();
            box.targetGraphic.raycastTarget = true;
            box.textComponent = text;
            box.placeholder = placeholder;
            box.characterLimit = max;
            return box;
        }

        private string DisplayName => _profile.journey.displayName.Length > 0 ? _profile.journey.displayName : "Guardián de Junco";

        private void SaveDisplayName()
        {
            string value = JourneyRules.CleanName(_nickname.text);
            _profile.journey.displayName = value.Length >= 2 ? value : "";
            _nickname.SetTextWithoutNotify(_profile.journey.displayName);
            SaveProfile();
            RefreshLobbyIdentityChip();
            if (_profileFeedback != null)
                _profileFeedback.text = value.Length >= 2 ? "Nombre guardado" : "Nombre predeterminado · Escribe al menos 2 caracteres";
        }

        private void ShowVisitorTab(bool visitor)
        {
            _ownerProfile.gameObject.SetActive(!visitor);
            _visitorProfile.gameObject.SetActive(visitor);
            SetProfileTab(_ownTab, _ownTabLabel, !visitor);
            SetProfileTab(_visitTab, _visitTabLabel, visitor);
        }

        private void RefreshJourneyProfile()
        {
            var journey = _profile.journey;
            _nickname.SetTextWithoutNotify(journey.displayName);
            int guardianLevel = JourneyRules.GuardianLevel(journey.experience);
            long minimumXp = 40L * (guardianLevel - 1) * (guardianLevel - 1);
            long nextLevelXp = 40L * guardianLevel * guardianLevel;
            bool linked = _profile.identity?.IsNovvinLinked == true;
            bool offline = linked && string.Equals(_profile.identity.sessionState, "offline_grace", System.StringComparison.OrdinalIgnoreCase);
            _profileLevel.text = $"Guardián · Nivel {guardianLevel}";
            _profileAccountStatus.text = linked ? (offline ? "NOVVIN · Sin conexión" : "Cuenta NOVVIN vinculada") : "Invitado · Progreso local";
            _profileAccountStatus.color = linked && !offline ? new Color32(164, 231, 199, 255) : GoldStar;
            long earnedXp = journey.experience - minimumXp;
            long requiredXp = nextLevelXp - minimumXp;
            _profileXpLabel.text = $"{earnedXp:N0} / {requiredXp:N0} EXP";
            float progress = requiredXp > 0 ? Mathf.Clamp01((float)((double)earnedXp / requiredXp)) : 0f;
            _profileXpFill.anchorMax = new Vector2(progress, 1);
            string shortId = !string.IsNullOrEmpty(_profile.playerId) && _profile.playerId.Length > 11
                ? _profile.playerId.Substring(0, 11) + "…"
                : _profile.playerId;
            _profileSummary.text = $"{journey.food:N0} frutas · {journey.tickets:N0} semillas\nID {shortId}";
            _profileRoute.text = JourneyRules.StageName(_economy.currentChapter);
            _profileStars.text = JourneyRules.Stars(journey).ToString("N0");
            _profileTrophies.text = _profile.arenaTrophies.ToString("N0");
            _profileFeedback.text = "";
            _profileSetting.text = journey.openCabin ? "Cabaña" : RefugeNames[_refugeDestination];
            RefreshLobbyIdentityChip();

            _profilePets.Sort((a, b) =>
            {
                int owned = IsUnitUnlocked(b.Unit).CompareTo(IsUnitUnlocked(a.Unit));
                if (owned != 0) return owned;
                int stage = PlayerProgression.EvolutionStage(_profile, b.Unit.unit_id).CompareTo(PlayerProgression.EvolutionStage(_profile, a.Unit.unit_id));
                if (stage != 0) return stage;
                int levels = PlayerProgression.Level(_profile, b.Unit.unit_id).CompareTo(PlayerProgression.Level(_profile, a.Unit.unit_id));
                return levels != 0 ? levels : string.CompareOrdinal(a.Unit.unit_id, b.Unit.unit_id);
            });
            for (int i = 0; i < _profilePets.Count; i++)
            {
                var pet = _profilePets[i];
                int level = PlayerProgression.Level(_profile, pet.Unit.unit_id);
                int evolution = PlayerProgression.EvolutionStage(_profile, pet.Unit.unit_id);
                bool owned = IsUnitUnlocked(pet.Unit);
                pet.Card.anchoredPosition = new Vector2(-317 + i % 3 * 317, -107 - i / 3 * 222);
                pet.Card.GetComponent<Image>().color = owned ? Color.white : new Color32(142, 146, 178, 210);
                pet.State.text = !owned ? "Por descubrir" : evolution > 0 ? $"Nivel {level} · Evo. {evolution}" : $"Nivel {level}";
            }
        }

        private void CycleProfileSetting()
        {
            if (_profile.journey.openCabin)
            {
                _profile.journey.openCabin = false;
                SelectRefugeDestination(0);
                return;
            }
            if (_refugeDestination < RefugeNames.Length - 1)
            {
                SelectRefugeDestination(_refugeDestination + 1);
                return;
            }
            _profile.journey.openCabin = true;
            SaveProfile();
            RefreshJourneyProfile();
        }

        private void CreateVisitorProfile()
        {
            _visitorProfile = Rect("Visitante", _journeyProfile, Vector2.zero, Vector2.zero);
            _visitCode = ProfileInput(_visitorProfile, "Código de perfil", "Código JUNCO", new Vector2(-196, 491),
                new Vector2(534, 93), 1024);
            MakeProfileAction("Pegar código de visita", "Pegar", _visitorProfile, new Vector2(167, 491),
                new Vector2(164, 93), false, PasteVisitorCode, out _);
            MakeProfileAction("Abrir visita", "Ver tarjeta", _visitorProfile, new Vector2(365, 491),
                new Vector2(192, 93), true, OpenVisitorCard, out _);
            var card = HubCard("Tarjeta de visitante", _visitorProfile, new Vector2(0, -145), new Vector2(931, 1113), HubSlate, HubAccent);
            _guestLandscape = AddArt(Rect("Paisaje compartido", card, new Vector2(0, 174), new Vector2(881, 650)),
                StoryImage("Refuge"), Color.white);
            _guestArt = AddArt(Rect("Mascota destacada", card, new Vector2(0, -46), Vector2.one * 276), HeroPortrait("mascot"), Color.white);
            _guestArt.preserveAspect = true;
            _visitSummary = Label("Progreso compartido", card, VisitHint,
                new Vector2(0, -325), new Vector2(844, 295), 47, Cream, true);
            SetVisitorArtwork(false);
            _visitCode.onValueChanged.AddListener(_ => ShowVisitorHint(VisitHint));
            _visitorProfile.gameObject.SetActive(false);
        }

        private void CopyJourneyProfile()
        {
            SaveDisplayName();
            var strongest = _profilePets.Find(entry => IsUnitUnlocked(entry.Unit)).Unit;
            var journey = _profile.journey;
            GUIUtility.systemCopyBuffer = JourneyRules.Share(new VisitorCard
            {
                name = DisplayName,
                pet = strongest?.unit_id ?? "mascot",
                level = JourneyRules.GuardianLevel(journey.experience),
                stage = _economy.currentChapter,
                stars = JourneyRules.Stars(journey),
                trophies = _profile.arenaTrophies,
                setting = journey.openCabin ? 3 : _refugeDestination
            });
            _profileFeedback.text = "Código copiado · Comparte tu tarjeta de progreso";
        }

        private void SetVisitorArtwork(bool visible)
        {
            _guestLandscape.gameObject.SetActive(visible && _guestLandscape.texture != null);
            _guestArt.gameObject.SetActive(visible && _guestArt.texture != null);
        }

        private void ShowVisitorHint(string message)
        {
            SetVisitorArtwork(false);
            _visitSummary.text = message;
            _visitSummary.rectTransform.anchoredPosition = Vector2.zero;
        }

        private void PasteVisitorCode()
        {
            string clipboard = GUIUtility.systemCopyBuffer?.Trim();
            if (!JourneyRules.TryVisit(clipboard, out _))
            {
                ShowVisitorHint("No hay un código JUNCO válido en el portapapeles.");
                return;
            }
            _visitCode.SetTextWithoutNotify(clipboard);
            ShowVisitorHint("Código pegado. Toca Ver tarjeta para abrirlo.");
        }

        private void OpenVisitorCard()
        {
            if (!JourneyRules.TryVisit(_visitCode.text, out var card))
            {
                ShowVisitorHint("No se pudo leer el código. Comprueba que empieza por JUNCO-.");
                return;
            }
            _guestLandscape.texture = StoryImage(card.setting == 3 ? "Lodge/Interior" : RefugeArt[card.setting]);
            if (_guestLandscape.texture != null)
            {
                float ratio = Mathf.Clamp01(650f / 881 * _guestLandscape.texture.width / _guestLandscape.texture.height);
                _guestLandscape.uvRect = new UnityEngine.Rect(0, .5f - ratio * .5f, 1f, ratio);
            }
            _guestArt.texture = HeroPortrait(_catalog.ContainsKey(card.pet ?? "") ? card.pet : "mascot");
            SetVisitorArtwork(true);
            _visitSummary.rectTransform.anchoredPosition = new Vector2(0, -325);
            _visitSummary.text = $"{card.name}\nGuardián nv. {card.level} · Ruta {JourneyRules.StageName(card.stage)}\n{card.stars} estrellas · {card.trophies} trofeos";
        }

        private void CreatePetCard()
        {
            _journeyPet = HubDestination("Ficha de mascota", out var card);
            _petTitle = Label("Nombre", card, "", new Vector2(-34, 622), new Vector2(844, 102), 58, Cream, true);
            AddClose("Cerrar ficha de mascota", card, 428, 622, () => _journeyPet.gameObject.SetActive(false));
            var portrait = HubCard("Ilustración del animal", card, new Vector2(0, 296), new Vector2(914, 482), HubSlate, HubAccent);
            _petPortrait = AddArt(Rect("Mascota animada", portrait, new Vector2(0, 11), Vector2.one * 419),
                null, Color.white);
            _petDetails = Label("Ataques y estado", card, "", new Vector2(0, -58), new Vector2(897, 196), 35, Cream);
            for (int a = 0; a < _feedButtons.Length; a++)
            {
                int attribute = a;
                _feedButtons[a] = MakeButton("Alimentar " + TrainingNames[a], card, new Vector2((a - 1) * 304, -261),
                    new Vector2(284, 155), Moss, () => ConfirmPetTraining(attribute), out _feedLabels[a]);
                _feedLabels[a].resizeTextMaxSize = 32;
            }
            _adoptPet = MakeButton("Adoptar con gemas", card, new Vector2(0, -452), new Vector2(852, 104), Saffron,
                AdoptPet, out _adoptLabel);
            _findFruit = MakeButton("Conseguir frutas desde ficha", card, new Vector2(0, -452), new Vector2(852, 104), Saffron,
                OpenHarvest, out var fruit);
            fruit.text = "Conseguir frutas · Cosecha";
            MakeButton("Ver evolución desde ficha", card, new Vector2(0, -584), new Vector2(852, 104), DeepTeal,
                OpenPetEvolution, out var evolve);
            evolve.text = "Ver evolución";
        }

        private Text _adoptLabel;

        private void OpenPetCard(string id)
        {
            _petCardId = id;
            _journeyPet.SetAsLastSibling();
            _journeyPet.gameObject.SetActive(true);
            RefreshPetCard();
        }

        private void RefreshPetCard()
        {
            UnitCatalogEntry pet = _catalog[_petCardId];
            UnitProgress record = PlayerProgression.Find(_profile, _petCardId);
            bool owned = IsUnitUnlocked(pet);
            _petTitle.text = pet.name;
            string power = pet.unit_id == "fenec" ? FennecPowerDescription(record?.evolutionStage ?? 0) : pet.special_mechanic;
            _petDetails.text = owned
                ? $"{power}\nNv. {record?.level ?? 1} · Evo. {record?.evolutionStage ?? 0} · {_profile.journey.food} frutas\nDefensa y Vida protegen ante hondistas"
                : $"{JourneyRules.DiscoveryHint(pet.unit_id)}\n{record?.fragments ?? 0}/{JourneyRules.AdoptionFragments} fragmentos para descubrir";
            for (int a = 0; a < _feedButtons.Length; a++)
            {
                int rank = JourneyRules.AttributeRank(record, a);
                int cost = JourneyRules.FeedCost(rank);
                _feedButtons[a].interactable = owned && rank < JourneyRules.AttributeLimit && cost <= _profile.journey.food;
                _feedButtons[a].gameObject.SetActive(owned);
                string effect = a switch { 0 => $"+{rank * 5}% poder", 1 => $"-{rank * 4}% aturd.", _ => $"{rank} golpes de aguante" };
                _feedLabels[a].text = $"{TrainingNames[a]} · {rank}\n{effect}\n{cost} frutas";
            }
            int gems = JourneyRules.AdoptionCost(pet);
            _adoptPet.gameObject.SetActive(!owned);
            _findFruit.gameObject.SetActive(owned);
            _adoptPet.interactable = !owned && _economy.gems >= gems;
            _adoptLabel.text = $"Adoptar · {gems} gemas";
        }

        private void AnimateJourneyPet(float now)
        {
            if (!_journeyPet.gameObject.activeSelf || string.IsNullOrEmpty(_petCardId)) return;
            int evolution = PlayerProgression.EvolutionStage(_profile, _petCardId);
            var strip = _petCardId == "capi_archer" && _profile.localContent.equipsMoonArcher
                ? _stripLib.Get(MoonSkin + "_attack")
                : TryGetEvolutionStrip(_petCardId, evolution) ?? _stripLib.Get(_petCardId + "_attack");
            if (strip != null) Animation.FrameStripLibrary.ApplyLoop(_petPortrait, strip, now, 5.2f);
            else
            {
                _petPortrait.texture = HeroPortrait(_petCardId);
                _petPortrait.uvRect = WholeImage;
            }
        }

        private void FeedPet(int attribute)
        {
            if (!JourneyRules.TryFeed(_profile, _catalog[_petCardId], attribute)) return;
            LocalContentRules.Record(_profile.localContent, $"{ShortHeroName(_petCardId)} · Entrenaste {TrainingNames[attribute]}");
            SaveProfile();
            RefreshPetCard();
            RefreshJourneyProfile();
            PlayCue(2);
        }

        private void AdoptPet()
        {
            _profile.gems = _economy.gems;
            if (!JourneyRules.TryAdopt(_profile, _catalog[_petCardId])) return;
            _economy.gems = _profile.gems;
            SaveProfile();
            RefreshPetCard();
            RefreshJourneyProfile();
            RefreshHud();
            PlayCue(2);
        }
    }
}
