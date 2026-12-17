using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Cozy multi-voice acoustic SFX + meadow breeze + dynamic rain ambience + gentle electric van hum.
    /// </summary>
    public class CozyAudio : MonoBehaviour
    {
        public static CozyAudio Instance { get; private set; }
        public bool IsMuted { get; private set; }

        private const int SampleRate = 44100;
        private AudioSource[] _sfxVoices;
        private int _nextVoice;
        private AudioSource _breezeSource;
        private AudioSource _rainSource;
        private AudioSource _motorSource;
        private AudioSource _tireSurfaceSource;
        private AudioSource _bgmSource;
        private AudioSource _natureOneShotSource;

        private AudioClip _gatherClip;
        private AudioClip _placeClip;
        private AudioClip _harvestClip;
        private AudioClip _switchClip;
        private AudioClip _breezeClip;
        private AudioClip _rainClip;
        private AudioClip _motorClip;
        private AudioClip _guitarBgmClip;
        private AudioClip _birdChirpClip;
        private AudioClip _cricketClip;
        private float _natureTimer = 3.5f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _sfxVoices = new AudioSource[4];
            for (int i = 0; i < _sfxVoices.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.volume = 0.5f;
                _sfxVoices[i] = s;
            }

            _breezeSource = CreateLoopSource(0.11f);
            _rainSource = CreateLoopSource(0f);
            _motorSource = CreateLoopSource(0f);
            _tireSurfaceSource = CreateLoopSource(0f);
            _bgmSource = CreateLoopSource(0.12f);
            _natureOneShotSource = gameObject.AddComponent<AudioSource>();
            _natureOneShotSource.playOnAwake = false;
            _natureOneShotSource.volume = 0.22f;

            GenerateClips();
            _breezeSource.clip = _breezeClip;
            _breezeSource.Play();

            _rainSource.clip = _rainClip;
            _rainSource.Play();

            _motorSource.clip = _motorClip;
            _motorSource.Play();

            _tireSurfaceSource.clip = _rainClip; // Filtered noise reused for tire-on-gravel/water road texture
            _tireSurfaceSource.Play();

            _bgmSource.clip = _guitarBgmClip;
            _bgmSource.Play();
        }

        private AudioSource CreateLoopSource(float vol)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.volume = vol;
            return src;
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            for (int i = 0; i < _sfxVoices.Length; i++) _sfxVoices[i].mute = IsMuted;
            _breezeSource.mute = IsMuted;
            _rainSource.mute = IsMuted;
            _motorSource.mute = IsMuted;
            if (_tireSurfaceSource != null) _tireSurfaceSource.mute = IsMuted;
            if (_bgmSource != null) _bgmSource.mute = IsMuted;
            if (_natureOneShotSource != null) _natureOneShotSource.mute = IsMuted;
        }

        private void Update()
        {
            var gm = CozyGameManager.Instance;
            if (gm == null || IsMuted) return;

            // Dynamic cozy rain ambience + muffled rain-on-camper-roof resonance when inside van!
            bool isRaining = gm.Environment != null && gm.Environment.CurrentWeather == WeatherType.LightRain;
            bool insideShelter = gm.Mode == PlayMode.RoofBuilding || gm.Mode == PlayMode.Driving;
            float targetRain = isRaining ? (insideShelter ? 0.21f : 0.16f) : 0f;
            _rainSource.volume = Mathf.Lerp(_rainSource.volume, targetRain, Time.unscaledDeltaTime * 2.5f);
            _rainSource.pitch = Mathf.Lerp(_rainSource.pitch, insideShelter ? 0.72f : 1.0f, Time.unscaledDeltaTime * 3.0f);
            _breezeSource.volume = Mathf.Lerp(_breezeSource.volume, insideShelter ? 0.06f : 0.11f, Time.unscaledDeltaTime * 2.5f);

            // Periodic gentle morning birdsong or starry night crickets
            _natureTimer -= Time.unscaledDeltaTime;
            if (_natureTimer <= 0f && !isRaining)
            {
                bool isNight = gm.TimePreset == TimeOfDayPreset.StarryCamp;
                _natureTimer = isNight ? Random.Range(3.2f, 6.0f) : Random.Range(5.0f, 10.5f);
                _natureOneShotSource.pitch = Random.Range(0.92f, 1.12f);
                _natureOneShotSource.PlayOneShot(isNight ? _cricketClip : _birdChirpClip, isNight ? 0.14f : 0.20f);
            }

            // Gentle electric motor hum + surface tire noise (asphalt hum / gravel crunch / water splash)
            if (gm.Mode == PlayMode.Driving && gm.Van != null && Mathf.Abs(gm.Van.CurrentSpeed) > 0.4f)
            {
                float spd01 = gm.Van.NormalizedSpeed;
                _motorSource.pitch = Mathf.Lerp(0.85f, 1.45f, spd01);
                _motorSource.volume = Mathf.Lerp(_motorSource.volume, Mathf.Lerp(0.02f, 0.08f, spd01), Time.deltaTime * 6f);

                if (_tireSurfaceSource != null)
                {
                    var surf = gm.Van.CurrentSurface;
                    float surfVol = surf == TerrainSurfaceType.Asphalt ? 0.045f : (surf == TerrainSurfaceType.Water ? 0.16f : 0.10f);
                    float surfPitch = surf == TerrainSurfaceType.Asphalt ? 0.55f : (surf == TerrainSurfaceType.Water ? 1.35f : 0.92f);
                    _tireSurfaceSource.pitch = Mathf.Lerp(surfPitch * 0.85f, surfPitch * 1.15f, spd01);
                    _tireSurfaceSource.volume = Mathf.Lerp(_tireSurfaceSource.volume, surfVol * spd01, Time.deltaTime * 6f);
                }
            }
            else
            {
                _motorSource.volume = Mathf.Lerp(_motorSource.volume, 0f, Time.unscaledDeltaTime * 6f);
                if (_tireSurfaceSource != null)
                    _tireSurfaceSource.volume = Mathf.Lerp(_tireSurfaceSource.volume, 0f, Time.unscaledDeltaTime * 6f);
            }
        }

        private void GenerateClips()
        {
            _gatherClip = BuildClip("Gather", 0.22f, (t, dur) =>
            {
                float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 14f);
                float f = 523.25f;
                return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.22f) * env * 0.6f;
            });

            _placeClip = BuildClip("BuildPlace", 0.26f, (t, dur) =>
            {
                float knock = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(220f, 110f, t / dur) * t) * Mathf.Exp(-t * 28f) * 0.5f;
                float chime = Mathf.Sin(2f * Mathf.PI * 659.25f * t) * Mathf.Exp(-t * 12f) * 0.45f;
                return (knock + chime) * Mathf.Clamp01(t / 0.005f);
            });

            _harvestClip = BuildClip("Harvest", 0.34f, (t, dur) =>
            {
                float f = t < 0.14f ? 587.33f : 880f;
                float localT = t < 0.14f ? t : t - 0.14f;
                float env = Mathf.Clamp01(localT / 0.006f) * Mathf.Exp(-localT * 10f);
                return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.2f) * env * 0.55f;
            });

            _switchClip = BuildClip("ModeSwitch", 0.16f, (t, dur) =>
            {
                float env = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t * 18f);
                return Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(380f, 520f, t / dur) * t) * env * 0.42f;
            });

            // Meadow breeze loop
            int breezeN = SampleRate * 4;
            float[] bData = new float[breezeN];
            float lp = 0f;
            for (int i = 0; i < breezeN; i++)
            {
                float t = i / (float)SampleRate;
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                lp += 0.015f * (Random.Range(-0.4f, 0.4f) - lp);
                bData[i] = lp * swell * 0.85f;
            }
            _breezeClip = AudioClip.Create("MeadowBreeze", breezeN, 1, SampleRate, false);
            _breezeClip.SetData(bData, 0);

            // Soft cozy rain ambience loop
            int rainN = SampleRate * 3;
            float[] rData = new float[rainN];
            float lpRain = 0f;
            for (int i = 0; i < rainN; i++)
            {
                lpRain += 0.08f * (Random.Range(-0.5f, 0.5f) - lpRain);
                rData[i] = lpRain * 0.7f;
            }
            _rainClip = AudioClip.Create("CozyRain", rainN, 1, SampleRate, false);
            _rainClip.SetData(rData, 0);

            // Soft electric camper motor hum (110Hz integer cycles)
            int motorN = SampleRate;
            float[] mData = new float[motorN];
            for (int i = 0; i < motorN; i++)
            {
                float t = i / (float)SampleRate;
                mData[i] = (Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.2f) * 0.45f;
            }
            _motorClip = AudioClip.Create("ElectricMotor", motorN, 1, SampleRate, false);
            _motorClip.SetData(mData, 0);

            // Cozy fingerpicked acoustic guitar arpeggio loop (16 sec, Cmaj7 -> G6 -> Am7 -> Fmaj7)
            int bgmSec = 16;
            int bgmN = SampleRate * bgmSec;
            float[] gData = new float[bgmN];
            float[][] chords =
            {
                new[] { 130.81f, 196.00f, 246.94f, 329.63f, 246.94f, 196.00f, 329.63f, 392.00f }, // Cmaj7
                new[] { 196.00f, 246.94f, 329.63f, 392.00f, 329.63f, 246.94f, 392.00f, 493.88f }, // G6
                new[] { 220.00f, 261.63f, 329.63f, 392.00f, 329.63f, 261.63f, 392.00f, 523.25f }, // Am7
                new[] { 174.61f, 220.00f, 261.63f, 329.63f, 261.63f, 220.00f, 329.63f, 440.00f }  // Fmaj7
            };
            const float stepDur = 0.5f; // 32 notes over 16s
            for (int c = 0; c < 4; c++)
            {
                for (int n = 0; n < 8; n++)
                {
                    int startSample = Mathf.RoundToInt((c * 4f + n * stepDur) * SampleRate);
                    int noteLen = Mathf.RoundToInt(1.35f * SampleRate);
                    float freq = chords[c][n];
                    for (int k = 0; k < noteLen && startSample + k < bgmN; k++)
                    {
                        float lt = k / (float)SampleRate;
                        float env = Mathf.Clamp01(lt / 0.012f) * Mathf.Exp(-lt * 3.2f);
                        float sig = Mathf.Sin(2f * Mathf.PI * freq * lt) * 0.62f
                                  + Mathf.Sin(2f * Mathf.PI * freq * 2f * lt) * 0.24f * Mathf.Exp(-lt * 4.5f)
                                  + Mathf.Sin(2f * Mathf.PI * freq * 3f * lt) * 0.09f * Mathf.Exp(-lt * 7.0f);
                        gData[startSample + k] += sig * env * 0.28f;
                    }
                }
            }
            _guitarBgmClip = AudioClip.Create("CozyGuitarBGM", bgmN, 1, SampleRate, false);
            _guitarBgmClip.SetData(gData, 0);

            // Gentle morning forest birdsong double chirp
            _birdChirpClip = BuildClip("ForestBird", 0.42f, (t, dur) =>
            {
                float c1 = t < 0.14f ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1850f, 2650f, t / 0.14f) * t) * Mathf.Sin(Mathf.PI * t / 0.14f) : 0f;
                float c2 = (t > 0.20f && t < 0.36f) ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(2400f, 3100f, (t - 0.20f) / 0.16f) * t) * Mathf.Sin(Mathf.PI * (t - 0.20f) / 0.16f) : 0f;
                return (c1 + c2) * 0.32f;
            });

            // Soft night cricket trill
            _cricketClip = BuildClip("NightCricket", 0.55f, (t, dur) =>
            {
                float pulse = Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 16f * t));
                float env = Mathf.Sin(Mathf.PI * t / dur);
                return Mathf.Sin(2f * Mathf.PI * 4150f * t) * pulse * env * 0.18f;
            });
        }

        private static AudioClip BuildClip(string name, float duration, System.Func<float, float, float> gen)
        {
            int n = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Clamp(gen(t, duration), -0.9f, 0.9f);
            }
            var clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void PlayVoice(AudioClip clip, float vol, float pitch)
        {
            if (IsMuted || clip == null || _sfxVoices == null) return;
            var src = _sfxVoices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _sfxVoices.Length;
            src.pitch = pitch;
            src.volume = vol;
            src.clip = clip;
            src.Play();
        }

        public void PlayGather() => PlayVoice(_gatherClip, 0.55f, Random.Range(0.95f, 1.12f));
        public void PlayBuildPlace() => PlayVoice(_placeClip, 0.65f, Random.Range(0.96f, 1.06f));
        public void PlayHarvest() => PlayVoice(_harvestClip, 0.62f, 1f);
        public void PlayModeSwitch() => PlayVoice(_switchClip, 0.48f, 1f);
    }
}
