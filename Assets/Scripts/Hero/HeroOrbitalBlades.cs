using System.Collections.Generic;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Orbiting golden star blades unlocked via the Legendary [环绕星刃] buff.
    /// Slices nearby monsters and vaporizes enemy bullets on contact!
    /// </summary>
    public class HeroOrbitalBlades : MonoBehaviour
    {
        private const int MaxBlades = 6;
        private const float OrbitRadius = 2.0f;
        private const float OrbitHeight = 0.78f;
        private const float OrbitSpeedDeg = 220f;

        [SerializeField] private Material matBladeGold;
        [SerializeField] private Material matBladeGlow;

        private HeroStats _stats;
        private Transform _orbitPivot;
        private readonly List<Transform> _blades = new List<Transform>();
        private readonly Dictionary<EnemyBase, float> _hitCooldowns = new Dictionary<EnemyBase, float>();
        private readonly List<EnemyBase> _expiredEnemies = new List<EnemyBase>();

        public int BladeCount => _blades.Count;

        public void Configure(Material gold, Material glow)
        {
            matBladeGold = gold;
            matBladeGlow = glow;
        }

        private void Awake()
        {
            _stats = GetComponent<HeroStats>();
            EnsurePivot();
        }

        private void EnsurePivot()
        {
            if (_orbitPivot != null) return;
            Transform existing = transform.Find("OrbitalBladesPivot");
            if (existing != null)
            {
                _orbitPivot = existing;
                return;
            }
            var go = new GameObject("OrbitalBladesPivot");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, OrbitHeight, 0f);
            _orbitPivot = go.transform;
        }

        public void AddBlades(int addCount)
        {
            if (addCount <= 0) return;
            EnsurePivot();
            int targetCount = Mathf.Clamp(_blades.Count + addCount, 0, MaxBlades);
            RebuildBlades(targetCount);
        }

        private void RebuildBlades(int count)
        {
            for (int i = _orbitPivot.childCount - 1; i >= 0; i--)
                Destroy(_orbitPivot.GetChild(i).gameObject);
            _blades.Clear();

            for (int i = 0; i < count; i++)
            {
                float angleDeg = (360f / count) * i;
                float rad = angleDeg * Mathf.Deg2Rad;
                var bladeGo = new GameObject($"StarBlade_{i}");
                bladeGo.transform.SetParent(_orbitPivot, false);
                bladeGo.transform.localPosition = new Vector3(Mathf.Cos(rad) * OrbitRadius, 0f, Mathf.Sin(rad) * OrbitRadius);

                MakePart(PrimitiveType.Cube, "BladeA", bladeGo.transform, Vector3.zero, new Vector3(0f, 0f, 0f), new Vector3(0.58f, 0.08f, 0.22f), matBladeGold);
                MakePart(PrimitiveType.Cube, "BladeB", bladeGo.transform, Vector3.zero, new Vector3(0f, 90f, 0f), new Vector3(0.58f, 0.08f, 0.22f), matBladeGold);
                MakePart(PrimitiveType.Sphere, "Core", bladeGo.transform, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), matBladeGlow);

                _blades.Add(bladeGo.transform);
            }
        }

        private void Update()
        {
            if (_blades.Count == 0 || _orbitPivot == null) return;
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _orbitPivot.Rotate(0f, OrbitSpeedDeg * dt, 0f, Space.Self);
            TickCooldowns(dt);

            float dmgMult = _stats != null ? _stats.DamageMultiplier : 1f;
            int sliceDmg = Mathf.Max(8, Mathf.RoundToInt(14f * dmgMult));
            var enemies = WaveArenaManager.ActiveEnemies;

            for (int b = 0; b < _blades.Count; b++)
            {
                Transform blade = _blades[b];
                if (blade == null) continue;
                blade.Rotate(0f, 360f * dt, 0f, Space.Self);

                Vector3 bladePos = blade.position;
                CombatPoolManager.Instance?.ClearEnemyProjectilesInRadius(bladePos, 0.68f);

                for (int eIdx = enemies.Count - 1; eIdx >= 0; eIdx--)
                {
                    if (eIdx >= enemies.Count) continue;
                    EnemyBase enemy = enemies[eIdx];
                    if (enemy == null || enemy.IsDead) continue;
                    if (_hitCooldowns.ContainsKey(enemy)) continue;

                    Vector3 delta = enemy.transform.position - bladePos;
                    delta.y = 0f;
                    if (delta.sqrMagnitude <= 0.98f * 0.98f)
                    {
                        _hitCooldowns[enemy] = 0.42f;
                        Vector3 push = delta.sqrMagnitude > 0.01f ? delta.normalized * 5.0f : Vector3.forward;
                        enemy.TakeDamage(sliceDmg, false, push, enemy.transform.position + new Vector3(0f, 0.6f, 0f));
                        CombatPoolManager.Instance?.PlayHitSparks(enemy.transform.position + new Vector3(0f, 0.65f, 0f), Palette.RarityGold, 7);
                    }
                }
            }
        }

        private void TickCooldowns(float dt)
        {
            if (_hitCooldowns.Count == 0) return;
            _expiredEnemies.Clear();
            var keys = new List<EnemyBase>(_hitCooldowns.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                EnemyBase e = keys[i];
                if (e == null || e.IsDead)
                {
                    _expiredEnemies.Add(e);
                    continue;
                }
                float next = _hitCooldowns[e] - dt;
                if (next <= 0f)
                    _expiredEnemies.Add(e);
                else
                    _hitCooldowns[e] = next;
            }
            for (int i = 0; i < _expiredEnemies.Count; i++)
                _hitCooldowns.Remove(_expiredEnemies[i]);
        }

        private static void MakePart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            if (mat != null)
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
        }
    }
}
