using System;
using System.Linq;
using CapyMergeDefense.Audio;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.PlayMode
{
    public sealed class BiomeAudioPlaytest
    {
        private readonly string[] _volumeKeys = { "CAPY_VOL_MASTER", "CAPY_VOL_MUSIC", "CAPY_VOL_SFX", "CAPY_VOL_AMBIENCE" };
        private float?[] _oldVolumes;
        private int? _oldMute;
        private bool _oldMotion, _motionKeyExisted;
        private UnityEngine.Random.State _oldRandom;
        private GameObject _root;
        private PortraitMatch _game;
        private CapyAudioManager _audio;
        private string _saveKey;

        [SetUp]
        public void SetUp()
        {
            _oldRandom = UnityEngine.Random.state;
            _oldVolumes = _volumeKeys.Select(k => PlayerPrefs.HasKey(k) ? (float?)PlayerPrefs.GetFloat(k) : null).ToArray();
            _oldMute = PlayerPrefs.HasKey("CAPY_SOUND_OFF") ? (int?)PlayerPrefs.GetInt("CAPY_SOUND_OFF") : null;
            _motionKeyExisted = PlayerPrefs.HasKey("CAPY_REDUCED_MOTION");
            _oldMotion = PortraitMatch.IsReducedMotionPreferred;
            _root = new GameObject("Landscape audio QA");
            _root.SetActive(false);
            var store = _root.AddComponent<SaveAndBackendSyncService>();
            store.StorageKey = _saveKey = "CAPY_AUDIO_QA_" + Guid.NewGuid().ToString("N");
            _game = _root.AddComponent<PortraitMatch>();
            _root.SetActive(true);
            for (int i = 0; i < 45; i++) _game.AdvanceIntro(.1f);
            Press("Continuar como invitado");
            var profile = store.LoadLocal();
            profile.chapter = 41;
            profile.tutorialSeen = true;
            profile.starterPending = false;
            store.SaveLocal(profile);
            _game.SendMessage("LoadProfile");
            _audio = _root.GetComponent<CapyAudioManager>();
            _audio.SetMuted(false);
            _audio.SetVolumes(.8f, .5f, .4f, .25f);
            _audio.AdvanceFades(1f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            UnityEngine.Random.state = _oldRandom;
            PortraitMatch.SetReducedMotionPreference(_oldMotion);
            if (!_motionKeyExisted) PlayerPrefs.DeleteKey("CAPY_REDUCED_MOTION");
            if (_oldMute.HasValue) PlayerPrefs.SetInt("CAPY_SOUND_OFF", _oldMute.Value);
            else PlayerPrefs.DeleteKey("CAPY_SOUND_OFF");
            for (int i = 0; i < _volumeKeys.Length; i++)
            {
                if (_oldVolumes[i].HasValue) PlayerPrefs.SetFloat(_volumeKeys[i], _oldVolumes[i].Value);
                else PlayerPrefs.DeleteKey(_volumeKeys[i]);
            }
            PlayerPrefs.DeleteKey(_saveKey);
            PlayerPrefs.DeleteKey(_saveKey + "_backup");
            PlayerPrefs.Save();
        }

        [TestCase(1, "battle", "forest_stream", "spring")]
        [TestCase(9, "winter", "winter_wind", "glacier")]
        [TestCase(17, "jungle", "jungle_night", "canopy")]
        [TestCase(25, "basalt", "caldera", "basalt")]
        [TestCase(33, "eclipse", "astral", "eclipse")]
        [TestCase(41, "battle", "forest_stream", "spring")]
        public void EnterActivateAndLeaveCampaignBiome(int stage, string score, string bed, string gesture)
        {
            _game.StartModeForTest(PortraitMatch.DefenseMode.Campaign, stage);
            Assert.IsTrue(_game.IsPlaying);
            _audio.AdvanceFades(1f);
            CheckBed(score, bed);
            Assert.IsFalse(_game.TriggerBiomeInteractiveNode(), "Opening cooldown");
            for (int i = 0; i < 85; i++) _game.AdvanceMatch(.05f);
            Assert.IsTrue(_game.TriggerBiomeInteractiveNode());
            AudioSource response = _audio.transform.Find("Biome response").GetComponent<AudioSource>();
            Assert.AreEqual("node_" + gesture, response.clip?.name);
            Assert.AreEqual("Ambience", response.outputAudioMixerGroup.name);
            Assert.That(response.volume, Is.EqualTo(.8f * .25f * .83f).Within(.001f));
            Assert.IsFalse(_game.TriggerBiomeInteractiveNode(), "Repeat tap during recharge");
            _game.FinishMatchForTest(false);
            _audio.AdvanceFades(1f);
            CheckBed("refuge", "forest_stream");
            Assert.IsNull(response.clip);
        }

        [Test]
        public void ReturningFromTelephonePreservesThePlayersPauseAndVolumeSettings()
        {
            PortraitMatch.SetReducedMotionPreference(true);
            _game.StartModeForTest(PortraitMatch.DefenseMode.Campaign, 9);
            _audio.AdvanceFades(.12f);
            AudioSource ice = ActiveLoop("amb_winter_wind");
            float partial = ice.volume;
            Assert.That(partial, Is.GreaterThan(0f).And.LessThan(.2f));
            Press("Pausa");
            _root.SendMessage("OnApplicationPause", true);
            _audio.AdvanceFades(1f);
            _root.SendMessage("OnApplicationPause", false);
            _audio.AdvanceFades(1f);
            Assert.AreEqual(partial, ice.volume);
            Press("Continuar");
            _audio.AdvanceFades(1f);
            CheckBed("winter", "winter_wind");
            var response = _audio.transform.Find("Biome response").GetComponent<AudioSource>();
            _audio.SetMuted(true);
            _audio.SoundBiomeNode();
            Assert.That(ice.volume, Is.Zero);
            Assert.IsNull(response.clip);
            _audio.SetMuted(false);
            _audio.SetVolumes(.8f, .5f, .4f, 0f);
            _audio.SoundBiomeNode();
            Assert.IsNull(response.clip);
            Assert.That(ActiveLoop("bgm_winter").volume, Is.EqualTo(.4f).Within(.001f));
            _audio.SetVolumes(.8f, .5f, .4f, .25f);
            _audio.SoundBiomeNode();
            Assert.AreEqual("node_glacier", response.clip?.name);
            Assert.IsTrue(PortraitMatch.IsReducedMotionPreferred);
        }

        [Test]
        public void HordeBossHandsMusicBackToTheFollowingRegularWave()
        {
            _game.StartModeForTest(PortraitMatch.DefenseMode.Horde);
            _game.JumpToWaveForTest(5);
            _audio.AdvanceFades(1f);
            CheckBed("boss", "marsh");
            _game.JumpToWaveForTest(6);
            _audio.AdvanceFades(1f);
            CheckBed("battle", "marsh");
        }

        private void CheckBed(string score, string bed)
        {
            Assert.That(ActiveLoop("bgm_" + score).volume, Is.EqualTo(.4f).Within(.001f));
            Assert.That(ActiveLoop("amb_" + bed).volume, Is.EqualTo(.2f).Within(.001f));
            Assert.AreEqual(2, _audio.GetComponentsInChildren<AudioSource>().Count(s => s.loop && s.clip && s.volume > .001f));
        }

        private AudioSource ActiveLoop(string name) =>
            _audio.GetComponentsInChildren<AudioSource>().Single(s => s.loop && s.clip?.name == name && s.volume > .001f);

        private void Press(string name) =>
            _root.GetComponentsInChildren<Button>(true).Single(b => b.name == name && b.gameObject.activeInHierarchy).onClick.Invoke();
    }
}
