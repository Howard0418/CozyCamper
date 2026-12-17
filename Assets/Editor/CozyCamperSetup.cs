#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyCamper.Editor
{
    [InitializeOnLoad]
    public static class CozyCamperSetup
    {
        static CozyCamperSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists("Assets/Scenes/CozyWorld.unity"))
                {
                    Debug.Log("<color=#44BB66>[COZY CAMPER]</color> 歡迎！請點選上方選單 <b>Cozy Camper → 一鍵建置陽光世界場景 (Build Cozy Scene)</b>，即可按 Play 開始車居綠活！");
                }
            };
        }

        [MenuItem("Cozy Camper/一鍵建置陽光世界場景 (Build Cozy Scene)")]
        public static void BuildCozyScene()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.isPlaying = false;
                EditorApplication.playModeStateChanged -= OnExitedPlayMode;
                EditorApplication.playModeStateChanged += OnExitedPlayMode;
                Debug.Log("<color=#44BB66>[COZY CAMPER]</color> 偵測到目前在播放模式，已自動停止 Play Mode，退出後將自動建置場景...");
                return;
            }
            BuildCozySceneInternal();
        }

        private static void OnExitedPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.playModeStateChanged -= OnExitedPlayMode;
                EditorApplication.delayCall += BuildCozySceneInternal;
            }
        }

        private static void BuildCozySceneInternal()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            if (!Directory.Exists("Assets/Settings")) Directory.CreateDirectory("Assets/Settings");

            // Setup URP Asset + Soft Shadows + Warm Sunlit Bloom
            string rendererPath = "Assets/Settings/Cozy_Renderer.asset";
            string urpPath = "Assets/Settings/Cozy_URPAsset.asset";
            string profilePath = "Assets/Settings/Cozy_PostProcess.asset";

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, urpPath);
            }
            urpAsset.supportsHDR = true;
            urpAsset.msaaSampleCount = 4;
            EditorUtility.SetDirty(urpAsset);

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            int curQ = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(curQ, true);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.0f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.35f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.65f;

            if (!profile.TryGet<Tonemapping>(out var tone)) tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.overrideState = true; tone.mode.value = TonemappingMode.ACES;
            EditorUtility.SetDirty(profile);

            // Build Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.86f, 0.98f);
            cam.allowHDR = true;
            cam.fieldOfView = 52f;
            cam.farClipPlane = 260f;
            camGo.AddComponent<AudioListener>();
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var sunGo = new GameObject("SunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.84f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(46f, -35f, 0f);

            var volGo = new GameObject("SunlitVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            var gmGo = new GameObject("CozyGameManager");
            gmGo.AddComponent<CozyGameManager>();

            string scenePath = "Assets/Scenes/CozyWorld.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            EditorUtility.DisplayDialog(
                "陽光旅居場景建置完成",
                "已建立 Assets/Scenes/CozyWorld.unity 並設定好陽光 URP 光影！\n\n直接按上方 ▶ Play 即可開始開露營車、下車採集與車頂蓋房子！",
                "開始旅居！");
        }
    }
}
#endif
