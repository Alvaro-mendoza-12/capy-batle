using System;
using System.Collections.Generic;
using CapyMergeDefense.Animation;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        [Serializable] private class ActorIndex { public ActorCard[] actors; }
        [Serializable] private class ActorCard
        {
            public string id, name, action;
            public string[] titles;
            public int walkMs;
        }

        private static readonly string[] MageIds = { "brasa", "capi_frost", "cefiro" };
        private static readonly string[] BossIds = { "QueenStride", "ObsidianColossus", "VenomHydra", "MagmaEmperor", "EclipseSovereign" };
        private ActorCard[] _actors;
        private Button _changeForm;
        private readonly Dictionary<(string id, int stage), (FrameStripLibrary.Strip idle, FrameStripLibrary.Strip attack, FrameStripLibrary.Strip walk)> _previews = new();
        private RectTransform _gallery;
        private RawImage _gallerySprite;
        private Text _actorTitle, _actorAction, _formButton;
        private int _actorIndex, _actorStage;

        // Ancestral progress retains the fourth costume and its own aura.
        private static string VisualStem(string id, int stage) => stage switch
        {
            <= 0 => id, 1 => id + "_evo2", 2 => id + "_evo3", _ => id + "_evo4"
        };

        private bool PreviewActor(RawImage art, string id, int stage, float now, int walkMs = 0)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (!_previews.TryGetValue((id, stage), out var clips))
            {
                string stem = VisualStem(id, stage);
                clips = (_stripLib.Get(stem + "_idle"), _stripLib.Get(stem + "_attack"),
                    walkMs > 0 ? _stripLib.Get(stem + "_walk") : null);
                _previews.Add((id, stage), clips);
            }
            if (clips.idle?.PixelArt != true || clips.attack == null) return false;
            float actionEnd = id == "capi_archer" ? 3.7f : 3.72f;
            float t = Mathf.Repeat(now, actionEnd + walkMs * .008f);
            if (t < 3.2f) FrameStripLibrary.ApplyIdle(art, clips.idle, null, t);
            else if (t < actionEnd)
            {
                float attack = t - 3.2f;
                int frame = id == "capi_archer"
                    ? (attack < .26f ? (int)(attack / .065f) : attack < .38f ? 4 : 5)
                    : Mathf.Min(5, (int)(attack * 6 / .52f));
                FrameStripLibrary.ApplyFrame(art, clips.attack, frame);
            }
            else if (walkMs > 0) FrameStripLibrary.ApplyLoop(art, clips.walk, t - actionEnd, 1000f / walkMs);
            return true;
        }

        private void BuildActorGallery()
        {
            var index = Resources.Load<TextAsset>("Flight/Oscar/Elenco");
            if (index == null) return;
            _actors = JsonUtility.FromJson<ActorIndex>(index.text).actors;
            MakeButton("Ver elenco", _cupPicker, new Vector2(0, 640), new Vector2(440, 105), Saffron,
                () => { _gallery.gameObject.SetActive(true); ShowActor(0); }, out var open);
            open.text = "Personajes";
            _gallery = HubCard("Elenco", _cupPicker, Vector2.zero, new Vector2(1050, 1840), HubCoal, HubAccent);
            _gallery.GetComponent<Image>().raycastTarget = true;
            AddClose("Cerrar elenco", _gallery, 430, 818, () => _gallery.gameObject.SetActive(false));
            _actorTitle = Label("Nombre", _gallery, "", new Vector2(0, 576), new Vector2(960, 200), 59, Cream, true);
            _gallerySprite = AddArt(Rect("Animación", _gallery, new Vector2(0, 115), Vector2.one * 640), null, Color.white);
            _actorAction = Label("Acción", _gallery, "", new Vector2(0, -294), new Vector2(970, 152), 40, NovvinAqua, true);
            _changeForm = MakeButton("Cambiar forma", _gallery, new Vector2(0, -475), new Vector2(600, 112), Saffron,
                () => { _actorStage = (_actorStage + 1) % _actors[_actorIndex].titles.Length; ShowActor(0); }, out _formButton);
            for (int i = -1; i <= 1; i += 2)
            {
                int step = i;
                string caption = i < 0 ? "Anterior" : "Siguiente";
                MakeButton(caption, _gallery, new Vector2(228 * i, -682), new Vector2(404, 115), Saffron,
                    () => ShowActor(step), out var text);
                text.text = caption;
            }
            _gallery.gameObject.SetActive(false);
        }

        private void ShowActor(int step)
        {
            _actorIndex = (_actorIndex + step + _actors.Length) % _actors.Length;
            if (step != 0) _actorStage = 0;
            var actor = _actors[_actorIndex];
            _actorTitle.text = actor.titles[_actorStage];
            _actorAction.text = $"{_actorIndex + 1} / {_actors.Length}   ·   {actor.action}";
            _changeForm.gameObject.SetActive(actor.titles.Length > 1);
            _formButton.text = $"Forma {_actorStage + 1} de {actor.titles.Length}   ›";
        }

        private void BindEnemyArt(EnemyView view, string art)
        {
            string stem = "enemy_" + art;
            view.WalkStrip = _stripLib.Get(stem + "_walk");
            view.IdleStrip = _stripLib.Get(stem + "_idle");
            view.RoarStrip = _stripLib.Get(stem + "_attack");
            view.ActionAt = -10f;
            view.WalkFps = 8;
            if (_actors == null) return;
            foreach (var actor in _actors)
                if (actor.id == stem && actor.walkMs > 0) { view.WalkFps = 1000f / actor.walkMs; break; }
        }
    }
}
