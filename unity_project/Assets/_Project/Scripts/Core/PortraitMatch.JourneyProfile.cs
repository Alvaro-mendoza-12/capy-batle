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
        private RectTransform _profileFeedbackBar;
        private Text _profileRoute, _profileStars, _profileTrophies, _profileTower, _ownTabLabel, _visitTabLabel;
        private Image _profileAvatarRim;
        private Text _profileAvatarCrest, _profileRank, _collectionHeading, _petFilterLabel;
        private RawImage _profilePanorama;
        private bool _showOwnedPets;
        private static readonly Color ProfileIndigo = new Color32(28, 26, 62, 248);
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
            var mint = ProfileMint;
            var paper = ProfilePaper;
            var banner = HubCard("Registro de jugador", _ownerProfile, new Vector2(0, 410),
                new Vector2(932, 350), HubSlate, HubAmber);
            _profilePanorama = Postcard(banner, "Harbors", 1, 4, 0, Vector2.zero, new Vector2(893, 312), FlightWeather.Sky.Deck);
            Surface(Rect("Bitácora", banner, new Vector2(115, 0), new Vector2(654, 312)), new Color32(6, 24, 49, 251));
            _profileRank = ProfileText("Identidad", banner, "", new Vector2(115, 128), new Vector2(610, 40), 26, GoldStar, true);
            AddLabelOutline(_profileRank, PlumInk, 2);

            CreateStudioMedallion("Marco del avatar", banner, new Vector2(-325, 39), 206f, GoldStar,
                out _profileAvatarRim, out var avatarSlot, out _profileAvatarCrest, showCrest: true);
            var profileAvatarArt = AddArt(Rect("Avatar de CAPY-BATTLE", avatarSlot, Vector2.zero, avatarSlot.sizeDelta),
                HeroPortrait(CapyPlayerIdentity.DefaultAvatar), Color.white);
            profileAvatarArt.preserveAspect = true;
            _profileAvatar = profileAvatarArt;

            MakeProfileAction("Abrir galería de avatares", "Avatares", banner, new Vector2(-325, -104),
                new Vector2(236, 66), false, OpenAvatarGallery, out _);
            _nickname = ProfileInput(banner, "Nombre del guardián", "Tu nombre de guardián", new Vector2(22, 76),
                new Vector2(420, 64), 22);
            _nickname.textComponent.fontSize = 30;
            _nickname.onEndEdit.AddListener(_ => SaveDisplayName());
            MakeProfileAction("Guardar nombre", "Guardar", banner, new Vector2(337, 76), new Vector2(170, 64),
                true, SaveDisplayName, out _);

            _profileLevel = ProfileText("Nivel de guardián", banner, "", new Vector2(115, 20), new Vector2(610, 44), 33, paper, true);
            AddLabelOutline(_profileLevel, PlumInk, 2);
            _profileAccountStatus = ProfileText("Estado de cuenta", banner, "", new Vector2(115, -18), new Vector2(610, 36), 24, NovvinAqua, true);
            AddLabelOutline(_profileAccountStatus, PlumInk, 1);
            _profileXpLabel = ProfileText("Experiencia", banner, "", new Vector2(115, -52), new Vector2(610, 34), 22, paper);
            var xpTrack = Rect("Carril de experiencia", banner, new Vector2(115, -80), new Vector2(596, 18));
            StyleBeveledSurface(xpTrack, new Color32(15, 16, 40, 255), new Color32(132, 220, 224, 210), shadowY: -2);
            _profileXpFill = ProfileSurface("Avance de experiencia", xpTrack, Vector2.zero, Vector2.zero, NovvinAqua);
            _profileXpFill.anchorMin = Vector2.zero;
            _profileXpFill.anchorMax = Vector2.one;
            _profileXpFill.offsetMin = new Vector2(3, 3);
            _profileXpFill.offsetMax = new Vector2(-3, -3);
            _profileSummary = ProfileText("Recursos e identificador", banner, "", new Vector2(115, -116),
                new Vector2(610, 58), 24, Cream);

            _profileRoute = ProfileStat("Ruta", -348, 222, paper, GoldStar, OpenCampaignMap);
            _profileStars = ProfileStat("Estrellas", -116, 222, paper, GoldStar, () => OpenMissionsPanel(2));
            _profileTrophies = ProfileStat("Trofeos", 116, 222, paper, GoldStar, () => { ShowHubPage(HubPage.Events); SelectEventTabIndex(2); });
            _profileTower = ProfileStat("Torre", 348, 222, NovvinAqua, NovvinAqua, OpenEclipseTowerPanel);
            MakeProfileAction("Copiar mi perfil", "Copiar código", _ownerProfile, new Vector2(-310, 40), new Vector2(292, 88),
                true, CopyJourneyProfile, out _);
            var homeAction = MakeProfileAction("Cambiar destino de Inicio", "Cambiar Inicio", _ownerProfile,
                new Vector2(0, 40), new Vector2(292, 88), false, CycleProfileSetting, out var homeTitle);
            homeTitle.rectTransform.anchoredPosition = new Vector2(0, 17);
            homeTitle.rectTransform.sizeDelta = new Vector2(268, 38);
            homeTitle.fontSize = homeTitle.resizeTextMaxSize = 26;
            _profileSetting = ProfileText("Destino actual", homeAction.transform, "", new Vector2(0, -17),
                new Vector2(268, 36), 21, NovvinAqua, true);
            AddLabelOutline(_profileSetting, PlumInk, 1);
            MakeProfileAction("Cuenta NOVVIN perfil", "Vincular NOVVIN", _ownerProfile,
                new Vector2(310, 40), new Vector2(292, 88), false, OpenAccountSettingsFromProfile, out _profileAccountBtnLabel);

            _profileFeedbackBar = Rect("Fondo de confirmación", _ownerProfile, new Vector2(0, -34), new Vector2(932, 46));
            StyleBeveledSurface(_profileFeedbackBar, ProfileIndigo, new Color32(110, 218, 198, 215), shadowY: -3);
            _profileFeedback = ProfileText("Confirmación del perfil", _profileFeedbackBar, "", Vector2.zero,
                new Vector2(900, 40), 24, Mint, true);
            _profileFeedbackBar.gameObject.SetActive(false);
            _collectionHeading = Label("Mascotas", _ownerProfile, "", new Vector2(-206, -110), new Vector2(506, 76), 43, GoldStar, true);
            AddLabelOutline(_collectionHeading, PlumInk, 2);
            MakeProfileAction("Filtrar mascotas", "", _ownerProfile, new Vector2(278, -110), new Vector2(360, 81),
                false, () =>
                {
                    _showOwnedPets = !_showOwnedPets;
                    _profileList.GetComponentInParent<ScrollRect>().StopMovement();
                    _profileList.anchoredPosition = Vector2.zero;
                    RefreshJourneyProfile();
                }, out _petFilterLabel);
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
            var button = MakeButton(name, parent, center, size, primary ? Saffron : DeepTeal, click, out captionLabel);
            captionLabel.text = caption;
            captionLabel.fontSize = captionLabel.resizeTextMaxSize = Mathf.Min(30, Mathf.RoundToInt(size.y * 0.42f));
            captionLabel.resizeTextMinSize = 18;
            captionLabel.verticalOverflow = VerticalWrapMode.Overflow;
            return button;
        }

        private void SetProfileTab(Button tab, Text caption, bool active)
        {
            tab.interactable = !active;
            ApplyTabStyle(tab, active);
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
            text.resizeTextMinSize = Mathf.Min(15, fontSize);
            text.resizeTextMaxSize = fontSize;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private Text ProfileStat(string caption, float x, float width, Color valueColor, Color headerColor, UnityEngine.Events.UnityAction visit)
        {
            var tile = HubCard("Estadística " + caption, _ownerProfile, new Vector2(x, 160), new Vector2(width, 102), HubSlate, HubAccent);
            var link = tile.gameObject.AddComponent<Button>();
            link.targetGraphic = tile.GetComponent<Image>();
            link.targetGraphic.raycastTarget = true;
            tile.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(link);
            link.onClick.AddListener(() => { PlayCue(0); visit(); });
            var hdr = ProfileText("Categoría", tile, caption.ToUpperInvariant() + "  ›", new Vector2(0, 25), new Vector2(width - 24f, 34), 20, headerColor, true);
            AddLabelOutline(hdr, PlumInk, 1);
            var value = Label("Valor", tile, "", new Vector2(0, -16), new Vector2(width - 24f, 52), 34, valueColor, true);
            value.resizeTextMinSize = 18;
            value.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(value, PlumInk, 2);
            return value;
        }

        private void SetProfileFeedback(string message)
        {
            bool visible = !string.IsNullOrWhiteSpace(message);
            if (_profileFeedback != null) _profileFeedback.text = visible ? message : "";
            if (_profileFeedbackBar != null) _profileFeedbackBar.gameObject.SetActive(visible);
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
            SetProfileFeedback(value.Length >= 2 ? "Nombre guardado" : "Nombre predeterminado · Escribe al menos 2 caracteres");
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
            _profileRank.text = guardianLevel switch
            {
                < 3 => "GRUMETE DEL JUNCO", < 6 => "PILOTO DEL ESTUARIO", < 10 => "NAVEGANTE DE LAS ISLAS",
                < 16 => "CAPITÁN DEL ALBA", _ => "ALMIRANTE CELESTE"
            };
            var crop = _profilePanorama.uvRect;
            crop.y = (3 - _refugeDestination + .5f) / 4f - crop.height * .5f;
            _profilePanorama.uvRect = crop;
            _profileLevel.text = $"Guardián · Nivel {guardianLevel}";
            if (_profileAvatarCrest != null) _profileAvatarCrest.text = $"Nv. {guardianLevel}";
            if (_profileAvatarRim != null)
            {
                if (IsUsingNovvinPhoto || (linked && !offline)) _profileAvatarRim.color = NovvinAqua;
                else if (_catalog.TryGetValue(_profile.avatarUnitId ?? "", out var avUnit)) _profileAvatarRim.color = RarityColor(avUnit.rarity);
                else _profileAvatarRim.color = GoldStar;
            }
            _profileAccountStatus.text = linked ? (offline ? "NOVVIN · Sin conexión" : "Cuenta NOVVIN vinculada") : "Invitado · Progreso local";
            _profileAccountStatus.color = linked && !offline ? NovvinAqua : GoldStar;
            long earnedXp = journey.experience - minimumXp;
            long requiredXp = nextLevelXp - minimumXp;
            _profileXpLabel.text = $"{earnedXp:N0} / {requiredXp:N0} EXP";
            float progress = requiredXp > 0 ? Mathf.Clamp01((float)((double)earnedXp / requiredXp)) : 0f;
            _profileXpFill.anchorMax = new Vector2(progress, 1);
            string shortId = !string.IsNullOrEmpty(_profile.playerId) && _profile.playerId.Length > 11
                ? _profile.playerId.Substring(0, 11) + "…"
                : _profile.playerId;
            int achCount = _profile.commercial?.claimedAchievements?.Count ?? 0;
            int totalAch = MissionsAndAlbumCatalog.Achievements.Length;
            _profileSummary.text = $"{_economy.permanentGold:N0} oro · {_economy.gems:N0} gemas · {journey.food:N0} frutas · {achCount}/{totalAch} logros\nID {shortId}";
            _profileRoute.text = JourneyRules.StageName(_economy.currentChapter);
            _profileStars.text = JourneyRules.Stars(journey).ToString("N0");
            _profileTrophies.text = _profile.arenaTrophies.ToString("N0");
            int towerBest = Mathf.Clamp(_profile.commercial?.eclipseTowerBestFloor ?? 0, 0, EclipseTowerMaxFloors);
            if (_profileTower != null) _profileTower.text = $"P{towerBest}/{EclipseTowerMaxFloors}";
            SetProfileFeedback("");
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
            int ownedCount = _profilePets.FindAll(p => IsUnitUnlocked(p.Unit)).Count;
            _collectionHeading.text = $"Mascotas  {ownedCount}/{_profilePets.Count}";
            _petFilterLabel.text = _showOwnedPets ? "Ver todas" : "Solo las mías";
            int visibleCount = _showOwnedPets ? ownedCount : _profilePets.Count;
            _profileList.sizeDelta = new Vector2(948, Mathf.Max(530, (visibleCount + 2) / 3 * 222));
            for (int i = 0; i < _profilePets.Count; i++)
            {
                var pet = _profilePets[i];
                int level = PlayerProgression.Level(_profile, pet.Unit.unit_id);
                int evolution = PlayerProgression.EvolutionStage(_profile, pet.Unit.unit_id);
                bool owned = IsUnitUnlocked(pet.Unit);
                pet.Card.gameObject.SetActive(!_showOwnedPets || owned);
                pet.Card.anchoredPosition = new Vector2(-317 + i % 3 * 317, -107 - i / 3 * 222);
                Glaze(pet.Card.GetComponent<Image>(), owned ? Finish.Brass : Finish.Tile);
                pet.State.color = owned ? NovvinAqua : new Color32(192,216,230,255);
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
                FlightArt("Port"), Color.white);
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
            SetProfileFeedback("Código copiado · Comparte tu tarjeta de progreso");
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
            int left = JourneyRules.TrainingLeft(_profile, UtcDay());
            int trainingLimit = JourneyRules.TrainingCeiling(_profile.chapter);
            bool discovered = JourneyRules.CanDiscover(_profile, pet.unit_id);
            _petTitle.text = pet.name;
            string power = pet.unit_id == "fenec" ? FennecPowerDescription(record?.evolutionStage ?? 0) : pet.special_mechanic;
            _petDetails.text = owned
                ? $"{power}\nNv. {record?.level ?? 1} · Evo. {record?.evolutionStage ?? 0} · {_profile.journey.food} frutas\nEntrenos de hoy · {left}/{JourneyRules.TrainingBudget(_profile.chapter)} disponibles"
                : $"{JourneyRules.DiscoveryPath(_profile, pet.unit_id)}\n{record?.fragments ?? 0}/{JourneyRules.AdoptionFragments} fragmentos{(discovered ? "" : " · " + JourneyRules.DiscoveryHint(pet.unit_id))}";
            for (int a = 0; a < _feedButtons.Length; a++)
            {
                int rank = JourneyRules.AttributeRank(record, a);
                int cost = JourneyRules.FeedCost(rank);
                _feedButtons[a].interactable = owned && left > 0 && rank < trainingLimit && cost <= _profile.journey.food;
                _feedButtons[a].gameObject.SetActive(owned);
                string effect = a switch { 0 => $"+{rank * 5}% poder", 1 => $"-{rank * 4}% aturd.", _ => $"{rank} golpes de aguante" };
                string price = rank >= JourneyRules.AttributeLimit ? "Máximo" : rank >= trainingLimit ? $"Llega a {JourneyRules.StageName(2 * rank + 1)}"
                    : left == 0 ? "Mañana" : $"{cost} frutas";
                _feedLabels[a].text = $"{TrainingNames[a]} · {rank}\n{effect}\n{price}";
            }
            int gems = JourneyRules.AdoptionCost(pet);
            _adoptPet.gameObject.SetActive(!owned);
            _findFruit.gameObject.SetActive(owned);
            _adoptPet.interactable = !owned && discovered && _economy.gems >= gems;
            _adoptLabel.text = discovered ? $"Adoptar · {gems} gemas" : $"Disponible en {JourneyRules.StageName(JourneyRules.DiscoveryStage(pet.unit_id))}";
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
            if (!JourneyRules.TryTrainAttribute(_profile, _catalog[_petCardId], attribute, UtcDay())) return;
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
