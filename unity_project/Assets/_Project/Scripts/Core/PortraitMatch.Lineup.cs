using System.Collections.Generic;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const int LineupLimit = 6;
        private readonly List<Button> _lineupButtons = new();
        private readonly List<Text> _lineupLabels = new();
        private readonly PortraitArtwork[] _lineupPortraits = new PortraitArtwork[LineupLimit];
        private readonly Text[] _lineupNames = new Text[LineupLimit];
        private List<UnitCatalogEntry> _battleLineup;
        private Text _lineupTitle, _lineupNote;

        private List<UnitCatalogEntry> ActiveLineup()
        {
            var team = new List<UnitCatalogEntry>(LineupLimit);
            foreach (string id in _profile.battleLineup)
            {
                if (string.IsNullOrEmpty(id) || !_catalog.TryGetValue(id, out var entry) || !IsUnitUnlocked(entry) || team.Contains(entry)) continue;
                team.Add(entry);
                if (team.Count == LineupLimit) break;
            }

            if (team.Exists(IsUnitAttacker)) return team;

            team.Clear();
            foreach (var unit in _catalogOrder)
            {
                if (!IsUnitUnlocked(unit)) continue;
                team.Add(unit);
                if (team.Count == LineupLimit) break;
            }
            return team;
        }

        private void CreateLineupSummary()
        {
            var panel = HubCard("Formación de combate", _rosterPanel, new Vector2(0, 358), new Vector2(928, 280), HubCoal, HubAmber);
            _lineupTitle = Label("Cupos de combate", panel, "", new Vector2(0, 91), new Vector2(870, 54), 40, GoldStar, true);
            for (int i = 0; i < LineupLimit; i++)
            {
                float x = -365 + i * 146;
                var cell = HubCard("Cupo " + (i + 1), panel, new Vector2(x, -3), new Vector2(133, 129), HubSlate, HubAccent);
                _lineupPortraits[i] = AddArt(Rect("Defensor", cell, new Vector2(0, 16), Vector2.one * 77), null, Color.white);
                _lineupPortraits[i].preserveAspect = true;
                _lineupNames[i] = Label("Nombre", cell, "", new Vector2(0, -38), new Vector2(120, 34), 23, Cream, true);
            }
            _lineupNote = Label("Regla de formación", panel, "",
                new Vector2(0, -101), new Vector2(860, 54), 26, Parchment);
        }

        private void AddLineupButton(Transform card, UnitCatalogEntry unit)
        {
            var button = MakeButton("Alineación " + unit.unit_id, card, new Vector2(0, -34), new Vector2(382, 64),
                Moss, () => ToggleLineupUnit(unit), out var text);
            button.transition = Selectable.Transition.None;
            text.resizeTextMaxSize = 27;
            _lineupButtons.Add(button);
            _lineupLabels.Add(text);
        }

        private void ToggleLineupUnit(UnitCatalogEntry unit)
        {
            if (_playing || !IsUnitUnlocked(unit)) return;
            var team = ActiveLineup();
            if (team.Contains(unit))
            {
                team.Remove(unit);
                if (!team.Exists(IsUnitAttacker)) return;
            }
            else
            {
                if (team.Count >= LineupLimit) return;
                team.Add(unit);
            }

            _profile.battleLineup = team.ConvertAll(entry => entry.unit_id);
            SaveProfile();
            RefreshLineup();
        }

        private void RefreshLineup()
        {
            var team = ActiveLineup();
            _lineupTitle.text = $"Formación de combate · {team.Count}/{LineupLimit}";
            _lineupNote.text = team.Count == LineupLimit ? "Quita un defensor para abrir un cupo."
                : "Tus invocaciones y cartas salen de esta formación.";
            int attackers = team.FindAll(IsUnitAttacker).Count;
            for (int i = 0; i < _lineupPortraits.Length; i++)
            {
                bool occupied = i < team.Count;
                _lineupPortraits[i].texture = occupied ? HeroPortrait(team[i].unit_id) : null;
                _lineupPortraits[i].color = occupied ? Color.white : Color.clear;
                _lineupNames[i].text = occupied ? ShortHeroName(team[i].unit_id) : "Libre";
            }

            for (int i = 0; i < _lineupButtons.Count; i++)
            {
                UnitCatalogEntry unit = _catalogOrder[i];
                bool selected = team.Contains(unit);
                bool owned = IsUnitUnlocked(unit);
                bool lastAttacker = selected && IsUnitAttacker(unit) && attackers == 1;
                var button = _lineupButtons[i];
                button.interactable = owned && (selected ? !lastAttacker : team.Count < LineupLimit);
                ApplyButtonSkin(button, selected ? "BtnGold" : button.interactable ? "BtnJade" : "TabInactive",
                    Color.white, darkText: selected);
                _lineupLabels[i].text = !owned ? "Bloqueado" : lastAttacker ? "Atacante del equipo"
                    : selected ? "En formación · Quitar" : team.Count < LineupLimit ? "Añadir al equipo" : "Formación llena";
            }
        }
    }
}
