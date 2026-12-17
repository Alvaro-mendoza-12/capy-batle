using CapyMergeDefense.Animation;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    // The same animation strips used on the board also play in the mission previews.
    internal sealed class FlightPostcardActor : MonoBehaviour
    {
        internal RawImage art;
        internal FrameStripLibrary.Strip strip;
        internal System.Action onShow;
        internal int columns;
        internal float fps;
        private int _lastFrame = -1;

        private void OnEnable()
        {
            _lastFrame = -1;
            onShow?.Invoke();
        }

        private void Update()
        {
            if (art == null) return;
            int frame = Mathf.FloorToInt(Time.unscaledTime * fps);
            if (_lastFrame == frame) return;
            _lastFrame = frame;
            if (strip != null) FrameStripLibrary.ApplyFrame(art, strip, frame);
            else if (columns > 0) art.uvRect = new Rect((frame % columns) / (float)columns, 0, 1f / columns, 1);
        }
    }

    public sealed partial class PortraitMatch
    {
        private FlightPostcardActor _outcomeActor;
        private RawImage _outcomeScene;
        private Text _outcomeStamp;
        private readonly Image[] _festivalSeals = new Image[FestivalGoal];

        private FlightPostcardActor PostcardActor(RawImage actor, string clip, float fps = 8)
        {
            var player = actor.gameObject.AddComponent<FlightPostcardActor>();
            player.art = actor;
            player.fps = fps;
            if (clip != null)
            {
                player.strip = _stripLib.Get(clip);
                FrameStripLibrary.ApplyFrame(actor, player.strip, 0);
            }
            return player;
        }

        private RawImage FlightPanorama(Transform parent, string scenic, Vector2 position, Vector2 dimensions,
            float focus, FlightWeather.Sky sky)
        {
            var panel = Rect("Panorama", parent, position, dimensions);
            panel.gameObject.AddComponent<RectMask2D>();
            var tex = FlightArt(scenic);
            var picture = AddArt(Rect("Paisaje", panel, Vector2.zero, dimensions), tex, Color.white);
            if (tex != null)
            {
                float height = Mathf.Min(1, dimensions.y / dimensions.x * tex.width / tex.height);
                picture.uvRect = new Rect(0, Mathf.Clamp(focus - height * .5f, 0, 1 - height), 1, height);
            }
            var weather = Weather(panel, sky);
            weather.rectTransform.localScale = Vector3.one * (dimensions.x / 1080f);
            return picture;
        }

        private Text FlightDispatchLabel(Transform parent, string value, Vector2 at, Vector2 size, int font, Color tint)
        {
            var caption = Label("Rótulo", parent, value, at, size, font, tint, true);
            caption.alignment = TextAnchor.MiddleLeft;
            return caption;
        }

        private Text SeasonalPostcard(Transform parent, bool snow, string title, string action, DefenseMode mode)
        {
            float x = snow ? -242 : 242;
            var tile = HubCard(title, parent, new Vector2(x, -31), new Vector2(460, 486), HubSlate, HubAccent);
            FlightPanorama(tile, snow ? "Ice" : "Port", new Vector2(0, 132), new Vector2(430, 190),
                snow ? .82f : .59f, snow ? FlightWeather.Sky.Alpine : FlightWeather.Sky.Gale);
            var actor = AddArt(Rect("Explorador", tile, new Vector2(0, 139), Vector2.one * 191), null, Color.white);
            PostcardActor(actor, snow ? "enemy_GlacierFox_walk" : "capi_alchemist_walk");
            Label("Nombre", tile, title, new Vector2(0, 4), new Vector2(418, 65), 50, Cream, true);
            var details = Label("Reglas", tile, "", new Vector2(0, -75), new Vector2(419, 99), 28, Parchment);
            MakeButton(action, tile, new Vector2(0, -182), new Vector2(398, 84), Moss,
                () => StartDefense(mode), out var play);
            play.text = "Jugar";
            return details;
        }
    }
}
