using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aksara.VFX;

namespace Aksara.VFX.Editor
{
    public static class ArcaneRailgunSetup
    {
        [MenuItem("Aksara/Build Arcane Railgun Demo Scene")]
        public static string BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera with Post Processing + Hero Angle
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.02f, 0.055f, 1f);
            cam.fieldOfView = 55f;
            cam.transform.position = new Vector3(-11.5f, 6.2f, -13.5f);
            cam.transform.LookAt(new Vector3(0f, 2.5f, 4.5f));

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            // 2. Subtle Rim Directional Light
            var lightGo = new GameObject("Rim Directional Light");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.35f, 0.5f, 0.9f);
            dirLight.intensity = 0.35f;
            lightGo.transform.rotation = Quaternion.Euler(35f, -135f, 0f);

            // 3. URP Global Volume (Bloom + Chromatic Aberration + Vignette + ACES)
            var volGo = new GameObject("Global PostProcess Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, "Assets/ArcaneRailgun/ArcaneRailgunVolume.asset");

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(1.65f);
            bloom.scatter.Override(0.72f);

            var chrom = profile.Add<ChromaticAberration>(true);
            chrom.intensity.Override(0.05f);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.35f);
            vig.smoothness.Override(0.45f);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;

            // 4. Reflective Dark Floor
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "ArenaFloor";
            floor.transform.position = new Vector3(0f, -0.5f, 5f);
            floor.transform.localScale = new Vector3(8f, 1f, 8f);
            var litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var floorMat = new Material(litShader);
            floorMat.SetColor("_BaseColor", new Color(0.025f, 0.03f, 0.055f, 1f));
            floorMat.SetFloat("_Metallic", 0.7f);
            floorMat.SetFloat("_Smoothness", 0.82f);
            AssetDatabase.CreateAsset(floorMat, "Assets/ArcaneRailgun/ArenaFloor.mat");
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // 5. Arcane Railgun VFX Controller
            var railgunGo = new GameObject("ArcaneRailgun_VFX");
            railgunGo.AddComponent<ArcaneRailgunVFX>();

            // Save Scene
            string scenePath = "Assets/ArcaneRailgun/ArcaneRailgunDemo.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();

            return "Built and saved " + scenePath;
        }
    }
}
