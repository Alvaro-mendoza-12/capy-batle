using System.Collections.Generic;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _avatarGallery;
        private RawImage _profileAvatar, _avatarPreview;
        private Image _avatarPreviewRim;
        private Text _avatarTitle, _avatarDescription, _avatarActionLabel, _avatarPreviewCrest;
        private Button _avatarAction;
        private readonly List<(string UnitId, Button Button, Text State, RawImage Portrait)> _avatarChoices = new();
        private readonly Button[] _avatarForms = new Button[4];
        private string _avatarCandidate;
        private Texture2D _juncoPortraits;
        private static readonly int[] JuncoMilestones = { 0, 2, 8, 16 };
        private static readonly string[] JuncoTitles = { "Capi de Junco", "Capitán del Alba", "Hechicero de Bruma", "Reina del Sol" };
        private int _avatarCandidateStage;

        private void CreateAvatarGallery()
        {
            _juncoPortraits = FlightArt("Passport");
            _avatarGallery = HubDestination("Galería de avatares", out var panel);
            AddHeaderRibbon(panel, "Avatares", new Vector2(-38, 640), new Vector2(774, 110), 60);
            AddClose("Cerrar galería de avatares", panel, 428, 647, CloseAvatarGallery);
            var preview = HubCard("Vista previa de avatar", panel, new Vector2(0, 327), new Vector2(898, 442), HubSlate, HubAmber);
            _avatarTitle = Label("Nombre de avatar", preview, "", new Vector2(0, 168), new Vector2(826, 62), 44, GoldStar, true);
            AddLabelOutline(_avatarTitle, PlumInk, 2);
            CreateStudioMedallion("Medallón vista previa", preview, new Vector2(0, 32), 214f, GoldStar,
                out _avatarPreviewRim, out var previewSlot, out _avatarPreviewCrest, showCrest: true);
            var previewArt = AddArt(Rect("Retrato de avatar", previewSlot, Vector2.zero, previewSlot.sizeDelta), null, Color.white);
            previewArt.preserveAspect = true;
            _avatarPreview = previewArt;
            _avatarDescription = Label("Requisito de avatar", preview, "", new Vector2(0, -112), new Vector2(828, 68), 27, Parchment);
            for (int stage = 0; stage < _avatarForms.Length; stage++)
            {
                int captured = stage;
                var form = MakeButton("Forma de avatar " + stage, preview, new Vector2((stage - 1.5f) * 195, -181),
                    new Vector2(177, 62), DeepTeal, () => SelectAvatar(_avatarCandidate, captured), out var formLabel);
                formLabel.text = EvolutionStageRoman(stage);
                _avatarForms[stage] = form;
            }
            var list = VerticalHubList(panel, "Lista de avatares", new Vector2(0, -217), new Vector2(913, 591),
                (_catalogOrder.Count + 2) * 112);
            AddAvatarChoice(list, NovvinPhotoAvatarId, "Foto de NOVVIN");
            AddAvatarChoice(list, CapyPlayerIdentity.DefaultAvatar, "Capi de Junco");
            foreach (UnitCatalogEntry unit in _catalogOrder)
                AddAvatarChoice(list, unit.unit_id, ShortHeroName(unit.unit_id));
            _avatarAction = MakeButton("Usar avatar de CAPY-BATTLE", panel, new Vector2(-200, -616), new Vector2(442, 104),
                Moss, EquipAvatar, out _avatarActionLabel);
            MakeButton("Exposición de Alisios",panel,new Vector2(230,-616),new Vector2(384,104),
                DeepTeal,()=>OpenAlisios(true),out var showroom);
            showroom.text="Armas y héroes 3D";
        }

        private void AddAvatarChoice(Transform list, string id, string title)
        {
            int index = _avatarChoices.Count;
            bool isNovvin = id == NovvinPhotoAvatarId;
            Color rimColor = isNovvin
                ? NovvinAqua
                : (_catalog.TryGetValue(id, out var entry) ? RarityColor(entry.rarity) : GoldStar);
            var choice = HubCard("Elegir avatar " + id, list, Vector2.zero, new Vector2(880, 106),
                HubSlate, isNovvin ? NovvinAqua : rimColor);
            choice.anchorMin = choice.anchorMax = new Vector2(.5f, 1);
            choice.anchoredPosition = new Vector2(0, -55 - 112 * index);
            Texture2D iconTex = isNovvin ? StoryImage("Brand/NovvinMark") : HeroPortrait(id);
            CreateStudioMedallion("Marco retrato " + id, choice, new Vector2(-364, 0), 86f, rimColor,
                out _, out var thumbSlot, out _, showCrest: false);
            var portrait = AddArt(Rect("Retrato", thumbSlot, Vector2.zero, thumbSlot.sizeDelta), iconTex, Color.white);
            portrait.preserveAspect = true;
            if (id == CapyPlayerIdentity.DefaultAvatar) UpdateAvatarArt(portrait, id, 0, 0);
            var label = Label("Nombre", choice, title, new Vector2(-55, 0), new Vector2(479, 81), 32, Cream, true);
            label.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(label, PlumInk, 2);
            var state = Label("Estado", choice, "", new Vector2(286, 0), new Vector2(265, 80), 26, Parchment);
            var image = choice.GetComponent<Image>();
            image.raycastTarget = true;
            var button = choice.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            choice.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
            button.onClick.AddListener(() => SelectAvatar(id, 0));
            _avatarChoices.Add((id, button, state, portrait));
        }

        private int MaximumAvatarStage(string id)
        {
            if (id == NovvinPhotoAvatarId) return _profile?.identity?.IsNovvinLinked == true ? 0 : -1;
            if (id == CapyPlayerIdentity.DefaultAvatar)
            {
                int rank = 0;
                while (rank + 1 < JuncoMilestones.Length && _economy.currentChapter > JuncoMilestones[rank + 1]) rank++;
                return rank;
            }
            if (string.IsNullOrEmpty(id) || !_catalog.TryGetValue(id, out var unit) || !IsUnitUnlocked(unit)) return -1;
            return Mathf.Clamp(PlayerProgression.EvolutionStage(_profile, id), 0, _avatarForms.Length - 1);
        }

        private void OpenAvatarGallery()
        {
            _avatarGallery.SetAsLastSibling();
            _avatarGallery.gameObject.SetActive(true);
            if (IsUsingNovvinPhoto)
            {
                SelectAvatar(NovvinPhotoAvatarId, 0);
                return;
            }
            string equipped = _profile.avatarUnitId;
            int maximum = MaximumAvatarStage(equipped);
            SelectAvatar(maximum < 0 ? CapyPlayerIdentity.DefaultAvatar : equipped,
                maximum < 0 ? 0 : Mathf.Clamp(_profile.avatarStage, 0, maximum));
        }

        private void CloseAvatarGallery() => _avatarGallery.gameObject.SetActive(false);

        private void SelectAvatar(string id, int stage)
        {
            _avatarCandidate = id;
            _avatarCandidateStage = stage;
            bool isNovvin = id == NovvinPhotoAvatarId;
            int maximum = MaximumAvatarStage(id);
            bool equipped = isNovvin
                ? IsUsingNovvinPhoto
                : (!IsUsingNovvinPhoto && id == _profile.avatarUnitId && stage == _profile.avatarStage);
            bool mascot = id == CapyPlayerIdentity.DefaultAvatar;

            if (isNovvin)
            {
                _avatarTitle.text = "Foto sincronizada de NOVVIN";
                bool linked = _profile?.identity?.IsNovvinLinked == true;
                _avatarDescription.text = !linked
                    ? "Vincula tu cuenta NOVVIN para sincronizar tu foto de perfil (solo lectura)."
                    : _novvinAvatarTexture != null
                        ? "Foto oficial de NOVVIN (solo lectura). Cambiarla aquí nunca modifica tu cuenta NOVVIN."
                        : "Cuenta NOVVIN conectada. Sincroniza en Ajustes > Cuenta si deseas descargar tu foto.";
            }
            else
            {
                _avatarTitle.text = mascot ? JuncoTitles[stage] : ShortHeroName(id);
                _avatarDescription.text = maximum < 0 ? JourneyRules.DiscoveryPath(_profile, id)
                    : mascot && stage > maximum ? $"Supera {JourneyRules.StageName(JuncoMilestones[stage])} para conseguir este retrato."
                    : stage > maximum ? $"Evoluciona a la etapa {stage + 1} para usar este avatar."
                    : equipped ? "Avatar de CAPY-BATTLE activo (independiente de NOVVIN)."
                    : "Avatar propio de CAPY-BATTLE · no cambia tu foto de NOVVIN.";
                if (maximum < 0 && string.IsNullOrEmpty(_avatarDescription.text))
                    _avatarDescription.text = "Descubre esta mascota para desbloquear su avatar.";
            }

            for (int i = 0; i < _avatarForms.Length; i++)
            {
                _avatarForms[i].gameObject.SetActive(!isNovvin);
                _avatarForms[i].interactable = i != stage;
                ApplyTabStyle(_avatarForms[i], i == stage);
            }
            foreach (var option in _avatarChoices)
            {
                if (option.UnitId == NovvinPhotoAvatarId)
                {
                    bool linked = _profile?.identity?.IsNovvinLinked == true;
                    option.State.text = IsUsingNovvinPhoto ? "Equipado" : linked ? "Sincronizada" : "Requiere NOVVIN";
                    Texture2D novTex = _novvinAvatarTexture != null ? _novvinAvatarTexture : StoryImage("Brand/NovvinMark");
                    if (option.Portrait != null && option.Portrait.texture != novTex) option.Portrait.texture = novTex;
                    continue;
                }
                int unlocked = MaximumAvatarStage(option.UnitId);
                option.State.text = (!IsUsingNovvinPhoto && option.UnitId == _profile.avatarUnitId) ? "Equipado"
                    : unlocked < 0 ? "Bloqueado" : unlocked == 0 ? "Disponible" : $"Formas I–{unlocked + 1}";
            }

            _avatarAction.interactable = maximum >= stage && !equipped;
            _avatarActionLabel.text = equipped
                ? "En uso"
                : maximum >= stage
                    ? (isNovvin ? "Usar foto de NOVVIN" : "Usar avatar")
                    : (isNovvin ? "Requiere NOVVIN" : "Avatar bloqueado");
            if (_avatarPreviewRim != null)
            {
                _avatarPreviewRim.color = isNovvin
                    ? NovvinAqua
                    : stage > 0
                        ? EvoAuraColors[Mathf.Clamp(stage, 0, EvoAuraColors.Length - 1)]
                        : (_catalog.TryGetValue(id, out var selectedUnit) ? RarityColor(selectedUnit.rarity) : GoldStar);
            }
            if (_avatarPreviewCrest != null)
                _avatarPreviewCrest.text = isNovvin ? "NOVVIN" : mascot ? "JUNCO" : $"EVO {EvolutionStageRoman(stage)}";
            UpdateAvatarArt(_avatarPreview, id, stage, 0);
        }

        private void EquipAvatar()
        {
            if (MaximumAvatarStage(_avatarCandidate) < _avatarCandidateStage) return;
            _profile.identity ??= new Auth.PlayerIdentityProfile();
            if (_avatarCandidate == NovvinPhotoAvatarId)
            {
                _profile.identity.avatarSource = "novvin";
            }
            else
            {
                _profile.avatarUnitId = _avatarCandidate;
                _profile.avatarStage = _avatarCandidateStage;
                _profile.identity.avatarSource = "game";
                _profile.identity.selectedAvatarId = _avatarCandidateStage > 0
                    ? $"{_avatarCandidate}#e{_avatarCandidateStage}"
                    : _avatarCandidate;
            }
            SaveProfile();
            SelectAvatar(_avatarCandidate, _avatarCandidateStage);
            RefreshLobbyIdentityChip();
            RefreshAccountSettingsView();
            PlayCue(2);
        }

        private void AnimateAvatarGallery(float now)
        {
            if (_avatarGallery.gameObject.activeSelf && !string.IsNullOrEmpty(_avatarCandidate))
                UpdateAvatarArt(_avatarPreview, _avatarCandidate, _avatarCandidateStage, now);
            if (_profileAvatar != null && _profileAvatar.gameObject.activeInHierarchy)
                UpdateActivePlayerAvatar(_profileAvatar, now);
            if (_lobbyAvatar != null && _lobbyAvatar.gameObject.activeInHierarchy)
                UpdateActivePlayerAvatar(_lobbyAvatar, now);
        }

        private void UpdateActivePlayerAvatar(RawImage image, float now)
        {
            if (IsUsingNovvinPhoto)
            {
                UpdateAvatarArt(image, NovvinPhotoAvatarId, 0, now);
                return;
            }
            string active = _profile.avatarUnitId;
            int maximum = MaximumAvatarStage(active);
            UpdateAvatarArt(image, maximum < 0 ? CapyPlayerIdentity.DefaultAvatar : active,
                maximum < 0 ? 0 : Mathf.Clamp(_profile.avatarStage, 0, maximum), now);
        }

        private void UpdateAvatarArt(RawImage image, string id, int stage, float time)
        {
            if (id == NovvinPhotoAvatarId)
            {
                Texture2D novTex = _novvinAvatarTexture != null ? _novvinAvatarTexture : StoryImage("Brand/NovvinMark");
                if (image.texture != novTex) image.texture = novTex;
                if (image.uvRect != WholeImage) image.uvRect = WholeImage;
                if (image.color != Color.white) image.color = Color.white;
                return;
            }
            if (id == CapyPlayerIdentity.DefaultAvatar && _juncoPortraits != null)
            {
                var region = new Rect(.005f + stage % 2 * .5f, .505f - stage / 2 * .5f, .49f, .49f);
                if (image.texture != _juncoPortraits) image.texture = _juncoPortraits;
                if (image.uvRect != region) image.uvRect = region;
                if (image.color != Color.white) image.color = Color.white;
                return;
            }
            var strip = stage > 0 ? TryGetEvolutionStrip(id, stage) : null;
            if (strip != null) FrameStripLibrary.ApplyLoop(image, strip, time, 5);
            else
            {
                var artwork = HeroPortrait(id);
                if (image.texture != artwork) image.texture = artwork;
                if (image.uvRect != WholeImage) image.uvRect = WholeImage;
            }
            Color tint = stage > 0 && strip == null ? EvoAuraColors[stage] : Color.white;
            if (tint != Color.white) tint = Color.Lerp(Color.white, new Color(tint.r, tint.g, tint.b), .35f);
            if (image.color != tint) image.color = tint;
        }
    }
}
