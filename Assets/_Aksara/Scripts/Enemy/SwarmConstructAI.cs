using System;
using UnityEngine;
using UnityEngine.AI;
using Aksara.Core;

namespace Aksara.Enemy
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class SwarmConstructAI : MonoBehaviour, IDamageable
    {
        private enum AIState { Chase, Pullback, Lunge, Recover }

        [Header("Stats")]
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private float chaseSpeed = 4.2f;

        [Header("Hover Visual")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float hoverBaseHeight = 0.85f;
        [SerializeField] private float hoverAmplitude = 0.14f;
        [SerializeField] private float hoverFrequency = 3.2f;

        [Header("Lunge Attack")]
        [SerializeField] private float lungeTriggerRange = 4.0f;
        [SerializeField] private float pullbackDuration = 0.35f;
        [SerializeField] private float pullbackDistance = 0.8f;
        [SerializeField] private float lungeDuration = 0.25f;
        [SerializeField] private float lungeSpeed = 14f;
        [SerializeField] private float recoverDuration = 0.55f;

        [Header("Hit Flash")]
        [SerializeField] private float hitFlashDuration = 0.12f;
        [SerializeField] private Color hitFlashEmission = new Color(3.5f, 3.5f, 3.5f, 1f);

        public event Action<SwarmConstructAI> OnDied;
        public event Action<Vector3> OnDeath;
        public static event Action<Vector3> OnAnyEnemyDeath;

        public bool IsAlive => _currentHealth > 0f;

        private NavMeshAgent _agent;
        private Transform _target;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private float _currentHealth;
        private float _hoverPhase;
        private float _flashTimer;
        private AIState _state = AIState.Chase;
        private float _stateTimer;
        private Vector3 _lungeDirection;

        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = chaseSpeed;
            _currentHealth = maxHealth;
            _hoverPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            _mpb = new MaterialPropertyBlock();
            _renderers = GetComponentsInChildren<Renderer>();

            if (visualRoot == null && transform.childCount > 0)
            {
                visualRoot = transform.GetChild(0);
            }
        }

        public void Initialize(Transform playerTarget)
        {
            _target = playerTarget;
            _currentHealth = maxHealth;
            _state = AIState.Chase;
        }

        private void Update()
        {
            if (!IsAlive) return;

            UpdateHover();
            UpdateHitFlash();

            if (_target == null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null) _target = playerObj.transform;
                else return;
            }

            UpdateAIState(Time.deltaTime);
        }

        private void UpdateHover()
        {
            if (visualRoot == null) return;
            float yOffset = hoverBaseHeight + Mathf.Sin(Time.time * hoverFrequency + _hoverPhase) * hoverAmplitude;
            Vector3 lp = visualRoot.localPosition;
            lp.y = yOffset;
            visualRoot.localPosition = lp;
        }

        private void UpdateAIState(float dt)
        {
            Vector3 toTarget = _target.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            switch (_state)
            {
                case AIState.Chase:
                    if (_agent.isOnNavMesh)
                    {
                        _agent.isStopped = false;
                        _agent.SetDestination(_target.position);
                    }
                    if (dist <= lungeTriggerRange)
                    {
                        _state = AIState.Pullback;
                        _stateTimer = pullbackDuration;
                        _lungeDirection = dist > 0.01f ? toTarget / dist : transform.forward;
                        if (_agent.isOnNavMesh) _agent.isStopped = true;
                    }
                    break;

                case AIState.Pullback:
                    _stateTimer -= dt;
                    if (_lungeDirection.sqrMagnitude > 0.001f)
                    {
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_lungeDirection, Vector3.up), 12f * dt);
                    }
                    if (_agent.isOnNavMesh)
                    {
                        _agent.Move(-_lungeDirection * (pullbackDistance / Mathf.Max(0.05f, pullbackDuration)) * dt);
                    }
                    if (_stateTimer <= 0f)
                    {
                        _state = AIState.Lunge;
                        _stateTimer = lungeDuration;
                    }
                    break;

                case AIState.Lunge:
                    _stateTimer -= dt;
                    if (_agent.isOnNavMesh)
                    {
                        _agent.Move(_lungeDirection * lungeSpeed * dt);
                    }
                    if (_stateTimer <= 0f)
                    {
                        _state = AIState.Recover;
                        _stateTimer = recoverDuration;
                    }
                    break;

                case AIState.Recover:
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        _state = AIState.Chase;
                    }
                    break;
            }
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (!IsAlive) return;

            _currentHealth -= amount;
            TriggerHitFlash();

            if (_currentHealth <= 0f)
            {
                Die();
            }
        }

        private void TriggerHitFlash()
        {
            _flashTimer = hitFlashDuration;
            ApplyEmissionOverride(hitFlashEmission, true);
        }

        private void UpdateHitFlash()
        {
            if (_flashTimer <= 0f) return;

            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f)
            {
                ApplyEmissionOverride(Color.black, false);
            }
        }

        private void ApplyEmissionOverride(Color color, bool enabled)
        {
            if (_renderers == null) return;

            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                if (enabled)
                {
                    _mpb.SetColor(PropEmissionColor, color);
                }
                else
                {
                    _mpb.Clear();
                }
                r.SetPropertyBlock(_mpb);
            }
        }

        private void Die()
        {
            Vector3 deathPos = transform.position + Vector3.up * hoverBaseHeight;
            OnDeath?.Invoke(deathPos);
            OnAnyEnemyDeath?.Invoke(deathPos);
            OnDied?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
