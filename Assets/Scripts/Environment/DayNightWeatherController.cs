using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyCamper
{
    public enum WeatherType
    {
        Sunny = 0,
        Cloudy = 1,
        LightRain = 2
    }

    /// <summary>
    /// Automatic day-night cycle (10 min full day) + 3 weather states (Sunny / Cloudy / LightRain)
    /// with lightweight rain particles and real solar/wind energy multipliers.
    /// </summary>
    public class DayNightWeatherController : MonoBehaviour
    {
        public float dayLengthSeconds = 600f;
        public float weatherChangeInterval = 95f;

        public TimeOfDayPreset CurrentPreset { get; private set; } = TimeOfDayPreset.MorningSun;
        public WeatherType CurrentWeather { get; private set; } = WeatherType.Sunny;

        public float SolarWeatherMult => CurrentWeather == WeatherType.Sunny ? 1.0f : (CurrentWeather == WeatherType.Cloudy ? 0.55f : 0.30f);
        public float WindWeatherMult => CurrentWeather == WeatherType.LightRain ? 1.40f : (CurrentWeather == WeatherType.Cloudy ? 1.15f : 1.0f);
        public bool IsDarkOrRainy => CurrentPreset != TimeOfDayPreset.MorningSun || CurrentWeather == WeatherType.LightRain;

        public string WeatherLabel => CurrentWeather switch
        {
            WeatherType.Cloudy => "⛅ 微陰",
            WeatherType.LightRain => "🌧 細雨",
            _ => "☀ 晴朗"
        };

        private Camera _cam;
        private Light _sunLight;
        private WorldBuilder _world;
        private CamperVanController _van;
        private ParticleSystem _rainParticles;
        private ParticleSystem _ambientMotes;
        private Material _motesMat;
        private Volume _postVolume;
        private Material _panoSkyMat;
        private Bloom _bloom;
        private ColorAdjustments _colorAdjust;
        private WhiteBalance _whiteBalance;
        private Vignette _vignette;
        private float _dayTimer;
        private float _weatherTimer;

        public void Init(Camera cam, Light sunLight, WorldBuilder world, CamperVanController van)
        {
            _cam = cam;
            _sunLight = sunLight;
            _world = world;
            _van = van;
            _weatherTimer = weatherChangeInterval;
            SetupPostProcessing();
            SetupPanoramicSkybox();
            BuildRainParticleSystem();
            BuildAmbientMotesSystem();
            ApplyAtmosphere();
        }

        private void SetupPanoramicSkybox()
        {
            var skyTex = Resources.Load<Texture2D>("Realistic/Sky/day_sky_pano");
            var panoShader = Shader.Find("Skybox/Panoramic");
            if (skyTex == null || panoShader == null) return;

            _panoSkyMat = new Material(panoShader) { name = "CozyRealisticPanoramicSky" };
            if (_panoSkyMat.HasProperty("_MainTex")) _panoSkyMat.SetTexture("_MainTex", skyTex);
            if (_panoSkyMat.HasProperty("_Mapping")) _panoSkyMat.SetFloat("_Mapping", 1f);
            if (_panoSkyMat.HasProperty("_ImageType")) _panoSkyMat.SetFloat("_ImageType", 0f);
            if (_panoSkyMat.HasProperty("_Exposure")) _panoSkyMat.SetFloat("_Exposure", 1.05f);
            if (_panoSkyMat.HasProperty("_Tint")) _panoSkyMat.SetColor("_Tint", new Color(0.55f, 0.55f, 0.55f, 1f));

            RenderSettings.skybox = _panoSkyMat;
            if (_cam != null) _cam.clearFlags = CameraClearFlags.Skybox;
            // Keep WorldBuilder's panoramic sky dome active as guaranteed URP fallback if Skybox/Panoramic is stripped
            _world?.SetSkyDomeVisible(true);
        }

        private void SetupPostProcessing()
        {
            if (_cam == null) return;
            var urpAsset = UniversalRenderPipeline.asset;
            if (urpAsset != null)
            {
                urpAsset.supportsHDR = true;
            }

            var camData = _cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = _cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.volumeLayerMask = ~0;

            var volGo = new GameObject("CozyPostProcessVolume");
            volGo.transform.SetParent(transform, false);
            _postVolume = volGo.AddComponent<Volume>();
            _postVolume.isGlobal = true;
            _postVolume.priority = 1f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _postVolume.profile = profile;

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.Override(0.92f);
            _bloom.intensity.Override(0.34f);
            _bloom.scatter.Override(0.68f);
            _bloom.tint.Override(new Color(1f, 0.96f, 0.86f));

            _colorAdjust = profile.Add<ColorAdjustments>(true);
            _colorAdjust.postExposure.Override(0.14f);
            _colorAdjust.contrast.Override(14f);
            _colorAdjust.saturation.Override(8f);
            _colorAdjust.colorFilter.Override(new Color(1f, 0.99f, 0.96f));

            _whiteBalance = profile.Add<WhiteBalance>(true);
            _whiteBalance.temperature.Override(6f);
            _whiteBalance.tint.Override(2f);

            _vignette = profile.Add<Vignette>(true);
            _vignette.intensity.Override(0.18f);
            _vignette.smoothness.Override(0.48f);
        }

        private void BuildRainParticleSystem()
        {
            var go = new GameObject("CozyRainParticles");
            go.transform.SetParent(transform, false);
            _rainParticles = go.AddComponent<ParticleSystem>();

            var main = _rainParticles.main;
            main.loop = true;
            main.startLifetime = 1.15f;
            main.startSpeed = 16f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.82f, 0.92f, 1f, 0.55f);
            main.maxParticles = 260;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = _rainParticles.emission;
            emission.rateOverTime = 180f;

            var shape = _rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 1f, 34f);

            var vel = _rainParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.x = 1.5f;
            vel.y = -18f;
            vel.z = 0.8f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 6.5f;
            renderer.sharedMaterial = CozyVisuals.GetGhostMat("cozy_rain_drop", new Color(0.82f, 0.92f, 1f, 0.45f));

            _rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void BuildAmbientMotesSystem()
        {
            var go = new GameObject("CozyAmbientMotes");
            go.transform.SetParent(transform, false);
            _ambientMotes = go.AddComponent<ParticleSystem>();

            var main = _ambientMotes.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new Color(1f, 0.96f, 0.72f, 0.78f);
            main.maxParticles = 50;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = _ambientMotes.emission;
            emission.rateOverTime = 9f;

            var shape = _ambientMotes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 6f, 26f);

            var noise = _ambientMotes.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 0.4f;

            var colOverLife = _ambientMotes.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.35f), new GradientAlphaKey(0.9f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            _motesMat = CozyVisuals.GetGhostMat("cozy_ambient_mote_soft", new Color(1f, 0.95f, 0.72f, 0.65f));
            var softCircle = CozyVisuals.CreateSoftCircleTexture(32);
            if (_motesMat.HasProperty("_BaseMap")) _motesMat.SetTexture("_BaseMap", softCircle);
            if (_motesMat.HasProperty("_MainTex")) _motesMat.SetTexture("_MainTex", softCircle);
            renderer.sharedMaterial = _motesMat;
        }

        public void TickEnvironment(float dt, Vector3 focusPos)
        {
            // Keep rain & ambient sunlit motes/fireflies centered around the player/van
            if (_rainParticles != null)
            {
                _rainParticles.transform.position = new Vector3(focusPos.x, focusPos.y + 18f, focusPos.z);
            }
            if (_ambientMotes != null)
            {
                _ambientMotes.transform.position = new Vector3(focusPos.x, focusPos.y + 3.2f, focusPos.z);
            }

            // Gentle automatic day-night progression
            _dayTimer = (_dayTimer + dt) % dayLengthSeconds;
            float t = _dayTimer / dayLengthSeconds;
            TimeOfDayPreset targetPreset = t < 0.58f ? TimeOfDayPreset.MorningSun : (t < 0.78f ? TimeOfDayPreset.GoldenSunset : TimeOfDayPreset.StarryCamp);
            if (targetPreset != CurrentPreset)
            {
                CurrentPreset = targetPreset;
                ApplyAtmosphere();
                GameEvents.RaiseTimePresetChanged(CurrentPreset);
            }

            // Gentle periodic weather shift
            _weatherTimer -= dt;
            if (_weatherTimer <= 0f)
            {
                _weatherTimer = weatherChangeInterval;
                float r = Random.value;
                WeatherType next = r < 0.52f ? WeatherType.Sunny : (r < 0.80f ? WeatherType.Cloudy : WeatherType.LightRain);
                if (next != CurrentWeather)
                {
                    SetWeather(next, true);
                }
            }
        }

        public void SetTimePreset(TimeOfDayPreset preset)
        {
            CurrentPreset = preset;
            _dayTimer = preset == TimeOfDayPreset.MorningSun ? 0f : (preset == TimeOfDayPreset.GoldenSunset ? dayLengthSeconds * 0.62f : dayLengthSeconds * 0.82f);
            ApplyAtmosphere();
            GameEvents.RaiseTimePresetChanged(CurrentPreset);
        }

        public void CycleWeather()
        {
            WeatherType next = (WeatherType)(((int)CurrentWeather + 1) % 3);
            SetWeather(next, true);
        }

        public void SetWeather(WeatherType weather, bool notify)
        {
            CurrentWeather = weather;
            ApplyAtmosphere();
            if (notify)
            {
                CozyGameManager.Instance?.ShowToast($"天氣變化：{WeatherLabel}（太陽能 {Mathf.RoundToInt(SolarWeatherMult * 100)}%・風力 {Mathf.RoundToInt(WindWeatherMult * 100)}%）", new Color(0.32f, 0.68f, 0.88f));
            }
        }

        private void ApplyAtmosphere()
        {
            if (_cam == null || _sunLight == null) return;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = CurrentWeather == WeatherType.LightRain ? 0.0085f : (CurrentWeather == WeatherType.Cloudy ? 0.0055f : 0.0038f);

            float weatherLightScale = CurrentWeather == WeatherType.Sunny ? 1f : (CurrentWeather == WeatherType.Cloudy ? 0.78f : 0.62f);

            if (CurrentPreset == TimeOfDayPreset.MorningSun)
            {
                Color horizon = CurrentWeather == WeatherType.Sunny ? new Color(0.84f, 0.94f, 0.98f) : new Color(0.72f, 0.78f, 0.84f);
                Color midSky = CurrentWeather == WeatherType.Sunny ? new Color(0.50f, 0.78f, 0.96f) : new Color(0.56f, 0.64f, 0.74f);
                Color zenith = CurrentWeather == WeatherType.Sunny ? new Color(0.24f, 0.56f, 0.88f) : new Color(0.38f, 0.46f, 0.58f);
                _cam.backgroundColor = horizon;
                RenderSettings.fogColor = horizon;
                RenderSettings.ambientSkyColor = new Color(0.55f, 0.74f, 0.92f) * weatherLightScale;
                RenderSettings.ambientEquatorColor = new Color(0.72f, 0.76f, 0.68f) * weatherLightScale;
                RenderSettings.ambientGroundColor = new Color(0.36f, 0.42f, 0.30f);
                _sunLight.color = new Color(1f, 0.95f, 0.82f);
                _sunLight.intensity = 1.55f * weatherLightScale;
                _sunLight.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
                Color cloudCol = CurrentWeather == WeatherType.Sunny ? new Color(0.99f, 0.98f, 0.95f) : new Color(0.76f, 0.80f, 0.84f);
                _world?.UpdateSkyTheme(horizon, midSky, zenith, cloudCol, new Vector3(115f, 95f, 110f), false);
                _van?.SetAutoHeadlights(CurrentWeather == WeatherType.LightRain);
                UpdatePostProcessTheme(0.14f * weatherLightScale, 13f, 8f, new Color(1f, 0.99f, 0.96f), 0.28f, CurrentWeather == WeatherType.Sunny ? 6f : -4f);
            }
            else if (CurrentPreset == TimeOfDayPreset.GoldenSunset)
            {
                Color horizon = new Color(0.98f, 0.70f, 0.46f);
                Color midSky = new Color(0.86f, 0.50f, 0.54f);
                Color zenith = new Color(0.32f, 0.30f, 0.56f);
                _cam.backgroundColor = horizon;
                RenderSettings.fogColor = new Color(0.95f, 0.68f, 0.48f);
                RenderSettings.ambientSkyColor = new Color(0.75f, 0.54f, 0.58f) * weatherLightScale;
                RenderSettings.ambientEquatorColor = new Color(0.82f, 0.56f, 0.42f) * weatherLightScale;
                RenderSettings.ambientGroundColor = new Color(0.30f, 0.22f, 0.20f);
                _sunLight.color = new Color(1f, 0.64f, 0.32f);
                _sunLight.intensity = 1.45f * weatherLightScale;
                _sunLight.transform.rotation = Quaternion.Euler(16f, -68f, 0f);
                _world?.UpdateSkyTheme(horizon, midSky, zenith, new Color(1f, 0.80f, 0.66f), new Vector3(150f, 38f, 75f), false);
                _van?.SetAutoHeadlights(true);
                UpdatePostProcessTheme(0.10f, 15f, 12f, new Color(1f, 0.95f, 0.88f), 0.38f, 22f);
            }
            else
            {
                Color horizon = new Color(0.11f, 0.16f, 0.28f);
                Color midSky = new Color(0.06f, 0.09f, 0.19f);
                Color zenith = new Color(0.03f, 0.04f, 0.10f);
                _cam.backgroundColor = horizon;
                RenderSettings.fogColor = horizon;
                RenderSettings.ambientSkyColor = new Color(0.20f, 0.28f, 0.46f);
                RenderSettings.ambientEquatorColor = new Color(0.14f, 0.18f, 0.28f);
                RenderSettings.ambientGroundColor = new Color(0.08f, 0.10f, 0.14f);
                _sunLight.color = new Color(0.62f, 0.76f, 1f);
                _sunLight.intensity = 0.52f;
                _sunLight.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
                _world?.UpdateSkyTheme(horizon, midSky, zenith, new Color(0.22f, 0.26f, 0.38f), Vector3.zero, CurrentWeather == WeatherType.Sunny);
                _van?.SetAutoHeadlights(true);
                UpdatePostProcessTheme(0.04f, 12f, 6f, new Color(0.92f, 0.95f, 1f), 0.44f, -16f);
            }

            if (_rainParticles != null)
            {
                if (CurrentWeather == WeatherType.LightRain)
                {
                    if (!_rainParticles.isPlaying) _rainParticles.Play();
                }
                else if (_rainParticles.isPlaying)
                {
                    _rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }

        private void UpdatePostProcessTheme(float exposure, float contrast, float saturation, Color filter, float bloomIntensity, float temperature)
        {
            if (_colorAdjust != null)
            {
                _colorAdjust.postExposure.Override(exposure);
                _colorAdjust.contrast.Override(contrast);
                _colorAdjust.saturation.Override(saturation);
                _colorAdjust.colorFilter.Override(filter);
            }
            if (_whiteBalance != null)
            {
                _whiteBalance.temperature.Override(temperature);
            }
            if (_bloom != null)
            {
                _bloom.intensity.Override(bloomIntensity);
            }
            if (_panoSkyMat != null)
            {
                if (CurrentPreset == TimeOfDayPreset.MorningSun)
                {
                    float exp = CurrentWeather == WeatherType.Sunny ? 1.08f : (CurrentWeather == WeatherType.Cloudy ? 0.78f : 0.58f);
                    Color tint = CurrentWeather == WeatherType.Sunny ? new Color(0.54f, 0.54f, 0.56f, 1f) : new Color(0.42f, 0.45f, 0.50f, 1f);
                    _panoSkyMat.SetFloat("_Exposure", exp);
                    _panoSkyMat.SetColor("_Tint", tint);
                }
                else if (CurrentPreset == TimeOfDayPreset.GoldenSunset)
                {
                    _panoSkyMat.SetFloat("_Exposure", 0.86f);
                    _panoSkyMat.SetColor("_Tint", new Color(0.68f, 0.44f, 0.34f, 1f));
                }
                else
                {
                    _panoSkyMat.SetFloat("_Exposure", 0.14f);
                    _panoSkyMat.SetColor("_Tint", new Color(0.16f, 0.22f, 0.38f, 1f));
                }
            }
            if (_motesMat != null && _motesMat.HasProperty("_EmissionColor"))
            {
                bool isNight = CurrentPreset == TimeOfDayPreset.StarryCamp;
                Color c = isNight ? new Color(0.85f, 1f, 0.45f) : new Color(1f, 0.94f, 0.68f);
                _motesMat.SetColor("_EmissionColor", c * (isNight ? 3.2f : 1.6f));
            }
        }
    }
}
