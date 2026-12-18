using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aksara.Combat
{
    public class SpellProgram : MonoBehaviour
    {
        public const int MaxSlots = 5;

        [SerializeField] private List<SpellBlockType> activeBlocks = new List<SpellBlockType>
        {
            SpellBlockType.BounceBoost
        };

        public IReadOnlyList<SpellBlockType> ActiveBlocks => activeBlocks;
        public CompiledSpellConfig CurrentConfig { get; private set; }

        public event Action<CompiledSpellConfig> OnProgramChanged;

        private static readonly Color ColorCrimson = new Color(0.902f, 0.180f, 0.302f, 1f); // #E62E4D
        private static readonly Color ColorGlitch  = new Color(0.902f, 0.180f, 0.541f, 1f); // #E62E8A

        private void Awake()
        {
            if (activeBlocks == null)
            {
                activeBlocks = new List<SpellBlockType> { SpellBlockType.BounceBoost };
            }
            Compile();
        }

        public bool TryAddBlock(SpellBlockType block)
        {
            if (activeBlocks.Count >= MaxSlots) return false;
            activeBlocks.Add(block);
            Compile();
            return true;
        }

        public bool RemoveBlockAt(int index)
        {
            if (index < 0 || index >= activeBlocks.Count) return false;
            activeBlocks.RemoveAt(index);
            Compile();
            return true;
        }

        public void ClearBlocks()
        {
            activeBlocks.Clear();
            Compile();
        }

        public void SetBlocks(IEnumerable<SpellBlockType> blocks)
        {
            activeBlocks.Clear();
            if (blocks != null)
            {
                foreach (var b in blocks)
                {
                    if (activeBlocks.Count >= MaxSlots) break;
                    activeBlocks.Add(b);
                }
            }
            Compile();
        }

        public CompiledSpellConfig Compile()
        {
            CompiledSpellConfig cfg = CompiledSpellConfig.Default;

            for (int i = 0; i < activeBlocks.Count; i++)
            {
                switch (activeBlocks[i])
                {
                    case SpellBlockType.MultiShot3:
                        cfg.projectileCount += 2; // 1 -> 3 (stackable)
                        cfg.spreadAngle = 18f;
                        cfg.cooldown += 0.08f;
                        break;

                    case SpellBlockType.Repeat2:
                        cfg.repeatCount += 1; // 1 -> 2 (stackable)
                        cfg.repeatDelay = 0.12f;
                        cfg.cooldown += 0.10f;
                        break;

                    case SpellBlockType.Turn45:
                        cfg.launchYawOffset += 45f;
                        cfg.cooldown += 0.03f;
                        break;

                    case SpellBlockType.BounceBoost:
                        cfg.maxBounces += 2;
                        cfg.kineticBonusPerBounce += 0.15f;
                        cfg.cooldown += 0.05f;
                        break;

                    case SpellBlockType.ElementCrimson:
                        cfg.coreColor = ColorCrimson;
                        cfg.damageMultiplier *= 1.35f;
                        cfg.cooldown += 0.06f;
                        break;

                    case SpellBlockType.ElementGlitch:
                        cfg.coreColor = ColorGlitch;
                        cfg.speedMultiplier *= 1.35f;
                        cfg.cooldown += 0.05f;
                        break;
                }
            }

            CurrentConfig = cfg;
            OnProgramChanged?.Invoke(cfg);
            return cfg;
        }
    }
}
