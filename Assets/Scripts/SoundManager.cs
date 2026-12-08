using System.Collections.Generic;
using UnityEngine;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Every voice key below is a "voiceover_title" row in AudioXL/Melt the Ice - Audio Script.xlsx;
    /// RuntimeAudioLoader looks clips up by that exact string. Play* methods return the clip length
    /// (or -1 when missing) so callers can pace the game. All calls are safe without RuntimeAudioLoader
    /// (e.g. when the gameplay scene is opened directly in the editor).
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        [SerializeField] private AudioMapper audioMapper;
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private SFXData[] sfxData;

        public enum SfxType { None, Click, PaddleBounce, WallTap, BumperKnock, IceHit, IceMelt, Latch, Switch, Miss, Launch, Gate, Cheer, Confetti }

        [System.Serializable]
        public class SFXData
        {
            public SfxType type;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
        }

        // A line that plays on the first event, then only every Nth event and never inside the cooldown.
        private class VoiceThrottle
        {
            private readonly int every;
            private readonly float cooldown;
            private int count;
            private float last = -100f;
            public VoiceThrottle(int every, float cooldown) { this.every = every; this.cooldown = cooldown; }
            public bool Due()
            {
                bool due = count++ % every == 0 && Time.time - last >= cooldown;
                if (due) last = Time.time;
                return due;
            }
            public void Reset() { count = 0; last = -100f; }
        }

        private readonly VoiceThrottle meltThrottle = new VoiceThrottle(2, 5f);
        private readonly VoiceThrottle thickThrottle = new VoiceThrottle(2, 6f);
        private readonly VoiceThrottle missThrottle = new VoiceThrottle(2, 8f);
        private readonly VoiceThrottle cueThrottle = new VoiceThrottle(1, 12f);
        private readonly VoiceThrottle latchThrottle = new VoiceThrottle(1, 3f);
        private readonly List<int> sfxMatches = new List<int>();
        private readonly Dictionary<SfxType, int> lastSfx = new Dictionary<SfxType, int>();
        private readonly Dictionary<SfxType, float> lastSfxTime = new Dictionary<SfxType, float>();
        private readonly Dictionary<string[], int> lastPick = new Dictionary<string[], int>();

        public void ResetThrottles()
        {
            meltThrottle.Reset(); thickThrottle.Reset(); missThrottle.Reset(); cueThrottle.Reset(); latchThrottle.Reset();
        }

        #region Music + SFX
        public void PlayBGM()
        {
            if (bgmSource == null || bgmSource.clip == null || bgmSource.isPlaying) return;
            bgmSource.Play();
        }
        public void StopBGM() { if (bgmSource != null) bgmSource.Stop(); }

        // A type may have several entries; one is picked at random, never the same twice in a row.
        // The same SFX never stacks inside 60 ms (a ball sliding along two blocks).
        public void PlaySFX(SfxType type)
        {
            if (sfxSource == null || sfxData == null || type == SfxType.None) return;
            if (lastSfxTime.TryGetValue(type, out float t) && Time.unscaledTime - t < 0.06f) return;
            lastSfxTime[type] = Time.unscaledTime;
            sfxMatches.Clear();
            for (int i = 0; i < sfxData.Length; i++)
                if (sfxData[i] != null && sfxData[i].type == type && sfxData[i].clip != null) sfxMatches.Add(i);
            if (sfxMatches.Count == 0) return;
            lastSfx.TryGetValue(type, out int last);
            int pick = sfxMatches[Random.Range(0, sfxMatches.Count)];
            if (sfxMatches.Count > 1 && pick == last)
                pick = sfxMatches[(sfxMatches.IndexOf(pick) + 1) % sfxMatches.Count];
            lastSfx[type] = pick;
            sfxSource.PlayOneShot(sfxData[pick].clip, sfxData[pick].volume);
        }
        #endregion

        #region Voice
        private static RuntimeAudioLoader Loader => RuntimeAudioLoader.Instance;

        public bool IsVoicePlaying => Loader != null && Loader._commonAudioSource != null && Loader._commonAudioSource.isPlaying;

        public void StopVoice()
        {
            if (Loader != null) Loader.StopCommonAudioSource();
        }

        private float Play(string key)
        {
            if (Loader == null || string.IsNullOrEmpty(key)) return -1f;
            return Loader.PlayRuntimeAudio(key);
        }

        private float PlayRandom(string[] keys)
        {
            if (keys == null || keys.Length == 0) return -1f;
            lastPick.TryGetValue(keys, out int last);
            int pick = Random.Range(0, keys.Length);
            if (keys.Length > 1 && pick == last) pick = (pick + 1) % keys.Length;
            lastPick[keys] = pick;
            return Play(keys[pick]);
        }

        // Low-priority lines never cut a line that is already playing.
        private float PlayIfQuiet(string[] keys) => IsVoicePlaying ? -1f : PlayRandom(keys);
        private float PlayIfQuiet(string key) => IsVoicePlaying ? -1f : Play(key);

        public float PlayIntroSlide(int slideIndex)
        {
            if (slideIndex < 0 || slideIndex >= audioMapper.introSlides.Length) return -1f;
            return Play(audioMapper.introSlides[slideIndex]);
        }

        // Ending story, after the last rescue.
        public float PlayOutroSlide(int slideIndex)
        {
            if (slideIndex < 0 || slideIndex >= audioMapper.outroSlides.Length) return -1f;
            return Play(audioMapper.outroSlides[slideIndex]);
        }

        // One merged line per level: the story beat + the objective. Never says a level number.
        public float PlayLevelIntro(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= audioMapper.levelIntros.Length) return -1f;
            return Play(audioMapper.levelIntros[levelIndex]);
        }

        public float PlayFirstCatch() => Play(audioMapper.firstCatch);
        public float PlayMelt() => meltThrottle.Due() ? PlayIfQuiet(audioMapper.melt) : -1f;
        public float PlayThickHit() => thickThrottle.Due() ? PlayIfQuiet(audioMapper.thickHit) : -1f;
        // Last heart lost: "Oh no! Let's try rescuing the toy again!" (one of several).
        public float PlayOutOfLives() { StopVoice(); return PlayRandom(audioMapper.levelLose); }
        // Level won, as the win pop-up opens (after the rescue line): "Yay! You rescued the toy!" (one of several).
        public float PlayLevelWin() { StopVoice(); return PlayRandom(audioMapper.levelWin); }
        public float PlayMiss() => missThrottle.Due() ? PlayIfQuiet(audioMapper.miss) : -1f;
        public float PlayAimCue() => cueThrottle.Due() ? PlayIfQuiet(audioMapper.aimCue) : -1f;
        public float PlayLatchOpen() => latchThrottle.Due() ? PlayRandom(audioMapper.latchOpen) : -1f;
        public float PlayDividerOpen() => Play(audioMapper.dividerOpen);
        public float PlaySwitchExposed() => Play(audioMapper.switchExposed);
        public float PlaySwitchOn() => PlayRandom(audioMapper.switchOn);
        public float PlayRescue(ToyType toy) => Play(RescueKey(toy));
        public float PlayMedal(bool final) => Play(final ? audioMapper.medalChampion : audioMapper.medalToyRescue);
        // Shared Playschool lines (common audio, not in this game's sheet).
        public void PlayTimeUp() { if (Loader != null) Loader.PlaytimesupAudioClip(); }

        private string RescueKey(ToyType toy)
        {
            switch (toy)
            {
                case ToyType.Penguin: return audioMapper.rescuePenguin;
                case ToyType.Teddy: return audioMapper.rescueTeddy;
                case ToyType.Rocket: return audioMapper.rescueRocket;
                case ToyType.Yoyo: return audioMapper.rescueYoyo;
                default: return null;
            }
        }
        #endregion
    }

    [System.Serializable]
    public class AudioMapper
    {
        public string[] introSlides = { "slide1", "slide2", "slide3", "slide4" };
        public string[] outroSlides = { "outro1", "outro2", "outro3" };
        public string[] levelIntros = { "levelintro1", "levelintro2", "levelintro3", "levelintro4", "levelintro5",
                                        "levelintro6", "levelintro7", "levelintro8", "levelintro9", "levelintro10" };
        public string firstCatch = "firstcatch";
        public string[] melt = { "melt1", "melt2", "melt3", "melt4", "melt5", "melt6" };
        public string[] thickHit = { "thick1", "thick2", "thick3" };
        public string[] miss = { "miss1", "miss2", "miss3", "miss4" };
        public string[] levelWin = { "levelwin1", "levelwin2", "levelwin3", "levelwin4" };
        public string[] levelLose = { "levellose1", "levellose2", "levellose3" };
        public string[] aimCue = { "aimcue1", "aimcue2" };
        public string[] latchOpen = { "latch1", "latch2" };
        public string dividerOpen = "divideropen";
        public string switchExposed = "switchexposed";
        public string[] switchOn = { "switchon1", "switchon2" };
        public string rescuePenguin = "rescue_penguin";
        public string rescueTeddy = "rescue_teddy";
        public string rescueRocket = "rescue_rocket";
        public string rescueYoyo = "rescue_yoyo";
        public string medalToyRescue = "medal_toyrescue";
        public string medalChampion = "medal_champion";
    }
}
