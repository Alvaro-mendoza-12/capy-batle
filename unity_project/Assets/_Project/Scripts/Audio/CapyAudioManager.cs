using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace CapyMergeDefense.Audio
{
    public enum MusicTrack { None, Refuge, Battle, Boss, Lodge, Winter, Desert, Jungle }
    public enum AmbienceTrack { None, ForestStream, Marsh, Fireplace, WinterWind, DesertWind, JungleNight }

    /// <summary>
    /// Full multi-channel studio audio manager with Master/Music/SFX/Ambience buses,
    /// smooth BGM crossfading, environmental ambience loops, and pooled event SFX.
    /// </summary>
    public sealed class CapyAudioManager : MonoBehaviour
    {
        private readonly System.Random _pitchRandom = new System.Random();
        private const string AudioRoot = "CapyAudio/";
        private const string KeyMuted = "CAPY_SOUND_OFF";
        private const string KeyMaster = "CAPY_VOL_MASTER";
        private const string KeyMusic = "CAPY_VOL_MUSIC";
        private const string KeySfx = "CAPY_VOL_SFX";
        private const string KeyAmbience = "CAPY_VOL_AMBIENCE";

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(32);
        private AudioMixer _mixer;
        private AudioSource _musicA;
        private AudioSource _musicB;
        private AudioSource _ambience;
        private readonly AudioSource[] _sfxPool = new AudioSource[8];
        private int _sfxCursor;
        private bool _usingA = true;
        private float _crossfade = 1f;
        private MusicTrack _currentMusic = MusicTrack.None;
        private AmbienceTrack _currentAmbience = AmbienceTrack.None;

        public bool Muted { get; private set; }
        public float MasterVolume { get; private set; } = 0.88f;
        public float MusicVolume { get; private set; } = 0.52f;
        public float SfxVolume { get; private set; } = 0.82f;
        public float AmbienceVolume { get; private set; } = 0.44f;

        private void Awake()
        {
            Muted = PlayerPrefs.GetInt(KeyMuted, 0) != 0;
            MasterVolume = PlayerPrefs.GetFloat(KeyMaster, 0.88f);
            MusicVolume = PlayerPrefs.GetFloat(KeyMusic, 0.52f);
            SfxVolume = PlayerPrefs.GetFloat(KeySfx, 0.82f);
            AmbienceVolume = PlayerPrefs.GetFloat(KeyAmbience, 0.44f);

            _mixer = Resources.Load<AudioMixer>(AudioRoot + "CapyMixer");
            _musicA = MakeChannel("BGM_A", true, FindGroup("Music"));
            _musicB = MakeChannel("BGM_B", true, FindGroup("Music"));
            _ambience = MakeChannel("Ambience", true, FindGroup("Ambience"));
            AudioMixerGroup sfxGroup = FindGroup("SFX");
            for (int i = 0; i < _sfxPool.Length; i++)
                _sfxPool[i] = MakeChannel("SFX_" + i, false, sfxGroup);
            ApplyVolumes();
        }

        private AudioMixerGroup FindGroup(string name)
        {
            if (_mixer == null) return null;
            AudioMixerGroup[] groups = _mixer.FindMatchingGroups(name);
            return groups != null && groups.Length > 0 ? groups[0] : null;
        }

        private AudioSource MakeChannel(string label, bool loop, AudioMixerGroup group)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            if (group != null) src.outputAudioMixerGroup = group;
            return src;
        }

        private AudioClip Load(string id)
        {
            if (!_clips.TryGetValue(id, out AudioClip clip))
                _clips[id] = clip = Resources.Load<AudioClip>(AudioRoot + id);
            return clip;
        }

        private void Update()
        {
            if (_crossfade < 1f)
            {
                _crossfade = Mathf.Min(1f, _crossfade + Time.unscaledDeltaTime * 1.4f);
                ApplyVolumes();
                if (_crossfade >= 1f)
                {
                    AudioSource prev = _usingA ? _musicB : _musicA;
                    if (prev.isPlaying) prev.Stop();
                }
            }
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            PlayerPrefs.SetInt(KeyMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetVolumes(float master, float music, float sfx, float ambience)
        {
            MasterVolume = Mathf.Clamp01(master);
            MusicVolume = Mathf.Clamp01(music);
            SfxVolume = Mathf.Clamp01(sfx);
            AmbienceVolume = Mathf.Clamp01(ambience);
            PlayerPrefs.SetFloat(KeyMaster, MasterVolume);
            PlayerPrefs.SetFloat(KeyMusic, MusicVolume);
            PlayerPrefs.SetFloat(KeySfx, SfxVolume);
            PlayerPrefs.SetFloat(KeyAmbience, AmbienceVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float master = Muted ? 0f : MasterVolume;
            float musicTarget = master * MusicVolume;
            AudioSource active = _usingA ? _musicA : _musicB;
            AudioSource prev = _usingA ? _musicB : _musicA;
            if (active != null) active.volume = musicTarget * _crossfade;
            if (prev != null) prev.volume = musicTarget * (1f - _crossfade);
            if (_ambience != null) _ambience.volume = master * AmbienceVolume;
            foreach (AudioSource src in _sfxPool)
                if (src != null) src.mute = Muted;
        }

        public void SetMusic(MusicTrack track)
        {
            if (track == _currentMusic) return;
            _currentMusic = track;
            string clipName = track switch
            {
                MusicTrack.Refuge => "bgm_refuge",
                MusicTrack.Battle => "bgm_battle",
                MusicTrack.Boss => "bgm_boss",
                MusicTrack.Lodge => "bgm_lodge",
                MusicTrack.Winter => "bgm_winter",
                MusicTrack.Desert => "bgm_desert",
                MusicTrack.Jungle => "bgm_jungle",
                _ => null
            };
            if (clipName == null)
            {
                _musicA.Stop();
                _musicB.Stop();
                return;
            }
            AudioClip clip = Load(clipName);
            if (clip == null) return;
            _usingA = !_usingA;
            AudioSource next = _usingA ? _musicA : _musicB;
            next.clip = clip;
            next.time = 0f;
            next.Play();
            _crossfade = 0f;
            ApplyVolumes();
        }

        public void SetAmbience(AmbienceTrack track)
        {
            if (track == _currentAmbience) return;
            _currentAmbience = track;
            string clipName = track switch
            {
                AmbienceTrack.ForestStream => "amb_forest_stream",
                AmbienceTrack.Marsh => "amb_marsh",
                AmbienceTrack.Fireplace => "amb_fireplace",
                AmbienceTrack.WinterWind => "amb_winter_wind",
                AmbienceTrack.DesertWind => "amb_desert_wind",
                AmbienceTrack.JungleNight => "amb_jungle_night",
                _ => null
            };
            if (clipName == null)
            {
                _ambience.Stop();
                return;
            }
            AudioClip clip = Load(clipName);
            if (clip == null) return;
            _ambience.clip = clip;
            _ambience.Play();
            ApplyVolumes();
        }

        public void PlaySfx(string clipName, float volumeScale = 1f, float pitchJitter = 0.05f)
        {
            if (Muted || MasterVolume <= 0.001f || SfxVolume <= 0.001f) return;
            AudioClip clip = Load(clipName);
            if (clip == null) return;
            AudioSource src = _sfxPool[_sfxCursor++ % _sfxPool.Length];
            src.pitch = pitchJitter > 0 ? 1f + (2f * (float)_pitchRandom.NextDouble() - 1f) * pitchJitter : 1f;
            src.volume = MasterVolume * SfxVolume * Mathf.Clamp(volumeScale, 0.1f, 1.3f);
            src.PlayOneShot(clip);
        }

        public void PlayAttack(string unitId)
        {
            string clip = unitId switch
            {
                "capi_archer" => "sfx_bow_shoot",
                "capi_pyro" => "sfx_fire_cast",
                "capi_frost" => "sfx_frost_cast",
                "capi_lightning" => "sfx_lightning",
                "capi_seismic_golem" => "sfx_earth_slam",
                "capi_solar_valkyrie" => "sfx_solar_strike",
                _ => "sfx_bow_shoot"
            };
            PlaySfx(clip, 0.56f, 0.08f);
        }
    }
}
