using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace BlobKnight
{
    /// <summary>
    /// Zero-GC ObjectPool manager for projectiles (with active tracking for skill bullet-clear),
    /// pickups, floating combat popups, and pooled particle bursts.
    /// </summary>
    public class CombatPoolManager : MonoBehaviour
    {
        public static CombatPoolManager Instance { get; private set; }

        [Header("Shared Assets (wired by scene builder)")]
        [SerializeField] private Material projectileMaterial;
        [SerializeField] private Material pickupMaterial;
        [SerializeField] private Material particleMaterial;
        [SerializeField] private TMP_FontAsset popupFont;

        private ObjectPool<Projectile> _projectilePool;
        private ObjectPool<PickupItem> _pickupPool;
        private ObjectPool<FloatingTextPopup> _popupPool;
        private readonly List<Projectile> _activeProjectiles = new List<Projectile>();

        private ParticleSystem _sharedBurstPs;
        private ParticleSystem _sharedMilestonePs;
        private Coroutine _collectorPopRoutine;
        private Vector3 _collectorBaselineScale = Vector3.one;
        private Transform _collectorTarget;

        public void Configure(Material projMat, Material pickMat, Material partMat, TMP_FontAsset font)
        {
            projectileMaterial = projMat;
            pickupMaterial = pickMat;
            particleMaterial = partMat;
            popupFont = font;
        }

        private void Awake()
        {
            Instance = this;

            _projectilePool = new ObjectPool<Projectile>(
                createFunc: CreateProjectile,
                actionOnRelease: p =>
                {
                    _activeProjectiles.Remove(p);
                    p.gameObject.SetActive(false);
                },
                defaultCapacity: 64,
                maxSize: 260);

            _pickupPool = new ObjectPool<PickupItem>(
                createFunc: CreatePickup,
                actionOnRelease: p => p.gameObject.SetActive(false),
                defaultCapacity: 32,
                maxSize: 120);

            _popupPool = new ObjectPool<FloatingTextPopup>(
                createFunc: CreatePopup,
                actionOnRelease: p => p.gameObject.SetActive(false),
                defaultCapacity: 28,
                maxSize: 90);

            BuildSharedParticleSystems();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public Projectile SpawnProjectile(
            Vector3 startPos, Vector3 dir, float speed, int damage, bool isCrit,
            float knockback, bool fromPlayer, float scale, Color color, float maxLife = 2.6f,
            int bounces = 0, int pierce = 0, float splashRadius = 0f,
            bool applyFreeze = false, bool applyChainLightning = false)
        {
            Projectile p = _projectilePool.Get();
            _activeProjectiles.Add(p);
            p.Launch(startPos, dir, speed, damage, isCrit, knockback, fromPlayer, scale, color, maxLife,
                item => _projectilePool.Release(item), bounces, pierce, splashRadius, applyFreeze, applyChainLightning);
            return p;
        }

        public void SpawnLightningBeam(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.08f) return;

            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "ChainLightningBeam";
            beam.transform.position = (from + to) * 0.5f;
            beam.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            beam.transform.localScale = new Vector3(0.11f, 0.11f, dist);
            var col = beam.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = beam.GetComponent<MeshRenderer>();
            if (projectileMaterial != null) mr.sharedMaterial = projectileMaterial;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(Shader.PropertyToID("_BaseColor"), Palette.LightningCyan);
            mpb.SetColor(Shader.PropertyToID("_EmissionColor"), Palette.LightningCyan * 2.8f);
            mr.SetPropertyBlock(mpb);
            StartCoroutine(DestroyBeamSoon(beam, 0.15f));
        }

        private IEnumerator DestroyBeamSoon(GameObject beam, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (beam != null) Destroy(beam);
        }

        public int ClearEnemyProjectilesInRadius(Vector3 center, float radius)
        {
            int cleared = 0;
            float rSq = radius * radius;
            for (int i = _activeProjectiles.Count - 1; i >= 0; i--)
            {
                if (i >= _activeProjectiles.Count) continue;
                Projectile p = _activeProjectiles[i];
                if (p == null || !p.IsActive || p.FromPlayer) continue;
                Vector3 d = p.transform.position - center;
                d.y = 0f;
                if (d.sqrMagnitude <= rSq)
                {
                    p.ForceDestroyBySkill();
                    cleared++;
                }
            }
            return cleared;
        }

        public PickupItem SpawnPickup(Vector3 pos, PickupKind kind, int value, Transform hero, HeroStats stats)
        {
            PickupItem item = _pickupPool.Get();
            item.Spawn(pos, kind, value, hero, stats, released => _pickupPool.Release(released));
            return item;
        }

        public void ShowFloatingText(Vector3 worldPos, string text, Color color, float fontSize = 5.0f, float duration = 0.65f)
        {
            FloatingTextPopup pop = _popupPool.Get();
            pop.Show(worldPos, text, color, popupFont, fontSize, duration, released => _popupPool.Release(released));
        }

        public void PlayHitSparks(Vector3 worldPos, Color color, int count = 10)
        {
            if (_sharedBurstPs == null) return;
            var emitParams = new ParticleSystem.EmitParams
            {
                position = worldPos,
                startColor = color,
                applyShapeToPosition = true
            };
            _sharedBurstPs.Emit(emitParams, count);
        }

        public void PlayMilestoneConfetti(Vector3 worldPos)
        {
            if (_sharedMilestonePs == null) return;
            _sharedMilestonePs.transform.position = worldPos + new Vector3(0f, 0.8f, 0f);
            Color[] colors = { Palette.HeroBody, Palette.AccentEnergy, Palette.AccentFire, Palette.AccentHeal, Palette.PortalViolet };
            for (int i = 0; i < 42; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    startColor = colors[i % colors.Length],
                    applyShapeToPosition = true
                };
                _sharedMilestonePs.Emit(ep, 1);
            }
        }

        public void TriggerCollectorPop(Transform target)
        {
            if (target == null) return;
            if (_collectorPopRoutine != null && _collectorTarget != null)
            {
                StopCoroutine(_collectorPopRoutine);
                _collectorTarget.localScale = _collectorBaselineScale;
            }
            _collectorTarget = target;
            _collectorBaselineScale = target.localScale;
            _collectorPopRoutine = StartCoroutine(PopRoutine(target, _collectorBaselineScale));
        }

        private IEnumerator PopRoutine(Transform target, Vector3 baseScale)
        {
            yield return Ease.Tween(0.14f, k =>
            {
                if (target == null) return;
                float s = 1f + 0.16f * Mathf.Sin(k * Mathf.PI);
                target.localScale = baseScale * s;
            }, Ease.OutBack, unscaled: false);

            if (target != null)
                target.localScale = baseScale;
            _collectorPopRoutine = null;
        }

        private Projectile CreateProjectile()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "PooledProjectile";
            go.transform.SetParent(transform, false);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            if (projectileMaterial != null)
                go.GetComponent<MeshRenderer>().sharedMaterial = projectileMaterial;
            go.SetActive(false);
            return go.AddComponent<Projectile>();
        }

        private PickupItem CreatePickup()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "PooledPickup";
            go.transform.SetParent(transform, false);
            var col = go.GetComponent<SphereCollider>();
            if (col != null)
            {
                col.isTrigger = true;
                col.radius = 0.9f;
            }
            if (pickupMaterial != null)
                go.GetComponent<MeshRenderer>().sharedMaterial = pickupMaterial;
            go.SetActive(false);
            return go.AddComponent<PickupItem>();
        }

        private FloatingTextPopup CreatePopup()
        {
            var go = new GameObject("PooledFloatingText");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            return go.AddComponent<FloatingTextPopup>();
        }

        private void BuildSharedParticleSystems()
        {
            var burstGo = new GameObject("PooledHitSparks");
            burstGo.transform.SetParent(transform, false);
            _sharedBurstPs = burstGo.AddComponent<ParticleSystem>();
            var main = _sharedBurstPs.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, 6.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.gravityModifier = 0.65f;
            main.startColor = Palette.AccentEnergy;
            main.maxParticles = 280;

            var em = _sharedBurstPs.emission;
            em.enabled = false;

            var shape = _sharedBurstPs.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.22f;

            var sol = _sharedBurstPs.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            if (particleMaterial != null)
                burstGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;

            var confGo = new GameObject("PooledMilestoneConfetti");
            confGo.transform.SetParent(transform, false);
            _sharedMilestonePs = confGo.AddComponent<ParticleSystem>();
            var cMain = _sharedMilestonePs.main;
            cMain.playOnAwake = false;
            cMain.loop = false;
            cMain.simulationSpace = ParticleSystemSimulationSpace.World;
            cMain.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.35f);
            cMain.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 8.8f);
            cMain.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
            cMain.gravityModifier = 1.15f;
            cMain.startColor = Palette.HeroBody;
            cMain.maxParticles = 140;

            var cEm = _sharedMilestonePs.emission;
            cEm.enabled = false;

            var cShape = _sharedMilestonePs.shape;
            cShape.shapeType = ParticleSystemShapeType.Cone;
            cShape.angle = 36f;
            cShape.radius = 0.4f;
            cShape.rotation = new Vector3(-90f, 0f, 0f);

            var cSol = _sharedMilestonePs.sizeOverLifetime;
            cSol.enabled = true;
            cSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            if (particleMaterial != null)
                confGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
        }
    }
}
