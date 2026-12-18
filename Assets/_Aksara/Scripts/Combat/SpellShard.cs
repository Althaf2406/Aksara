using System;
using UnityEngine;
using Aksara.Core;

namespace Aksara.Combat
{
    public class SpellShard : MonoBehaviour
    {
        [Header("Ballistics")]
        [SerializeField] private float baseSpeed = 24f;
        [SerializeField] private float baseDamage = 25f;
        [SerializeField] private float sphereRadius = 0.22f;
        [SerializeField] private float maxLifetime = 4.5f;

        [Header("Ricochet & Kinetic Scaling")]
        [SerializeField] private int maxBounces = 3;
        [SerializeField] private float speedMultiplierPerBounce = 1.18f;
        [SerializeField] private float damageMultiplierPerBounce = 1.25f;
        [SerializeField] private float zStretchPerBounce = 0.28f;

        [Header("Layers")]
        [SerializeField] private LayerMask collisionMask;
        [SerializeField] private string mirrorWallLayerName = "MirrorWall";
        [SerializeField] private string enemyLayerName = "Enemy";

        public event Action<Vector3, Vector3, Color, bool> OnShardImpact;
        public static event Action<Vector3, Vector3, Color, bool> OnAnyShardImpact;

        private TrailRenderer _trail;
        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Action<SpellShard> _releaseCallback;
        private Vector3 _direction;
        private Vector3 _baseScale;
        private float _currentSpeed;
        private float _currentDamage;
        private float _activeDamageMultiplierPerBounce;
        private int _activeMaxBounces;
        private Color _activeColor;
        private float _lifeTimer;
        private int _bounceCount;
        private int _mirrorLayer;
        private int _enemyLayer;
        private bool _isActive;

        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        public int BounceCount => _bounceCount;
        public int MaxBounces => _activeMaxBounces;
        public float CurrentDamage => _currentDamage;
        public float CurrentSpeed => _currentSpeed;
        public Color CoreColor => _activeColor;

        private void Awake()
        {
            _trail = GetComponentInChildren<TrailRenderer>();
            _renderer = GetComponentInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
            _baseScale = transform.localScale;
            _mirrorLayer = LayerMask.NameToLayer(mirrorWallLayerName);
            _enemyLayer = LayerMask.NameToLayer(enemyLayerName);

            if (collisionMask == 0)
            {
                collisionMask = LayerMask.GetMask("Environment", "MirrorWall", "Enemy");
            }
        }

        private void OnEnable()
        {
            if (_trail != null) _trail.Clear();
        }

        public void Initialize(CompiledSpellConfig config)
        {
            _activeMaxBounces = Mathf.Max(0, config.maxBounces);
            _currentSpeed = baseSpeed * Mathf.Max(0.1f, config.speedMultiplier);
            _currentDamage = baseDamage * Mathf.Max(0.1f, config.damageMultiplier);
            _activeDamageMultiplierPerBounce = 1f + Mathf.Max(0f, config.kineticBonusPerBounce);
            _activeColor = config.coreColor;
            ApplyVisualColor(_activeColor);
        }

        public void Launch(Vector3 origin, Vector3 direction, Action<SpellShard> onRelease)
        {
            Launch(origin, direction, CompiledSpellConfig.Default, onRelease);
        }

        public void Launch(Vector3 origin, Vector3 direction, CompiledSpellConfig config, Action<SpellShard> onRelease)
        {
            _releaseCallback = onRelease;
            _direction = new Vector3(direction.x, 0f, direction.z).normalized;
            if (_direction.sqrMagnitude < 0.001f) _direction = Vector3.forward;

            transform.position = origin;
            transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);
            transform.localScale = _baseScale;

            Initialize(config);

            _lifeTimer = maxLifetime;
            _bounceCount = 0;
            _isActive = true;

            if (_trail != null) _trail.Clear();
        }

        private void ApplyVisualColor(Color color)
        {
            if (_renderer != null)
            {
                _renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(PropBaseColor, color);
                _mpb.SetColor(PropEmissionColor, color * 2.8f);
                _renderer.SetPropertyBlock(_mpb);
            }

            if (_trail != null)
            {
                Color start = color;
                start.a = 0.95f;
                Color end = color;
                end.a = 0f;
                _trail.startColor = start;
                _trail.endColor = end;
            }
        }

        private void Update()
        {
            if (!_isActive) return;

            float dt = Time.deltaTime;
            _lifeTimer -= dt;
            if (_lifeTimer <= 0f)
            {
                Despawn();
                return;
            }

            float remainingDistance = _currentSpeed * dt;
            int safetyIterations = 0;

            while (remainingDistance > 0.0001f && safetyIterations < 4 && _isActive)
            {
                safetyIterations++;

                if (Physics.SphereCast(transform.position, sphereRadius, _direction, out RaycastHit hit, remainingDistance, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    int hitLayer = hit.collider.gameObject.layer;

                    if (hitLayer == _mirrorLayer)
                    {
                        if (_bounceCount >= _activeMaxBounces)
                        {
                            transform.position = hit.point;
                            NotifyImpact(hit.point, hit.normal, false);
                            Despawn();
                            return;
                        }

                        _bounceCount++;
                        Vector3 normal = hit.normal;
                        normal.y = 0f;
                        if (normal.sqrMagnitude < 0.0001f) normal = hit.normal;
                        normal.Normalize();

                        _direction = Vector3.Reflect(_direction, normal);
                        _direction.y = 0f;
                        _direction.Normalize();

                        _currentSpeed *= speedMultiplierPerBounce;
                        _currentDamage *= _activeDamageMultiplierPerBounce;

                        transform.localScale = new Vector3(
                            _baseScale.x,
                            _baseScale.y,
                            _baseScale.z * (1f + _bounceCount * zStretchPerBounce)
                        );

                        NotifyImpact(hit.point, normal, true);

                        float usedDist = hit.distance;
                        transform.position = hit.point + normal * (sphereRadius + 0.03f);
                        transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);

                        remainingDistance = Mathf.Max(0f, remainingDistance - usedDist);
                    }
                    else if (hitLayer == _enemyLayer)
                    {
                        var damageable = hit.collider.GetComponentInParent<IDamageable>();
                        if (damageable != null && damageable.IsAlive)
                        {
                            damageable.TakeDamage(_currentDamage, hit.point, hit.normal);
                        }
                        transform.position = hit.point;
                        NotifyImpact(hit.point, hit.normal, false);
                        Despawn();
                        return;
                    }
                    else
                    {
                        transform.position = hit.point;
                        NotifyImpact(hit.point, hit.normal, false);
                        Despawn();
                        return;
                    }
                }
                else
                {
                    transform.position += _direction * remainingDistance;
                    remainingDistance = 0f;
                }
            }
        }

        private void NotifyImpact(Vector3 point, Vector3 normal, bool isMirrorBounce)
        {
            OnShardImpact?.Invoke(point, normal, _activeColor, isMirrorBounce);
            OnAnyShardImpact?.Invoke(point, normal, _activeColor, isMirrorBounce);
        }

        private void Despawn()
        {
            if (!_isActive) return;
            _isActive = false;
            if (_trail != null) _trail.Clear();
            _releaseCallback?.Invoke(this);
        }
    }
}
