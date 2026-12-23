using System.Collections.Generic;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Cycling floor spike grate hazard placed in Combat, Trial, and Stage 4 Boss rooms.
    /// Damages both the hero (1 dmg) and enemies (18 dmg) kited over the active spikes!
    /// </summary>
    public class FloorSpikeTrap : MonoBehaviour
    {
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private const float TotalCycle = 3.8f;
        private const float IdleEnd = 2.2f;
        private const float WarnEnd = 2.85f;

        private Transform _hero;
        private HeroStats _heroStats;
        private Transform _spikesRoot;
        private Renderer[] _warnRenderers;
        private MaterialPropertyBlock _mpb;

        private float _timer;
        private float _heroHitCooldown;
        private bool _forceActive;
        private readonly Dictionary<EnemyBase, float> _enemyCooldowns = new Dictionary<EnemyBase, float>();
        private readonly List<EnemyBase> _expiredEnemies = new List<EnemyBase>();

        public bool IsActivePhase => _forceActive || _timer >= WarnEnd;

        public void Initialize(
            Transform hero, HeroStats stats,
            Material matPlate, Material matSpike, Material matWarn, float phaseOffset = 0f)
        {
            _hero = hero;
            _heroStats = stats;
            _mpb = new MaterialPropertyBlock();
            _timer = Mathf.Repeat(phaseOffset, TotalCycle);

            // Recessed metal grate plate
            MakePart("GratePlate", transform, new Vector3(0f, 0.025f, 0f), new Vector3(2.1f, 0.05f, 2.1f), matPlate);

            // 4 glowing warning border strips
            var warnList = new List<Renderer>(4);
            Vector3[] borderPos =
            {
                new Vector3( 0.00f, 0.045f,  1.00f),
                new Vector3( 0.00f, 0.045f, -1.00f),
                new Vector3( 1.00f, 0.045f,  0.00f),
                new Vector3(-1.00f, 0.045f,  0.00f)
            };
            Vector3[] borderScale =
            {
                new Vector3(2.16f, 0.04f, 0.14f),
                new Vector3(2.16f, 0.04f, 0.14f),
                new Vector3(0.14f, 0.04f, 2.00f),
                new Vector3(0.14f, 0.04f, 2.00f)
            };
            for (int i = 0; i < 4; i++)
            {
                var strip = MakePart($"WarnBorder_{i}", transform, borderPos[i], borderScale[i], matWarn);
                warnList.Add(strip.GetComponent<Renderer>());
            }
            _warnRenderers = warnList.ToArray();

            // 3x3 spike array under SpikesRoot
            var spikesGo = new GameObject("SpikesRoot");
            spikesGo.transform.SetParent(transform, false);
            spikesGo.transform.localPosition = new Vector3(0f, -0.34f, 0f);
            _spikesRoot = spikesGo.transform;

            for (int gx = -1; gx <= 1; gx++)
            {
                for (int gz = -1; gz <= 1; gz++)
                {
                    MakePart($"Spike_{gx}_{gz}", _spikesRoot,
                        new Vector3(gx * 0.56f, 0f, gz * 0.56f),
                        new Vector3(0.13f, 0.56f, 0.13f),
                        matSpike);
                }
            }

            ApplyVisualState();
        }

        public void ForceActiveForShowcase()
        {
            _forceActive = true;
            _timer = WarnEnd + 0.1f;
            ApplyVisualState();
            DealTrapDamage();
        }

        private void Update()
        {
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_heroHitCooldown > 0f)
                _heroHitCooldown = Mathf.Max(0f, _heroHitCooldown - dt);

            TickEnemyCooldowns(dt);

            if (!_forceActive)
            {
                _timer += dt;
                if (_timer >= TotalCycle)
                    _timer -= TotalCycle;
            }

            ApplyVisualState();

            if (IsActivePhase)
                DealTrapDamage();
        }

        private void ApplyVisualState()
        {
            if (_spikesRoot == null) return;

            float targetY;
            Color warnEmissive;

            if (IsActivePhase)
            {
                targetY = 0.24f;
                warnEmissive = Palette.TrapWarn * 2.1f;
            }
            else if (_timer >= IdleEnd)
            {
                targetY = -0.12f;
                float pulse = 0.72f + 0.28f * Mathf.Abs(Mathf.Sin(Time.time * 22f));
                warnEmissive = Palette.TrapWarn * (1.4f * pulse);
            }
            else
            {
                targetY = -0.34f;
                warnEmissive = Palette.TrapWarn * 0.22f;
            }

            Vector3 lp = _spikesRoot.localPosition;
            lp.y = Mathf.Lerp(lp.y, targetY, _forceActive ? 1f : Mathf.Clamp01(Time.deltaTime * 18f));
            _spikesRoot.localPosition = lp;

            if (_warnRenderers != null && _mpb != null)
            {
                for (int i = 0; i < _warnRenderers.Length; i++)
                {
                    if (_warnRenderers[i] == null) continue;
                    _warnRenderers[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor(EmissionId, warnEmissive);
                    _warnRenderers[i].SetPropertyBlock(_mpb);
                }
            }
        }

        private void DealTrapDamage()
        {
            Vector3 center = transform.position;

            if (_hero != null && _heroStats != null && !_heroStats.IsDead && _heroHitCooldown <= 0f)
            {
                float dx = Mathf.Abs(_hero.position.x - center.x);
                float dz = Mathf.Abs(_hero.position.z - center.z);
                if (dx <= 1.05f && dz <= 1.05f)
                {
                    if (_heroStats.TakeDamage(1))
                    {
                        _heroHitCooldown = 0.65f;
                        CombatAudio.Instance?.PlayPlayerHurt(_heroStats.CurrentShield > 0);
                        CombatFeedback.Instance?.Shake(0.24f);
                        CombatPoolManager.Instance?.PlayHitSparks(_hero.position + new Vector3(0f, 0.45f, 0f), Palette.TrapWarn, 10);
                    }
                }
            }

            var enemies = WaveArenaManager.ActiveEnemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (i >= enemies.Count) continue;
                EnemyBase e = enemies[i];
                if (e == null || e.IsDead) continue;
                if (_enemyCooldowns.ContainsKey(e)) continue;

                float dx = Mathf.Abs(e.transform.position.x - center.x);
                float dz = Mathf.Abs(e.transform.position.z - center.z);
                if (dx <= 1.05f && dz <= 1.05f)
                {
                    _enemyCooldowns[e] = 0.45f;
                    e.TakeDamage(18, false, Vector3.up * 0f, e.transform.position + new Vector3(0f, 0.4f, 0f));
                    CombatPoolManager.Instance?.PlayHitSparks(e.transform.position + new Vector3(0f, 0.35f, 0f), Palette.TrapWarn, 8);
                }
            }
        }

        private void TickEnemyCooldowns(float dt)
        {
            if (_enemyCooldowns.Count == 0) return;
            _expiredEnemies.Clear();
            var keys = new List<EnemyBase>(_enemyCooldowns.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                EnemyBase e = keys[i];
                if (e == null || e.IsDead)
                {
                    _expiredEnemies.Add(e);
                    continue;
                }
                float next = _enemyCooldowns[e] - dt;
                if (next <= 0f)
                    _expiredEnemies.Add(e);
                else
                    _enemyCooldowns[e] = next;
            }
            for (int i = 0; i < _expiredEnemies.Count; i++)
                _enemyCooldowns.Remove(_expiredEnemies[i]);
        }

        private static GameObject MakePart(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (mat != null)
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            return go;
        }
    }
}
