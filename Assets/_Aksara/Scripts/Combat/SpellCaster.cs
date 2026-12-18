using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

namespace Aksara.Combat
{
    public class SpellCaster : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpellShard projectilePrefab;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private SpellProgram spellProgram;
        [SerializeField] private Vector3 fallbackMuzzleOffset = new Vector3(0f, 1.1f, 0.7f);

        [Header("Pool Settings")]
        [SerializeField] private int defaultCapacity = 32;
        [SerializeField] private int maxPoolSize = 96;

        public event Action<Vector3, Color> OnSpellCast;
        public static event Action<Vector3, Color> OnAnySpellCast;

        public int TotalShardsSpawned { get; private set; }
        public int TotalBurstsExecuted { get; private set; }

        public SpellProgram Program => spellProgram;

        public float CurrentCooldown => spellProgram != null
            ? spellProgram.CurrentConfig.cooldown
            : CompiledSpellConfig.Default.cooldown;

        private ObjectPool<SpellShard> _pool;

        private void Awake()
        {
            if (spellProgram == null)
            {
                spellProgram = FindAnyObjectByType<SpellProgram>();
            }

            _pool = new ObjectPool<SpellShard>(
                createFunc: CreateShard,
                actionOnGet: shard => shard.gameObject.SetActive(true),
                actionOnRelease: shard => shard.gameObject.SetActive(false),
                actionOnDestroy: shard => { if (shard != null) Destroy(shard.gameObject); },
                collectionCheck: false,
                defaultCapacity: defaultCapacity,
                maxSize: maxPoolSize
            );
        }

        public void SetSpellProgram(SpellProgram program)
        {
            spellProgram = program;
        }

        private SpellShard CreateShard()
        {
            SpellShard instance = Instantiate(projectilePrefab);
            instance.gameObject.SetActive(false);
            return instance;
        }

        public SpellShard Fire(Vector3 direction)
        {
            CompiledSpellConfig cfg = spellProgram != null
                ? spellProgram.CurrentConfig
                : CompiledSpellConfig.Default;

            if (cfg.repeatCount > 1)
            {
                StartCoroutine(ExecuteRepeatBursts(direction, cfg));
                return null;
            }

            return FireBurst(direction, cfg);
        }

        public void CastProgram(Vector3 direction)
        {
            CompiledSpellConfig cfg = spellProgram != null
                ? spellProgram.CurrentConfig
                : CompiledSpellConfig.Default;

            if (cfg.repeatCount > 1)
            {
                StartCoroutine(ExecuteRepeatBursts(direction, cfg));
            }
            else
            {
                FireBurst(direction, cfg);
            }
        }

        private IEnumerator ExecuteRepeatBursts(Vector3 direction, CompiledSpellConfig cfg)
        {
            for (int r = 0; r < cfg.repeatCount; r++)
            {
                FireBurst(direction, cfg);
                if (r < cfg.repeatCount - 1 && cfg.repeatDelay > 0f)
                {
                    yield return new WaitForSeconds(cfg.repeatDelay);
                }
            }
        }

        private SpellShard FireBurst(Vector3 direction, CompiledSpellConfig cfg)
        {
            if (projectilePrefab == null)
            {
                Debug.LogWarning("[SpellCaster] Projectile prefab is not assigned.", this);
                return null;
            }

            Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
            if (flatDir.sqrMagnitude < 0.0001f) flatDir = transform.forward;
            flatDir.Normalize();

            if (Mathf.Abs(cfg.launchYawOffset) > 0.01f)
            {
                flatDir = Quaternion.Euler(0f, cfg.launchYawOffset, 0f) * flatDir;
            }

            Vector3 spawnPos = muzzlePoint != null
                ? muzzlePoint.position
                : transform.position + transform.TransformDirection(fallbackMuzzleOffset);

            int count = Mathf.Max(1, cfg.projectileCount);
            SpellShard firstShard = null;

            for (int i = 0; i < count; i++)
            {
                float angle = 0f;
                if (count > 1 && cfg.spreadAngle > 0.01f)
                {
                    float halfSpan = cfg.spreadAngle * (count - 1) * 0.5f;
                    angle = -halfSpan + i * cfg.spreadAngle;
                }

                Vector3 shardDir = Quaternion.Euler(0f, angle, 0f) * flatDir;
                SpellShard shard = _pool.Get();
                shard.Launch(spawnPos, shardDir, cfg, ReleaseShard);
                TotalShardsSpawned++;
                if (firstShard == null) firstShard = shard;
            }

            TotalBurstsExecuted++;
            Vector3 castOrigin = new Vector3(transform.position.x, transform.position.y, transform.position.z);
            OnSpellCast?.Invoke(castOrigin, cfg.coreColor);
            OnAnySpellCast?.Invoke(castOrigin, cfg.coreColor);

            return firstShard;
        }

        private void ReleaseShard(SpellShard shard)
        {
            if (shard != null && shard.gameObject.activeSelf)
            {
                _pool.Release(shard);
            }
        }
    }
}
