using System.Collections.Generic;
using UnityEngine;
using Aksara.Combat;

namespace Aksara.VFX
{
    public class ShardImpactVFX : MonoBehaviour
    {
        [Header("Pool")]
        [SerializeField] private ParticleSystem impactPrefab;
        [SerializeField] private int poolSize = 12;

        public int ImpactCount { get; private set; }
        public int MirrorBounceImpactCount { get; private set; }

        private readonly List<ParticleSystem> _pool = new List<ParticleSystem>();
        private int _nextIndex;

        private void Awake()
        {
            WarmPool();
        }

        private void OnEnable()
        {
            SpellShard.OnAnyShardImpact += HandleShardImpact;
        }

        private void OnDisable()
        {
            SpellShard.OnAnyShardImpact -= HandleShardImpact;
        }

        private void WarmPool()
        {
            if (impactPrefab == null || _pool.Count > 0) return;

            for (int i = 0; i < poolSize; i++)
            {
                ParticleSystem ps = Instantiate(impactPrefab, transform);
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _pool.Add(ps);
            }
        }

        private void HandleShardImpact(Vector3 point, Vector3 normal, Color color, bool isMirrorBounce)
        {
            ImpactCount++;
            if (isMirrorBounce) MirrorBounceImpactCount++;

            if (_pool.Count == 0) WarmPool();
            if (_pool.Count == 0) return;

            ParticleSystem ps = _pool[_nextIndex];
            _nextIndex = (_nextIndex + 1) % _pool.Count;

            ps.transform.position = point;
            if (normal.sqrMagnitude > 0.001f)
            {
                ps.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
            }

            var main = ps.main;
            Color burstColor = isMirrorBounce ? Color.Lerp(color, Color.white, 0.35f) : color;
            main.startColor = burstColor;
            main.startSize = isMirrorBounce ? new ParticleSystem.MinMaxCurve(0.18f, 0.34f) : new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startSpeed = isMirrorBounce ? new ParticleSystem.MinMaxCurve(5.5f, 10.5f) : new ParticleSystem.MinMaxCurve(4.0f, 8.5f);

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(isMirrorBounce ? 16 : 12);
        }
    }
}
