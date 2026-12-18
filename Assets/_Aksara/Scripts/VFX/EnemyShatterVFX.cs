using System.Collections.Generic;
using UnityEngine;
using Aksara.Enemy;

namespace Aksara.VFX
{
    public class EnemyShatterVFX : MonoBehaviour
    {
        [Header("Pool")]
        [SerializeField] private ParticleSystem shatterPrefab;
        [SerializeField] private int poolSize = 8;

        public int ShatterCount { get; private set; }

        private readonly List<ParticleSystem> _pool = new List<ParticleSystem>();
        private int _nextIndex;

        private void Awake()
        {
            WarmPool();
        }

        private void OnEnable()
        {
            SwarmConstructAI.OnAnyEnemyDeath += HandleEnemyDeath;
        }

        private void OnDisable()
        {
            SwarmConstructAI.OnAnyEnemyDeath -= HandleEnemyDeath;
        }

        private void WarmPool()
        {
            if (shatterPrefab == null || _pool.Count > 0) return;

            for (int i = 0; i < poolSize; i++)
            {
                ParticleSystem ps = Instantiate(shatterPrefab, transform);
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _pool.Add(ps);
            }
        }

        private void HandleEnemyDeath(Vector3 position)
        {
            ShatterCount++;

            if (_pool.Count == 0) WarmPool();
            if (_pool.Count == 0) return;

            ParticleSystem ps = _pool[_nextIndex];
            _nextIndex = (_nextIndex + 1) % _pool.Count;

            ps.transform.position = position;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(Random.Range(16, 23));
        }
    }
}
