using System.Collections.Generic;
using UnityEngine;

namespace SuperBeetBoy
{
    public enum SfxType
    {
        Jump,
        Stomp,
        Coin,
        Gem,
        PowerUp,
        Whip,
        Fireball,
        Dash,
        Drill,
        Cape,
        Spring,
        GateUnlock,
        Hurt,
        BossHit,
        Victory,
        BlockBump,
        DialogueBlip
    }

    /// <summary>
    /// Procedural retro-HD FM/chiptune synthesizer producing catchy biome music loops
    /// and crisp, non-clipping platformer SFX purely in C# (zero external audio files needed).
    /// </summary>
    public class AudioSynthEngine : MonoBehaviour
    {
        private const int SampleRate = 22050;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private readonly Dictionary<SfxType, AudioClip> _sfxClips = new Dictionary<SfxType, AudioClip>();
        private readonly Dictionary<BiomeMusicMood, AudioClip> _musicClips = new Dictionary<BiomeMusicMood, AudioClip>();
        private readonly Dictionary<SfxType, float> _lastPlayedTime = new Dictionary<SfxType, float>();

        private BiomeMusicMood _currentMood = (BiomeMusicMood)(-1);
        private bool _muted;
        private float _musicVolume = 0.28f;
        private float _sfxVolume = 0.55f;

        public bool IsMuted => _muted;
        public float MusicVolume => _musicVolume;
        public float SfxVolume => _sfxVolume;

        public void Initialize()
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.volume = _musicVolume;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = _sfxVolume;

            BuildAllSfx();
        }

        public void SetMuted(bool muted)
        {
            _muted = muted;
            if (_musicSource != null) _musicSource.mute = muted;
            if (_sfxSource != null) _sfxSource.mute = muted;
        }

        public void SetVolumes(float musicVol, float sfxVol)
        {
            _musicVolume = Mathf.Clamp01(musicVol);
            _sfxVolume = Mathf.Clamp01(sfxVol);
            if (_musicSource != null) _musicSource.volume = _musicVolume;
            if (_sfxSource != null) _sfxSource.volume = _sfxVolume;
        }

        public void PlayMusic(BiomeMusicMood mood)
        {
            if (_musicSource == null || mood == _currentMood) return;
            _currentMood = mood;
            AudioClip clip = GetMusicClip(mood);
            if (clip != null)
            {
                _musicSource.clip = clip;
                _musicSource.loop = mood != BiomeMusicMood.VictoryFanfare;
                _musicSource.Play();
            }
        }

        public void PlaySfx(SfxType sfx, float pitchOffset = 0f, float volumeScale = 1f)
        {
            if (_muted || _sfxSource == null) return;
            float now = Time.unscaledTime;
            if (_lastPlayedTime.TryGetValue(sfx, out float last) && now - last < 0.045f)
                return;
            _lastPlayedTime[sfx] = now;

            if (_sfxClips.TryGetValue(sfx, out AudioClip clip) && clip != null)
            {
                _sfxSource.pitch = Mathf.Clamp(1f + pitchOffset + Random.Range(-0.03f, 0.03f), 0.7f, 1.5f);
                _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
            }
        }

        private void BuildAllSfx()
        {
            _sfxClips[SfxType.Jump] = MakeSweep("sfx_jump", 0.14f, 240f, 640f, 0.35f, false);
            _sfxClips[SfxType.Stomp] = MakeSweep("sfx_stomp", 0.13f, 480f, 150f, 0.45f, true);
            _sfxClips[SfxType.Coin] = MakeTwoTone("sfx_coin", 0.18f, 987.77f, 1318.51f, 0.32f);
            _sfxClips[SfxType.Gem] = MakeArpeggio("sfx_gem", new[] { 659f, 880f, 1174f, 1568f }, 0.055f, 0.34f);
            _sfxClips[SfxType.PowerUp] = MakeArpeggio("sfx_powerup", new[] { 392f, 494f, 587f, 784f, 988f, 1175f }, 0.07f, 0.38f);
            _sfxClips[SfxType.Whip] = MakeNoiseSweep("sfx_whip", 0.14f, 900f, 220f, 0.38f);
            _sfxClips[SfxType.Fireball] = MakeNoiseSweep("sfx_fire", 0.16f, 520f, 140f, 0.34f);
            _sfxClips[SfxType.Dash] = MakeNoiseSweep("sfx_dash", 0.20f, 640f, 260f, 0.40f);
            _sfxClips[SfxType.Drill] = MakeSweep("sfx_drill", 0.16f, 130f, 220f, 0.32f, true);
            _sfxClips[SfxType.Cape] = MakeNoiseSweep("sfx_cape", 0.18f, 340f, 680f, 0.30f);
            _sfxClips[SfxType.Spring] = MakeSweep("sfx_spring", 0.22f, 220f, 920f, 0.40f, false);
            _sfxClips[SfxType.GateUnlock] = MakeArpeggio("sfx_gate", new[] { 330f, 440f, 554f, 659f, 880f }, 0.085f, 0.42f);
            _sfxClips[SfxType.Hurt] = MakeSweep("sfx_hurt", 0.22f, 320f, 95f, 0.46f, true);
            _sfxClips[SfxType.BossHit] = MakeSweep("sfx_bosshit", 0.24f, 420f, 85f, 0.48f, true);
            _sfxClips[SfxType.Victory] = MakeArpeggio("sfx_victory", new[] { 523f, 659f, 784f, 1046f, 784f, 1046f, 1318f }, 0.10f, 0.42f);
            _sfxClips[SfxType.BlockBump] = MakeSweep("sfx_bump", 0.09f, 200f, 110f, 0.40f, true);
            _sfxClips[SfxType.DialogueBlip] = MakeSweep("sfx_blip", 0.045f, 540f, 620f, 0.18f, false);
        }

        private struct MusicRecipe
        {
            public string name; public float bpm; public int[] lead, bass;
            public MusicRecipe(string n, float b, int[] l, int[] ba) { name = n; bpm = b; lead = l; bass = ba; }
        }

        // Catchy 8-bar retro loops with lead + warm bass harmony. Synthesised on first use (Stage 4: boot cost),
        // so the title screen only pays for the loops it actually plays.
        private static readonly Dictionary<BiomeMusicMood, MusicRecipe> MusicRecipes = new Dictionary<BiomeMusicMood, MusicRecipe>
        {
            { BiomeMusicMood.GardenCheer, new MusicRecipe("bgm_garden", 136f, new[] { 60, 64, 67, 72, 71, 67, 64, 67, 65, 69, 72, 74, 72, 69, 67, 64 }, new[] { 48, 48, 55, 55, 53, 53, 55, 55 }) },
            { BiomeMusicMood.CavernGroove, new MusicRecipe("bgm_cavern", 112f, new[] { 57, 60, 64, 62, 60, 57, 55, 57, 60, 64, 67, 64, 62, 60, 57, 52 }, new[] { 45, 45, 48, 48, 43, 43, 45, 45 }) },
            { BiomeMusicMood.AquaticWaltz, new MusicRecipe("bgm_aquatic", 98f, new[] { 64, 67, 71, 74, 71, 67, 69, 72, 76, 74, 71, 67, 64, 67, 69, 64 }, new[] { 52, 55, 57, 55, 48, 52, 55, 52 }) },
            { BiomeMusicMood.HauntedManor, new MusicRecipe("bgm_haunted", 104f, new[] { 62, 65, 68, 65, 62, 61, 64, 67, 69, 68, 65, 62, 61, 64, 62, 57 }, new[] { 50, 49, 50, 45, 46, 45, 49, 50 }) },
            { BiomeMusicMood.VolcanoDrive, new MusicRecipe("bgm_volcano", 148f, new[] { 52, 55, 58, 57, 55, 52, 58, 60, 62, 60, 58, 55, 57, 55, 52, 50 }, new[] { 40, 40, 43, 43, 45, 43, 42, 40 }) },
            { BiomeMusicMood.SkySoar, new MusicRecipe("bgm_sky", 128f, new[] { 67, 71, 74, 79, 76, 74, 71, 74, 72, 76, 79, 81, 79, 76, 74, 71 }, new[] { 55, 55, 52, 52, 48, 48, 50, 55 }) },
            { BiomeMusicMood.CitadelBoss, new MusicRecipe("bgm_boss", 162f, new[] { 57, 60, 63, 64, 63, 60, 65, 64, 62, 60, 59, 62, 64, 67, 69, 64 }, new[] { 45, 45, 44, 44, 43, 43, 41, 40 }) },
            { BiomeMusicMood.VictoryFanfare, new MusicRecipe("bgm_victory", 132f, new[] { 60, 64, 67, 72, 76, 79, 76, 72, 74, 77, 81, 84, 79, 76, 72, 72 }, new[] { 48, 52, 55, 55, 53, 57, 55, 48 }) },
        };

        private AudioClip GetMusicClip(BiomeMusicMood mood)
        {
            if (_musicClips.TryGetValue(mood, out AudioClip clip) && clip != null) return clip;
            if (!MusicRecipes.TryGetValue(mood, out MusicRecipe r)) return null;
            clip = BuildMelodyLoop(r.name, r.bpm, r.lead, r.bass);
            _musicClips[mood] = clip;
            return clip;
        }

        /// <summary>Synthesises every music loop now (quality checks / tests).</summary>
        public void BuildAllMusic()
        {
            foreach (BiomeMusicMood m in MusicRecipes.Keys) GetMusicClip(m);
        }

        public bool VerifyAudioQuality(out string report)
        {
            float maxPeak = 0f;
            BuildAllMusic();
            int totalClips = _sfxClips.Count + _musicClips.Count;
            foreach (KeyValuePair<SfxType, AudioClip> kv in _sfxClips)
            {
                if (!CheckClipClean(kv.Value, ref maxPeak, out string err))
                {
                    report = $"SFX {kv.Key}: {err}";
                    return false;
                }
            }
            foreach (KeyValuePair<BiomeMusicMood, AudioClip> kv in _musicClips)
            {
                if (!CheckClipClean(kv.Value, ref maxPeak, out string err))
                {
                    report = $"Music {kv.Key}: {err}";
                    return false;
                }
            }
            report = $"AudioSynth verified {totalClips} clips (peak={maxPeak:F3}, zero clipping, zero NaNs).";
            return true;
        }

        private static bool CheckClipClean(AudioClip clip, ref float maxPeak, out string error)
        {
            error = null;
            if (clip == null || clip.samples <= 0) { error = "null/empty"; return false; }
            float[] buf = new float[clip.samples];
            clip.GetData(buf, 0);
            float localMax = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                float v = buf[i];
                if (float.IsNaN(v) || float.IsInfinity(v)) { error = "NaN/Inf sample"; return false; }
                float a = Mathf.Abs(v);
                if (a > localMax) localMax = a;
            }
            if (localMax < 0.01f) { error = "silent clip"; return false; }
            if (localMax > 0.96f) { error = $"clipping peak={localMax:F3}"; return false; }
            if (localMax > maxPeak) maxPeak = localMax;
            return true;
        }

        private static float SoftLimit(float x) => (float)(System.Math.Tanh(x * 1.15) * 0.82);

        private static float MidiToHz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        private static AudioClip BuildMelodyLoop(string clipName, float bpm, int[] leadMidi, int[] bassMidi)
        {
            float stepSec = 60f / bpm * 0.5f;
            int steps = leadMidi.Length;
            float totalSec = steps * stepSec;
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(totalSec * SampleRate));
            float[] data = new float[totalSamples];
            int seamSamples = Mathf.Min(256, totalSamples / 16);

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                int step = Mathf.Min(steps - 1, Mathf.FloorToInt(t / stepSec));
                float localT = t - step * stepSec;
                float env = Mathf.Clamp01(localT / 0.012f) * Mathf.Exp(-localT * 4.0f);

                // Voice 1: SNES-warm pulse-sine lead
                float leadHz = MidiToHz(leadMidi[step]);
                float ph = t * leadHz * Mathf.PI * 2f;
                float lead = (Mathf.Sin(ph) * 0.58f + Mathf.Sign(Mathf.Sin(ph)) * 0.22f + Mathf.Sin(ph * 2f) * 0.14f) * env * 0.34f;

                // Voice 2: Soft fifth harmony pad
                float harmHz = MidiToHz(leadMidi[step] - 5);
                float harm = Mathf.Sin(t * harmHz * Mathf.PI * 2f) * env * 0.12f;

                // Voice 3: Warm triangle bassline
                int bassStep = (step / 2) % bassMidi.Length;
                float bassHz = MidiToHz(bassMidi[bassStep]);
                float bph = t * bassHz;
                float tri = 2f * Mathf.Abs(2f * (bph - Mathf.Floor(bph + 0.5f))) - 1f;
                float bass = tri * 0.26f;

                // Voice 4: Soft retro kick pulse on downbeats
                float kick = (step % 4 == 0 && localT < 0.06f)
                    ? Mathf.Sin(localT * (140f - localT * 1100f) * Mathf.PI * 2f) * (1f - localT / 0.06f) * 0.18f
                    : 0f;

                float sample = SoftLimit(lead + harm + bass + kick);

                // Zero-click loop seam envelope at start/end
                if (i < seamSamples) sample *= (i / (float)seamSamples);
                else if (i > totalSamples - seamSamples) sample *= ((totalSamples - i) / (float)seamSamples);

                data[i] = sample;
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeSweep(string name, float dur, float f0, float f1, float amp, bool square)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float hz = Mathf.Lerp(f0, f1, u);
                phase += hz / SampleRate * Mathf.PI * 2f;
                float env = (1f - u) * Mathf.Clamp01(u * 25f);
                float wave = square ? (Mathf.Sin(phase) >= 0f ? 0.8f : -0.8f) : Mathf.Sin(phase);
                data[i] = wave * env * amp;
            }
            AudioClip c = AudioClip.Create(name, n, 1, SampleRate, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeTwoTone(string name, float dur, float f0, float f1, float amp)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[n];
            int split = n / 3;
            for (int i = 0; i < n; i++)
            {
                float hz = i < split ? f0 : f1;
                float u = i / (float)n;
                float env = Mathf.Exp(-u * 3.5f);
                float ph = i / (float)SampleRate * hz * Mathf.PI * 2f;
                data[i] = (Mathf.Sin(ph) * 0.7f + Mathf.Sin(ph * 2f) * 0.3f) * env * amp;
            }
            AudioClip c = AudioClip.Create(name, n, 1, SampleRate, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeArpeggio(string name, float[] freqs, float noteDur, float amp)
        {
            int noteSamples = Mathf.Max(1, Mathf.RoundToInt(noteDur * SampleRate));
            int n = noteSamples * freqs.Length;
            float[] data = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                float hz = freqs[k];
                for (int j = 0; j < noteSamples; j++)
                {
                    float u = j / (float)noteSamples;
                    float env = Mathf.Clamp01(u * 18f) * Mathf.Exp(-u * 2.4f);
                    float ph = j / (float)SampleRate * hz * Mathf.PI * 2f;
                    data[k * noteSamples + j] = (Mathf.Sin(ph) * 0.65f + Mathf.Sign(Mathf.Sin(ph)) * 0.25f) * env * amp;
                }
            }
            AudioClip c = AudioClip.Create(name, n, 1, SampleRate, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeNoiseSweep(string name, float dur, float f0, float f1, float amp)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[n];
            uint rng = 2463534242u;
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                rng ^= rng << 13;
                rng ^= rng >> 17;
                rng ^= rng << 5;
                float noise = ((rng & 0xFFFF) / 32768f) - 1f;
                float u = i / (float)n;
                float hz = Mathf.Lerp(f0, f1, u);
                phase += hz / SampleRate * Mathf.PI * 2f;
                float env = Mathf.Clamp01(u * 20f) * (1f - u);
                data[i] = (noise * 0.45f + Mathf.Sin(phase) * 0.55f) * env * amp;
            }
            AudioClip c = AudioClip.Create(name, n, 1, SampleRate, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
