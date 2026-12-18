using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aksara.Core
{
    public class BulletTimeController : MonoBehaviour
    {
        [Header("Time Settings")]
        [SerializeField] private float bulletTimeScale = 0.12f;
        [SerializeField] private float transitionDuration = 0.12f;

        [Header("Post-Processing")]
        [SerializeField] private Volume globalVolume;
        [SerializeField] private float vignetteBump = 0.18f;
        [SerializeField] private float bulletTimeSaturation = -25f;

        public static BulletTimeController Instance { get; private set; }
        public static bool IsBulletTimeActive => Instance != null && Instance._isActive;

        public bool IsActive => _isActive;
        public float BlendFactor => _blend;

        public event Action<bool> OnBulletTimeChanged;

        private bool _isActive;
        private float _blend;
        private Vignette _vignette;
        private ColorAdjustments _colorAdjustments;
        private float _baseVignetteIntensity;
        private bool _baseVignetteOverride;
        private float _baseSaturation;
        private bool _baseSaturationOverride;
        private bool _capturedVolumeBaseline;

        private const float BaseFixedDeltaTime = 0.02f;

        private void Awake()
        {
            Instance = this;
            if (globalVolume == null)
            {
                globalVolume = FindAnyObjectByType<Volume>();
            }
            SetupVolumeOverrides();
        }

        private void OnDisable()
        {
            RestoreImmediate();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            RestoreImmediate();
        }

        private void SetupVolumeOverrides()
        {
            if (globalVolume == null || globalVolume.sharedProfile == null) return;

            var profile = globalVolume.profile; // runtime instance copy so asset stays untouched
            if (!profile.TryGet(out _vignette))
            {
                _vignette = profile.Add<Vignette>(false);
                _vignette.intensity.value = 0f;
            }
            if (!profile.TryGet(out _colorAdjustments))
            {
                _colorAdjustments = profile.Add<ColorAdjustments>(false);
                _colorAdjustments.saturation.value = 0f;
            }

            _baseVignetteOverride = _vignette.intensity.overrideState;
            _baseVignetteIntensity = _baseVignetteOverride ? _vignette.intensity.value : 0f;

            _baseSaturationOverride = _colorAdjustments.saturation.overrideState;
            _baseSaturation = _baseSaturationOverride ? _colorAdjustments.saturation.value : 0f;

            _capturedVolumeBaseline = true;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            bool togglePressed =
                (kb != null && kb.tabKey.wasPressedThisFrame) ||
                (mouse != null && mouse.rightButton.wasPressedThisFrame);

            if (togglePressed)
            {
                ToggleBulletTime();
            }

            float target = _isActive ? 1f : 0f;
            if (!Mathf.Approximately(_blend, target))
            {
                float step = transitionDuration > 0.001f
                    ? Time.unscaledDeltaTime / transitionDuration
                    : 1f;
                _blend = Mathf.MoveTowards(_blend, target, step);
                ApplyBlend(_blend);
            }
        }

        public void ToggleBulletTime()
        {
            SetBulletTime(!_isActive);
        }

        public void SetBulletTime(bool active)
        {
            if (_isActive == active) return;
            _isActive = active;
            OnBulletTimeChanged?.Invoke(_isActive);
        }

        private void ApplyBlend(float t)
        {
            float scale = Mathf.Lerp(1f, bulletTimeScale, t);
            Time.timeScale = scale;
            Time.fixedDeltaTime = BaseFixedDeltaTime * scale;

            if (_capturedVolumeBaseline)
            {
                if (_vignette != null)
                {
                    _vignette.active = t > 0.001f || _baseVignetteOverride;
                    _vignette.intensity.overrideState = t > 0.001f || _baseVignetteOverride;
                    _vignette.intensity.value = Mathf.Lerp(_baseVignetteIntensity, Mathf.Clamp01(_baseVignetteIntensity + vignetteBump), t);
                }

                if (_colorAdjustments != null)
                {
                    _colorAdjustments.active = t > 0.001f || _baseSaturationOverride;
                    _colorAdjustments.saturation.overrideState = t > 0.001f || _baseSaturationOverride;
                    _colorAdjustments.saturation.value = Mathf.Lerp(_baseSaturation, bulletTimeSaturation, t);
                }
            }
        }

        private void RestoreImmediate()
        {
            _isActive = false;
            _blend = 0f;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = BaseFixedDeltaTime;

            if (_capturedVolumeBaseline)
            {
                if (_vignette != null)
                {
                    _vignette.intensity.overrideState = _baseVignetteOverride;
                    _vignette.intensity.value = _baseVignetteIntensity;
                }
                if (_colorAdjustments != null)
                {
                    _colorAdjustments.saturation.overrideState = _baseSaturationOverride;
                    _colorAdjustments.saturation.value = _baseSaturation;
                }
            }
        }
    }
}
