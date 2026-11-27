using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace CapyMergeDefense.Audio
{
    public enum MusicTrack { None, Refuge, Battle, Boss, Lodge, Winter, Desert, Jungle, EventFestival, Basalt, Eclipse }
    public enum AmbienceTrack { None, ForestStream, Marsh, Fireplace, WinterWind, DesertWind, JungleNight, Caldera, Astral }

    /// <summary>
    /// Full multi-channel studio audio manager with Master/Music/SFX/Ambience/UI buses,
    /// smooth BGM crossfading, environmental ambience loops, per-clip anti-spam throttling,
    /// and pooled event SFX.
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

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(48);
        private readonly Dictionary<string, float> _lastPlayedAt = new Dictionary<string, float>(32);
        private AudioMixer _mixer;
        private AudioSource _musicA;
        private AudioSource _musicB;
        private AudioSource _ambienceA, _ambienceB, _biomeResponse;
        private readonly AudioSource[] _sfxPool = new AudioSource[10];
        private readonly AudioSource[] _uiPool = new AudioSource[3];
        private int _sfxCursor;
        private int _uiCursor;
        private bool _usingA = true;
        private bool _usingAmbienceA = true;
        private float _crossfade = 1f;
        private float _ambienceFade = 1f;
        private bool _battlePaused, _inBackground;
        private MusicTrack _battleTheme;
        private MusicTrack _currentMusic = MusicTrack.None;
        private AmbienceTrack _currentAmbience = AmbienceTrack.None;

        public bool Muted { get; private set; }
        public float MasterVolume { get; private set; } = 0.88f;
        public float MusicVolume { get; private set; } = 0.52f;
        public float SfxVolume { get; private set; } = 0.82f;
        public float AmbienceVolume { get; private set; } = 0.44f;
        public bool HasMixer => _mixer != null;
        public int LoadedMixerBusCount { get; private set; }

        private void Awake()
        {
            Muted = PlayerPrefs.GetInt(KeyMuted, 0) != 0;
            MasterVolume = PlayerPrefs.GetFloat(KeyMaster, 0.88f);
            MusicVolume = PlayerPrefs.GetFloat(KeyMusic, 0.52f);
            SfxVolume = PlayerPrefs.GetFloat(KeySfx, 0.82f);
            AmbienceVolume = PlayerPrefs.GetFloat(KeyAmbience, 0.44f);

            _mixer = Resources.Load<AudioMixer>(AudioRoot + "CapyMixer");
            AudioMixerGroup musicGroup = FindGroup("Music");
            AudioMixerGroup ambienceGroup = FindGroup("Ambience");
            AudioMixerGroup sfxGroup = FindGroup("SFX");
            AudioMixerGroup uiGroup = FindGroup("UI") ?? sfxGroup;

            int buses = 0;
            if (musicGroup != null) buses++;
            if (ambienceGroup != null) buses++;
            if (sfxGroup != null) buses++;
            if (FindGroup("UI") != null) buses++;
            LoadedMixerBusCount = buses;

            _musicA = MakeChannel("BGM_A", true, musicGroup);
            _musicB = MakeChannel("BGM_B", true, musicGroup);
            _ambienceA = MakeChannel("Ambience", true, ambienceGroup);
            _ambienceB = MakeChannel("Ambience_B", true, ambienceGroup);
            _biomeResponse = MakeChannel("Biome response", false, ambienceGroup);
            for (int i = 0; i < _sfxPool.Length; i++)
                _sfxPool[i] = MakeChannel("SFX_" + i, false, sfxGroup);
            for (int i = 0; i < _uiPool.Length; i++)
                _uiPool[i] = MakeChannel("UI_" + i, false, uiGroup);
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
            if (string.IsNullOrEmpty(id)) return null;
            if (!_clips.TryGetValue(id, out AudioClip clip))
                _clips[id] = clip = Resources.Load<AudioClip>(AudioRoot + id);
            return clip;
        }

        private void Update() => AdvanceFades(Time.unscaledDeltaTime);

        internal void AdvanceFades(float delta)
        {
            if (_battlePaused || _inBackground || (_crossfade >= 1f && _ambienceFade >= 1f)) return;
            if (_crossfade < 1f)
            {
                _crossfade = Mathf.Min(1f, _crossfade + delta * 1.4f);
                if (_crossfade >= 1f) (_usingA ? _musicB : _musicA).Stop();
            }
            if (_ambienceFade < 1f)
            {
                _ambienceFade = Mathf.Min(1f, _ambienceFade + delta * 2f);
                if (_ambienceFade >= 1f) (_usingAmbienceA ? _ambienceB : _ambienceA).Stop();
            }
            ApplyVolumes();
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
            float environment = master * AmbienceVolume;
            if (_ambienceA != null) _ambienceA.volume = environment * (_usingAmbienceA ? _ambienceFade : 1f - _ambienceFade);
            if (_ambienceB != null) _ambienceB.volume = environment * (_usingAmbienceA ? 1f - _ambienceFade : _ambienceFade);
            if (_biomeResponse != null) _biomeResponse.volume = environment * .83f;
            foreach (AudioSource src in _sfxPool)
                if (src != null) src.mute = Muted;
            foreach (AudioSource src in _uiPool)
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
                MusicTrack.EventFestival => "bgm_event_festival",
                MusicTrack.Basalt => "bgm_basalt",
                MusicTrack.Eclipse => "bgm_eclipse",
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
            if (_battlePaused || _inBackground) next.Pause();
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
                AmbienceTrack.Caldera => "amb_caldera",
                AmbienceTrack.Astral => "amb_astral",
                _ => null
            };
            if (clipName == null)
            {
                _ambienceA.Stop();
                _ambienceB.Stop();
                return;
            }
            AudioClip clip = Load(clipName);
            if (clip == null) return;
            _usingAmbienceA = !_usingAmbienceA;
            AudioSource next = _usingAmbienceA ? _ambienceA : _ambienceB;
            next.clip = clip;
            next.Play();
            if (_battlePaused || _inBackground) next.Pause();
            _ambienceFade = 0f;
            ApplyVolumes();
        }

        internal void BeginBattle(MusicTrack music, AmbienceTrack environment)
        {
            _battleTheme = music;
            SetBattlePaused(false);
            SetMusic(music);
            SetAmbience(environment);
        }

        internal void SetWaveMusic(bool boss)
        {
            if (_battleTheme != MusicTrack.None) SetMusic(boss ? MusicTrack.Boss : _battleTheme);
        }

        internal void EndBattle()
        {
            _battleTheme = MusicTrack.None;
            _biomeResponse.Stop();
            _biomeResponse.clip = null;
            SetBattlePaused(false);
        }

        internal void SoundBiomeNode()
        {
            if (_battleTheme == MusicTrack.None || _battlePaused || _inBackground || Muted ||
                MasterVolume <= .001f || AmbienceVolume <= .001f) return;
            string name = _currentAmbience switch
            {
                AmbienceTrack.WinterWind => "node_glacier",
                AmbienceTrack.JungleNight => "node_canopy",
                AmbienceTrack.DesertWind or AmbienceTrack.Caldera => "node_basalt",
                AmbienceTrack.Astral => "node_eclipse",
                _ => "node_spring"
            };
            _biomeResponse.clip = Load(name);
            if (_biomeResponse.clip != null) _biomeResponse.Play();
        }

        internal void SetBattlePaused(bool paused)
        {
            if (_battlePaused == paused) return;
            _battlePaused = paused;
            ApplyPlaybackPause();
        }

        private void OnApplicationPause(bool paused)
        {
            _inBackground = paused;
            ApplyPlaybackPause();
        }

        private void ApplyPlaybackPause()
        {
            bool pause = _battlePaused || _inBackground;
            PauseChannel(_musicA, pause);
            PauseChannel(_musicB, pause);
            PauseChannel(_ambienceA, pause);
            PauseChannel(_ambienceB, pause);
            PauseChannel(_biomeResponse, pause);
            foreach (var source in _sfxPool) PauseChannel(source, pause);
            foreach (var source in _uiPool) PauseChannel(source, _inBackground);
        }

        private static void PauseChannel(AudioSource source, bool pause)
        {
            if (source == null) return;
            if (pause) source.Pause();
            else source.UnPause();
        }

        private bool PassCooldown(string clipName, float minCooldown)
        {
            if (minCooldown <= 0f) return true;
            float now = Time.unscaledTime;
            if (_lastPlayedAt.TryGetValue(clipName, out float prev) && now - prev < minCooldown)
                return false;
            _lastPlayedAt[clipName] = now;
            return true;
        }

        public void PlayUi(string clipName, float volumeScale = 0.72f, float pitchJitter = 0.03f)
        {
            if (_inBackground || Muted || MasterVolume <= 0.001f || SfxVolume <= 0.001f) return;
            if (!PassCooldown(clipName, 0.03f)) return;
            AudioClip clip = Load(clipName);
            if (clip == null) return;
            AudioSource src = _uiPool[_uiCursor++ % _uiPool.Length];
            src.pitch = pitchJitter > 0f ? 1f + (2f * (float)_pitchRandom.NextDouble() - 1f) * pitchJitter : 1f;
            src.volume = MasterVolume * SfxVolume * Mathf.Clamp(volumeScale, 0.1f, 1.2f);
            src.PlayOneShot(clip);
        }

        public void PlaySfx(string clipName, float volumeScale = 1f, float pitchJitter = 0.05f, float minCooldown = 0.025f)
        {
            if (_inBackground || _battlePaused || Muted || MasterVolume <= 0.001f || SfxVolume <= 0.001f) return;
            if (!PassCooldown(clipName, minCooldown)) return;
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
                "capi_archer" or "coati" => "sfx_bow_shoot",
                "capi_pyro" or "fenec" or "iguana" or "erizo" => "sfx_fire_cast",
                "capi_frost" or "nutria_marina" or "liebre_artica" or "buho_nival" or "ajolote" => "sfx_frost_cast",
                "capi_wind_totem" or "panda_rojo" => "sfx_fruit_link",
                "capi_alchemist" or "mapache" or "tortuga" => "sfx_firefly_catch",
                "capi_lightning" or "colibri" or "tejon" => "sfx_lightning",
                "capi_seismic_golem" or "armadillo" or "bisonte" or "panda_gigante" => "sfx_earth_slam",
                "capi_solar_valkyrie" or "lince" => "sfx_solar_strike",
                _ => "sfx_bow_shoot"
            };
            PlaySfx(clip, 0.54f, 0.08f, minCooldown: 0.055f);
        }
    }
}
