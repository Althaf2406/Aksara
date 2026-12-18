using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using Aksara.Enemy;

namespace Aksara.Core
{
    public class CombatAnchor : MonoBehaviour
    {
        public enum AnchorState { Idle, Active, Cleared }

        [Header("Wave Settings")]
        [SerializeField] private SwarmConstructAI swarmPrefab;
        [SerializeField] private int spawnCount = 5;
        [SerializeField] private float spawnRadius = 6.5f;

        [Header("Visual & Animation")]
        [SerializeField] private Animator animator;
        [SerializeField] private string coreMaterialName = "MAT_AnchorCoreGlow";

        private AnchorState _state = AnchorState.Idle;
        private bool _playerInRange;
        private Transform _playerTransform;
        private readonly List<SwarmConstructAI> _aliveEnemies = new List<SwarmConstructAI>();
        private MaterialPropertyBlock _mpb;

        private static readonly int HashActive = Animator.StringToHash("Active");
        private static readonly int HashCleared = Animator.StringToHash("Cleared");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        public AnchorState State => _state;
        public int RemainingEnemies => _aliveEnemies.Count;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (_state == AnchorState.Idle && _playerInRange)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.eKey.wasPressedThisFrame)
                {
                    ActivateAnchor();
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.gameObject.layer == LayerMask.NameToLayer("Player"))
            {
                _playerInRange = true;
                _playerTransform = other.transform;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.gameObject.layer == LayerMask.NameToLayer("Player"))
            {
                _playerInRange = false;
            }
        }

        public void ActivateAnchor()
        {
            if (_state != AnchorState.Idle) return;

            _state = AnchorState.Active;
            if (animator != null) animator.SetTrigger(HashActive);

            SpawnWave();
        }

        private void SpawnWave()
        {
            if (swarmPrefab == null)
            {
                Debug.LogWarning("[CombatAnchor] Swarm prefab is not assigned.", this);
                return;
            }

            _aliveEnemies.Clear();

            for (int i = 0; i < spawnCount; i++)
            {
                float angle = (i / (float)spawnCount) * Mathf.PI * 2f;
                Vector3 candidate = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * spawnRadius;

                if (NavMesh.SamplePosition(candidate, out NavMeshHit navHit, 3.0f, NavMesh.AllAreas))
                {
                    candidate = navHit.position;
                }

                SwarmConstructAI enemy = Instantiate(swarmPrefab, candidate, Quaternion.identity);
                enemy.Initialize(_playerTransform);
                enemy.OnDied += HandleEnemyDied;
                _aliveEnemies.Add(enemy);
            }
        }

        private void HandleEnemyDied(SwarmConstructAI enemy)
        {
            enemy.OnDied -= HandleEnemyDied;
            _aliveEnemies.Remove(enemy);

            if (_state == AnchorState.Active && _aliveEnemies.Count == 0)
            {
                ClearAnchor();
            }
        }

        private void ClearAnchor()
        {
            _state = AnchorState.Cleared;
            if (animator != null) animator.SetTrigger(HashCleared);
            DisableCoreGlow();
        }

        private void DisableCoreGlow()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            foreach (Renderer r in renderers)
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name.IndexOf(coreMaterialName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        r.GetPropertyBlock(_mpb, i);
                        _mpb.SetColor(PropEmissionColor, Color.black);
                        r.SetPropertyBlock(_mpb, i);
                    }
                }
            }
        }

        private void OnGUI()
        {
            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter
            };

            if (_state == AnchorState.Idle && _playerInRange)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 150f, Screen.height - 90f, 300f, 36f), "[E] Activate Combat Anchor", style);
            }
            else if (_state == AnchorState.Active)
            {
                GUI.Box(new Rect(20f, 20f, 240f, 36f), $"Swarm Remaining: {_aliveEnemies.Count}/{spawnCount}", style);
            }
            else if (_state == AnchorState.Cleared)
            {
                GUI.Box(new Rect(20f, 20f, 240f, 36f), "Combat Anchor CLEARED!", style);
            }
        }
    }
}
