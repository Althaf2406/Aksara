# Aksara

Isometric Spell-Programming & Ricochet Action Game built in **Unity 6 (URP)**.

## Core Gameplay Loop (Wave 1 + Jalur A)
- **Isometric Movement & Aiming:** 8-directional WASD movement relative to the `48°/45°` isometric camera, Dash (`Space`/`Left Shift`), and shoulder-height (`Y = 1.1m`) mouse raycast aiming.
- **Spell-Programming + Bullet Time:** Press `Tab` or `Right-Click` to enter Bullet Time (`0.12x` time scale) and edit a 5-slot syntax bar (`MULTI x3`, `REPEAT x2`, `TURN 45°`, `BOUNCE +2`, `CRIMSON`, `GLITCH`).
- **Ricochet & Kinetic Scaling:** `Physics.SphereCast` pooled `SpellShard` projectiles bounce off `MirrorWall` surfaces with scaling speed, damage, and visual Z-elongation.
- **Combat Anchor & Swarm AI:** Interact (`E`) at the central `POI-05 Combat Anchor` to spawn NavMesh-driven `ENT-04 Swarm Construct` enemies with hover, pullback-lunge attacks, hit flash, and 2D shatter VFX.

## Test Scene
Open `Assets/_Aksara/Scenes/SCN_Wave1_CombatTest.unity` and press **Play**.
