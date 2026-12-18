using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aksara.VFX
{
    public class ArcaneRailgunVFX : MonoBehaviour
    {
        [Header("Playback")]
        public bool autoLoop = true;
        public float cycleDuration = 5.4f;
        [Range(0f, 1f)] public float normalizedTime = 0f;

        [Header("Colors (HDR)")]
        [ColorUsage(true, true)] public Color cyanCore = new Color(0.2f, 2.2f, 3.5f, 1f);
        [ColorUsage(true, true)] public Color magentaArcane = new Color(3.2f, 0.3f, 2.4f, 1f);
        [ColorUsage(true, true)] public Color goldRune = new Color(3.5f, 2.1f, 0.4f, 1f);
        [ColorUsage(true, true)] public Color whiteHot = new Color(4.5f, 4.8f, 5.5f, 1f);

        [Header("Layout")]
        public float beamLength = 26f;

        // Runtime references
        private float _timer;
        private bool _built;

        // Materials
        private Material _matCyan;
        private Material _matMagenta;
        private Material _matGold;
        private Material _matWhite;
        private Material _matDarkMetal;
        private Material _matParticleAdditive;

        // Components
        private Transform _muzzle;
        private Transform _coreSphere;
        private Transform _coreOuter;
        private Transform _targetMonolith;
        private Vector3 _targetBasePos;

        private readonly List<Transform> _runeRings = new List<Transform>();
        private readonly List<Transform> _pylons = new List<Transform>();
        private readonly List<Vector3> _pylonBaseDirs = new List<Vector3>();

        private readonly List<LineRenderer> _lightningArcs = new List<LineRenderer>();
        private LineRenderer _mainBeam;
        private LineRenderer _outerBeam;
        private LineRenderer _helixA;
        private LineRenderer _helixB;

        private readonly List<Transform> _shockwaveRings = new List<Transform>();
        private Transform _impactSphere;
        private Transform _impactRing;

        private ParticleSystem _chargeParticles;
        private ParticleSystem _muzzleSparks;
        private ParticleSystem _impactExplosion;

        private Light _chargeLight;
        private Light _impactLight;

        private Camera _cam;
        private Vector3 _camBasePos;
        private Quaternion _camBaseRot;
        private float _camBaseFov = 55f;

        private ChromaticAberration _chromatic;
        private Bloom _bloom;

        private bool _firedBurstThisCycle;

        private void Start()
        {
            BuildAll();
            _timer = 0f;
            _firedBurstThisCycle = false;
        }

        private void Update()
        {
            if (!_built) return;

            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                _timer = 0f;
                _firedBurstThisCycle = false;
            }

            _timer += Time.deltaTime;
            if (_timer >= cycleDuration)
            {
                if (autoLoop)
                {
                    _timer %= cycleDuration;
                    _firedBurstThisCycle = false;
                }
                else
                {
                    _timer = cycleDuration;
                }
            }

            normalizedTime = _timer / cycleDuration;
            EvaluateAnimation(_timer);
        }

        private void BuildAll()
        {
            if (_built) return;
            _built = true;

            CreateMaterials();

            _muzzle = new GameObject("MuzzleOrigin").transform;
            _muzzle.SetParent(transform, false);
            _muzzle.localPosition = new Vector3(0f, 2.5f, -8f);

            BuildPylons();
            BuildRuneRings();
            BuildCore();
            BuildLightningArcs();
            BuildBeams();
            BuildShockwaveRings();
            BuildTargetAndImpact();
            BuildParticles();
            BuildLights();

            _cam = Camera.main;
            if (_cam != null)
            {
                _camBasePos = _cam.transform.position;
                _camBaseRot = _cam.transform.rotation;
                _camBaseFov = _cam.fieldOfView;
            }

            var vol = FindFirstObjectByType<Volume>();
            if (vol != null && vol.profile != null)
            {
                vol.profile.TryGet(out _chromatic);
                vol.profile.TryGet(out _bloom);
            }
        }

        private void CreateMaterials()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null) particleShader = unlitShader;

            _matCyan = MakeGlowMat(unlitShader, cyanCore);
            _matMagenta = MakeGlowMat(unlitShader, magentaArcane);
            _matGold = MakeGlowMat(unlitShader, goldRune);
            _matWhite = MakeGlowMat(unlitShader, whiteHot);

            _matDarkMetal = new Material(litShader);
            _matDarkMetal.SetColor("_BaseColor", new Color(0.05f, 0.06f, 0.1f, 1f));
            _matDarkMetal.SetFloat("_Metallic", 0.85f);
            _matDarkMetal.SetFloat("_Smoothness", 0.78f);

            _matParticleAdditive = new Material(particleShader);
            _matParticleAdditive.SetColor("_BaseColor", whiteHot);
            if (_matParticleAdditive.HasProperty("_Surface")) _matParticleAdditive.SetFloat("_Surface", 1f);
            if (_matParticleAdditive.HasProperty("_Blend")) _matParticleAdditive.SetFloat("_Blend", 2f); // Additive
            _matParticleAdditive.renderQueue = 3000;
        }

        private Material MakeGlowMat(Shader shader, Color hdrColor)
        {
            var m = new Material(shader);
            m.SetColor("_BaseColor", hdrColor);
            m.SetColor("_Color", hdrColor);
            return m;
        }

        private void BuildPylons()
        {
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                _pylonBaseDirs.Add(dir);

                var pylonRoot = new GameObject($"RailPylon_{i}").transform;
                pylonRoot.SetParent(_muzzle, false);
                pylonRoot.localPosition = dir * 1.6f;
                pylonRoot.localRotation = Quaternion.Euler(0f, 0f, i * 90f + 45f);

                // Dark metallic chassis
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(pylonRoot, false);
                body.transform.localScale = new Vector3(0.32f, 0.22f, 3.6f);
                body.transform.localPosition = new Vector3(0f, 0f, -0.4f);
                body.GetComponent<Renderer>().sharedMaterial = _matDarkMetal;

                // Glowing energy rail strip
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(strip.GetComponent<Collider>());
                strip.transform.SetParent(pylonRoot, false);
                strip.transform.localScale = new Vector3(0.08f, 0.08f, 3.8f);
                strip.transform.localPosition = new Vector3(-0.16f, 0f, -0.3f);
                strip.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? _matCyan : _matMagenta;

                _pylons.Add(pylonRoot);
            }
        }

        private void BuildRuneRings()
        {
            float[] radii = { 2.2f, 3.4f, 4.7f };
            float[] zOffsets = { 0.8f, 2.2f, 3.8f };
            Material[] mats = { _matCyan, _matMagenta, _matGold };

            for (int r = 0; r < 3; r++)
            {
                var ringRoot = new GameObject($"RuneRing_{r}").transform;
                ringRoot.SetParent(_muzzle, false);
                ringRoot.localPosition = new Vector3(0f, 0f, zOffsets[r]);

                // Main circle line
                var lr = ringRoot.gameObject.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.loop = true;
                lr.widthMultiplier = 0.07f;
                lr.sharedMaterial = mats[r];
                int segs = 64;
                lr.positionCount = segs;
                for (int i = 0; i < segs; i++)
                {
                    float a = (i / (float)segs) * Mathf.PI * 2f;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radii[r], Mathf.Sin(a) * radii[r], 0f));
                }

                // Geometric rune ticks around the ring
                int tickCount = 12 + r * 6;
                for (int t = 0; t < tickCount; t++)
                {
                    float a = (t / (float)tickCount) * Mathf.PI * 2f;
                    var tick = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(tick.GetComponent<Collider>());
                    tick.transform.SetParent(ringRoot, false);
                    float tickLen = (t % 3 == 0) ? 0.45f : 0.2f;
                    tick.transform.localScale = new Vector3(tickLen, 0.06f, 0.06f);
                    tick.transform.localPosition = new Vector3(Mathf.Cos(a) * (radii[r] + 0.15f), Mathf.Sin(a) * (radii[r] + 0.15f), 0f);
                    tick.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    tick.GetComponent<Renderer>().sharedMaterial = mats[r];
                }

                _runeRings.Add(ringRoot);
            }
        }

        private void BuildCore()
        {
            var inner = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(inner.GetComponent<Collider>());
            inner.name = "PlasmaCoreInner";
            inner.transform.SetParent(_muzzle, false);
            inner.GetComponent<Renderer>().sharedMaterial = _matWhite;
            _coreSphere = inner.transform;

            var outer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(outer.GetComponent<Collider>());
            outer.name = "PlasmaCoreOuter";
            outer.transform.SetParent(_muzzle, false);
            outer.GetComponent<Renderer>().sharedMaterial = _matCyan;
            _coreOuter = outer.transform;
        }

        private void BuildLightningArcs()
        {
            for (int i = 0; i < 6; i++)
            {
                var go = new GameObject($"LightningArc_{i}");
                go.transform.SetParent(_muzzle, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.positionCount = 10;
                lr.widthMultiplier = 0.06f;
                lr.sharedMaterial = (i % 2 == 0) ? _matCyan : _matWhite;
                lr.enabled = false;
                _lightningArcs.Add(lr);
            }
        }

        private void BuildBeams()
        {
            _mainBeam = CreateBeamLine("MainBeamCore", _matWhite, 2);
            _outerBeam = CreateBeamLine("OuterBeamAura", _matCyan, 2);
            _helixA = CreateBeamLine("HelixRibbonA", _matMagenta, 72);
            _helixB = CreateBeamLine("HelixRibbonB", _matGold, 72);
        }

        private LineRenderer CreateBeamLine(string name, Material mat, int count)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_muzzle, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = count;
            lr.sharedMaterial = mat;
            lr.numCapVertices = 6;
            lr.enabled = false;
            return lr;
        }

        private void BuildShockwaveRings()
        {
            for (int i = 0; i < 6; i++)
            {
                var go = new GameObject($"ShockwaveRing_{i}");
                go.transform.SetParent(_muzzle, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.loop = true;
                lr.widthMultiplier = 0.14f;
                lr.sharedMaterial = (i % 2 == 0) ? _matCyan : _matMagenta;
                int segs = 40;
                lr.positionCount = segs;
                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    lr.SetPosition(s, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
                }
                go.SetActive(false);
                _shockwaveRings.Add(go.transform);
            }
        }

        private void BuildTargetAndImpact()
        {
            var monolith = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(monolith.GetComponent<Collider>());
            monolith.name = "TargetMonolith";
            monolith.transform.SetParent(_muzzle, false);
            _targetBasePos = new Vector3(0f, 0f, beamLength);
            monolith.transform.localPosition = _targetBasePos;
            monolith.transform.localScale = new Vector3(2.2f, 4.8f, 2.2f);
            monolith.GetComponent<Renderer>().sharedMaterial = _matDarkMetal;
            _targetMonolith = monolith.transform;

            // Glowing crystal core inside monolith
            var crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(crystal.GetComponent<Collider>());
            crystal.transform.SetParent(_targetMonolith, false);
            crystal.transform.localScale = new Vector3(0.35f, 0.85f, 1.05f);
            crystal.GetComponent<Renderer>().sharedMaterial = _matMagenta;

            // Impact shockwave sphere
            var imp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(imp.GetComponent<Collider>());
            imp.name = "ImpactSphere";
            imp.transform.SetParent(_muzzle, false);
            imp.transform.localPosition = _targetBasePos;
            imp.GetComponent<Renderer>().sharedMaterial = _matWhite;
            imp.SetActive(false);
            _impactSphere = imp.transform;

            // Impact vertical ring
            var impRing = new GameObject("ImpactRing");
            impRing.transform.SetParent(_muzzle, false);
            impRing.transform.localPosition = _targetBasePos;
            var lr = impRing.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.widthMultiplier = 0.22f;
            lr.sharedMaterial = _matGold;
            int segs = 48;
            lr.positionCount = segs;
            for (int s = 0; s < segs; s++)
            {
                float a = (s / (float)segs) * Mathf.PI * 2f;
                lr.SetPosition(s, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
            }
            impRing.SetActive(false);
            _impactRing = impRing.transform;
        }

        private void BuildParticles()
        {
            // 1. Inward charging particles
            var chargeGo = new GameObject("ChargeParticles");
            chargeGo.transform.SetParent(_muzzle, false);
            _chargeParticles = chargeGo.AddComponent<ParticleSystem>();
            var main = _chargeParticles.main;
            main.startLifetime = 0.55f;
            main.startSpeed = -8f;
            main.startSize = 0.14f;
            main.startColor = cyanCore;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shape = _chargeParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 4.5f;
            var emission = _chargeParticles.emission;
            emission.rateOverTime = 0f;
            var r1 = chargeGo.GetComponent<ParticleSystemRenderer>();
            r1.sharedMaterial = _matParticleAdditive;

            // 2. Muzzle sparks burst
            var muzzleGo = new GameObject("MuzzleSparks");
            muzzleGo.transform.SetParent(_muzzle, false);
            _muzzleSparks = muzzleGo.AddComponent<ParticleSystem>();
            var m2 = _muzzleSparks.main;
            m2.loop = false;
            m2.startLifetime = 0.7f;
            m2.startSpeed = new ParticleSystem.MinMaxCurve(10f, 26f);
            m2.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            m2.startColor = goldRune;
            m2.gravityModifier = 0.4f;
            var s2 = _muzzleSparks.shape;
            s2.shapeType = ParticleSystemShapeType.Cone;
            s2.angle = 28f;
            s2.radius = 0.5f;
            var e2 = _muzzleSparks.emission;
            e2.rateOverTime = 0f;
            var r2 = muzzleGo.GetComponent<ParticleSystemRenderer>();
            r2.sharedMaterial = _matParticleAdditive;

            // 3. Impact explosion burst
            var impGo = new GameObject("ImpactExplosion");
            impGo.transform.SetParent(_muzzle, false);
            impGo.transform.localPosition = _targetBasePos;
            _impactExplosion = impGo.AddComponent<ParticleSystem>();
            var m3 = _impactExplosion.main;
            m3.loop = false;
            m3.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
            m3.startSpeed = new ParticleSystem.MinMaxCurve(6f, 22f);
            m3.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
            m3.startColor = magentaArcane;
            m3.gravityModifier = 0.6f;
            var s3 = _impactExplosion.shape;
            s3.shapeType = ParticleSystemShapeType.Sphere;
            s3.radius = 0.8f;
            var e3 = _impactExplosion.emission;
            e3.rateOverTime = 0f;
            var r3 = impGo.GetComponent<ParticleSystemRenderer>();
            r3.sharedMaterial = _matParticleAdditive;
        }

        private void BuildLights()
        {
            var l1Go = new GameObject("ChargeLight");
            l1Go.transform.SetParent(_muzzle, false);
            _chargeLight = l1Go.AddComponent<Light>();
            _chargeLight.type = LightType.Point;
            _chargeLight.color = new Color(0.25f, 0.85f, 1f);
            _chargeLight.range = 18f;
            _chargeLight.intensity = 0f;

            var l2Go = new GameObject("ImpactLight");
            l2Go.transform.SetParent(_muzzle, false);
            l2Go.transform.localPosition = _targetBasePos + new Vector3(0f, 1f, -2f);
            _impactLight = l2Go.AddComponent<Light>();
            _impactLight.type = LightType.Point;
            _impactLight.color = new Color(1f, 0.35f, 0.85f);
            _impactLight.range = 24f;
            _impactLight.intensity = 0f;
        }

        private void EvaluateAnimation(float t)
        {
            // Phase timings:
            // 0.00 - 2.15 : Charge-up & Arcane Summoning
            // 2.15 - 2.40 : Singularity Compression (Anticipation)
            // 2.40 - 3.60 : OVERKILL RAILGUN DISCHARGE
            // 3.60 - 5.40 : Cooldown & Reset

            float shakeStrength = 0f;
            float fovOffset = 0f;
            float chromIntensity = 0.05f;

            // Idle monolith hover
            if (_targetMonolith != null)
            {
                _targetMonolith.localPosition = _targetBasePos + new Vector3(0f, Mathf.Sin(t * 2.2f) * 0.25f, 0f);
                _targetMonolith.localRotation = Quaternion.Euler(0f, t * 22f, 0f);
            }

            if (t < 2.15f)
            {
                // === PHASE 1: CHARGE-UP ===
                float p = Mathf.Clamp01(t / 2.15f);
                float ease = p * p;

                // Pylons open outward and vibrate
                for (int i = 0; i < _pylons.Count; i++)
                {
                    float jitter = ease * 0.08f;
                    Vector3 vib = new Vector3(Random.Range(-jitter, jitter), Random.Range(-jitter, jitter), 0f);
                    _pylons[i].localPosition = _pylonBaseDirs[i] * Mathf.Lerp(1.3f, 2.25f, ease) + vib;
                }

                // Rune rings expand and accelerate
                for (int r = 0; r < _runeRings.Count; r++)
                {
                    float dir = (r % 2 == 0) ? 1f : -1f;
                    float scale = Mathf.Lerp(0.05f, 1.0f, Mathf.Clamp01(p * 1.4f - r * 0.15f));
                    _runeRings[r].localScale = Vector3.one * scale;
                    _runeRings[r].Rotate(0f, 0f, dir * (60f + ease * 420f) * Time.deltaTime);
                }

                // Core grows
                float coreScale = Mathf.Lerp(0.05f, 1.35f, ease) + Mathf.Sin(t * 28f) * 0.06f * ease;
                _coreSphere.localScale = Vector3.one * (coreScale * 0.72f);
                _coreOuter.localScale = Vector3.one * coreScale;

                // Lightning arcs crackle between pylons and core
                UpdateLightning(true, ease);

                // Beams off
                SetBeamsActive(false);
                SetShockwavesActive(false);
                _impactSphere.gameObject.SetActive(false);
                _impactRing.gameObject.SetActive(false);

                // Inward charge particles
                var em = _chargeParticles.emission;
                em.rateOverTime = Mathf.Lerp(20f, 160f, ease);

                _chargeLight.intensity = Mathf.Lerp(1f, 16f, ease);
                _impactLight.intensity = 0f;

                shakeStrength = ease * 0.14f;
                fovOffset = -ease * 7f; // dramatic zoom-in
                chromIntensity = Mathf.Lerp(0.05f, 0.25f, ease);
            }
            else if (t < 2.40f)
            {
                // === PHASE 2: SINGULARITY COMPRESSION (ANTICIPATION) ===
                float p = (t - 2.15f) / 0.25f;

                for (int i = 0; i < _pylons.Count; i++)
                {
                    _pylons[i].localPosition = _pylonBaseDirs[i] * Mathf.Lerp(2.25f, 1.15f, p);
                }

                for (int r = 0; r < _runeRings.Count; r++)
                {
                    _runeRings[r].localScale = Vector3.one * Mathf.Lerp(1.0f, 0.45f, p);
                    _runeRings[r].Rotate(0f, 0f, ((r % 2 == 0) ? 1f : -1f) * 600f * Time.deltaTime);
                }

                float s = Mathf.Lerp(1.35f, 0.22f, p);
                _coreSphere.localScale = Vector3.one * s;
                _coreOuter.localScale = Vector3.one * (s * 1.15f);

                UpdateLightning(true, 1f);
                var em = _chargeParticles.emission;
                em.rateOverTime = 0f;

                _chargeLight.intensity = Mathf.Lerp(16f, 28f, p);
                fovOffset = Mathf.Lerp(-7f, -11f, p);
                chromIntensity = 0.4f;
            }
            else if (t < 3.60f)
            {
                // === PHASE 3: OVERKILL RAILGUN DISCHARGE ===
                float p = (t - 2.40f) / 1.20f;
                float power = Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI);
                if (p < 0.18f) power = Mathf.Lerp(1.4f, 1.0f, p / 0.18f);

                if (!_firedBurstThisCycle)
                {
                    _firedBurstThisCycle = true;
                    _muzzleSparks.Emit(95);
                    _impactExplosion.Emit(160);
                }

                // Pylons recoil backward & flare wide
                float recoil = Mathf.Exp(-p * 6f);
                for (int i = 0; i < _pylons.Count; i++)
                {
                    _pylons[i].localPosition = _pylonBaseDirs[i] * (2.6f + recoil * 0.6f) + new Vector3(0f, 0f, -recoil * 1.4f);
                }

                // Rune rings blast wide
                for (int r = 0; r < _runeRings.Count; r++)
                {
                    _runeRings[r].localScale = Vector3.one * (1.25f + recoil * 0.4f);
                    _runeRings[r].Rotate(0f, 0f, ((r % 2 == 0) ? 1f : -1f) * 850f * Time.deltaTime);
                }

                // Core flares
                _coreSphere.localScale = Vector3.one * (1.6f * power);
                _coreOuter.localScale = Vector3.one * (2.2f * power);

                UpdateLightning(true, power);

                // Main + Outer + Double Helix Beams!
                SetBeamsActive(true);
                float coreWidth = Mathf.Max(0.02f, 0.85f * power + Mathf.Sin(t * 90f) * 0.12f * power);
                _mainBeam.widthMultiplier = coreWidth;
                _mainBeam.SetPosition(0, Vector3.zero);
                _mainBeam.SetPosition(1, new Vector3(0f, 0f, beamLength));

                _outerBeam.widthMultiplier = coreWidth * 2.15f;
                _outerBeam.SetPosition(0, Vector3.zero);
                _outerBeam.SetPosition(1, new Vector3(0f, 0f, beamLength));

                UpdateHelix(_helixA, t, 1f, 0f, 1.35f * power, 0.22f * power);
                UpdateHelix(_helixB, t, -1f, Mathf.PI, 1.65f * power, 0.16f * power);

                // Mach Shockwave Rings blasting down the barrel
                for (int i = 0; i < _shockwaveRings.Count; i++)
                {
                    float ringT = (p * 2.6f - i * 0.14f);
                    bool vis = ringT > 0f && ringT < 1f;
                    _shockwaveRings[i].gameObject.SetActive(vis);
                    if (vis)
                    {
                        _shockwaveRings[i].localPosition = new Vector3(0f, 0f, Mathf.Lerp(0.5f, beamLength, ringT));
                        float rad = Mathf.Lerp(1.2f, 4.8f, ringT);
                        _shockwaveRings[i].localScale = new Vector3(rad, rad, 1f);
                    }
                }

                // Impact explosion sphere & ring
                _impactSphere.gameObject.SetActive(true);
                float impScale = Mathf.Lerp(5.8f, 0.2f, p * p) + Mathf.Sin(t * 70f) * 0.35f * (1f - p);
                _impactSphere.localScale = Vector3.one * Mathf.Max(0.01f, impScale);

                _impactRing.gameObject.SetActive(true);
                float impRingScale = Mathf.Lerp(1.5f, 11.5f, Mathf.Sqrt(p));
                _impactRing.localScale = Vector3.one * impRingScale;

                // Violent target monolith rattle
                if (_targetMonolith != null)
                {
                    float rattle = (1f - p) * 0.55f;
                    _targetMonolith.localPosition += new Vector3(Random.Range(-rattle, rattle), Random.Range(-rattle, rattle), recoil * 1.1f);
                }

                _chargeLight.intensity = 42f * power;
                _impactLight.intensity = 55f * (1f - p);

                shakeStrength = Mathf.Exp(-p * 3.5f) * 0.85f;
                fovOffset = Mathf.Exp(-p * 4.5f) * 14f; // huge FOV kick!
                chromIntensity = Mathf.Lerp(0.95f, 0.1f, p);
            }
            else
            {
                // === PHASE 4: COOLDOWN & RESET ===
                float p = (t - 3.60f) / (cycleDuration - 3.60f);

                for (int i = 0; i < _pylons.Count; i++)
                {
                    _pylons[i].localPosition = Vector3.Lerp(_pylons[i].localPosition, _pylonBaseDirs[i] * 1.3f, Time.deltaTime * 4f);
                }

                for (int r = 0; r < _runeRings.Count; r++)
                {
                    _runeRings[r].localScale = Vector3.one * Mathf.Lerp(1.25f, 0.05f, p);
                    _runeRings[r].Rotate(0f, 0f, ((r % 2 == 0) ? 1f : -1f) * Mathf.Lerp(300f, 20f, p) * Time.deltaTime);
                }

                _coreSphere.localScale = Vector3.one * Mathf.Lerp(0.3f, 0.02f, p);
                _coreOuter.localScale = Vector3.one * Mathf.Lerp(0.4f, 0.02f, p);

                UpdateLightning(false, 0f);
                SetBeamsActive(false);
                SetShockwavesActive(false);
                _impactSphere.gameObject.SetActive(false);
                _impactRing.gameObject.SetActive(false);

                var em = _chargeParticles.emission;
                em.rateOverTime = 0f;

                _chargeLight.intensity = Mathf.Lerp(6f, 0f, p);
                _impactLight.intensity = Mathf.Lerp(8f, 0f, p);
            }

            // Apply Camera Shake + FOV + Chromatic Aberration
            if (_cam != null)
            {
                Vector3 shake = new Vector3(
                    Random.Range(-shakeStrength, shakeStrength),
                    Random.Range(-shakeStrength, shakeStrength),
                    0f);
                _cam.transform.position = _camBasePos + shake;
                _cam.transform.rotation = _camBaseRot;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, _camBaseFov + fovOffset, Time.deltaTime * 14f);
            }

            if (_chromatic != null)
            {
                _chromatic.intensity.value = chromIntensity;
            }
        }

        private void UpdateLightning(bool active, float intensity)
        {
            for (int i = 0; i < _lightningArcs.Count; i++)
            {
                var lr = _lightningArcs[i];
                lr.enabled = active;
                if (!active) continue;

                Vector3 start = _pylons[i % _pylons.Count].localPosition;
                Vector3 end = Vector3.zero;
                int count = lr.positionCount;
                for (int k = 0; k < count; k++)
                {
                    float f = k / (float)(count - 1);
                    Vector3 pt = Vector3.Lerp(start, end, f);
                    if (k > 0 && k < count - 1)
                    {
                        float amp = 0.45f * intensity;
                        pt += new Vector3(Random.Range(-amp, amp), Random.Range(-amp, amp), Random.Range(-amp, amp));
                    }
                    lr.SetPosition(k, pt);
                }
            }
        }

        private void UpdateHelix(LineRenderer lr, float t, float dir, float phaseOffset, float radius, float width)
        {
            lr.widthMultiplier = Mathf.Max(0.01f, width);
            int count = lr.positionCount;
            for (int i = 0; i < count; i++)
            {
                float f = i / (float)(count - 1);
                float z = f * beamLength;
                float angle = f * Mathf.PI * 10f * dir - t * 28f * dir + phaseOffset;
                float r = radius * Mathf.Sin(f * Mathf.PI * 0.85f + 0.15f);
                lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, z));
            }
        }

        private void SetBeamsActive(bool active)
        {
            _mainBeam.enabled = active;
            _outerBeam.enabled = active;
            _helixA.enabled = active;
            _helixB.enabled = active;
        }

        private void SetShockwavesActive(bool active)
        {
            for (int i = 0; i < _shockwaveRings.Count; i++)
            {
                _shockwaveRings[i].gameObject.SetActive(active);
            }
        }
    }
}
