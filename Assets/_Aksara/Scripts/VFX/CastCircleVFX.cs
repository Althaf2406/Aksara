using UnityEngine;
using Aksara.Combat;

namespace Aksara.VFX
{
    public class CastCircleVFX : MonoBehaviour
    {
        [Header("Animation")]
        [SerializeField] private float duration = 0.35f;
        [SerializeField] private float startScale = 0.6f;
        [SerializeField] private float endScale = 1.8f;
        [SerializeField] private float rotateDegrees = 90f;
        [SerializeField] private float groundY = 0.04f;

        [Header("Visual")]
        [SerializeField] private Renderer quadRenderer;

        public int TriggerCount { get; private set; }

        private MaterialPropertyBlock _mpb;
        private float _timer = -1f;
        private float _startYaw;
        private Color _activeColor = Color.cyan;

        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            if (quadRenderer == null) quadRenderer = GetComponentInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
            SetVisible(false);
        }

        private void OnEnable()
        {
            SpellCaster.OnAnySpellCast += HandleSpellCast;
        }

        private void OnDisable()
        {
            SpellCaster.OnAnySpellCast -= HandleSpellCast;
        }

        private void HandleSpellCast(Vector3 origin, Color spellColor)
        {
            TriggerCount++;
            _activeColor = spellColor;
            _timer = 0f;
            _startYaw = Random.Range(0f, 360f);

            transform.position = new Vector3(origin.x, groundY, origin.z);
            transform.rotation = Quaternion.Euler(90f, _startYaw, 0f);
            transform.localScale = Vector3.one * startScale;

            SetVisible(true);
            ApplyColorAlpha(1f);
        }

        private void Update()
        {
            if (_timer < 0f) return;

            _timer += Time.deltaTime;
            float t = Mathf.Clamp01(_timer / Mathf.Max(0.01f, duration));

            float eased = 1f - (1f - t) * (1f - t);
            float scale = Mathf.Lerp(startScale, endScale, eased);
            transform.localScale = Vector3.one * scale;
            transform.rotation = Quaternion.Euler(90f, _startYaw + rotateDegrees * eased, 0f);

            ApplyColorAlpha(1f - t);

            if (t >= 1f)
            {
                _timer = -1f;
                SetVisible(false);
            }
        }

        private void ApplyColorAlpha(float alpha)
        {
            if (quadRenderer == null) return;
            Color c = _activeColor * 1.6f;
            c.a = Mathf.Clamp01(alpha);
            quadRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(PropBaseColor, c);
            quadRenderer.SetPropertyBlock(_mpb);
        }

        private void SetVisible(bool visible)
        {
            if (quadRenderer != null) quadRenderer.enabled = visible;
        }
    }
}
