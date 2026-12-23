using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Delayed floor AoE telegraph ring + explosion used by BombSlime detonation and MagmaTitan Phase-2 meteors.
    /// Supports friendly-fire chain reactions against nearby enemies!
    /// </summary>
    public class GroundHazardRing : MonoBehaviour
    {
        private float _radius;
        private float _delay;
        private float _elapsed;
        private int _heroDamage;
        private int _friendlyFireEnemyDamage;
        private Transform _hero;
        private HeroStats _heroStats;
        private Transform _innerFill;
        private Color _sparkColor;
        private bool _detonated;

        public void Initialize(
            float radius, float delaySeconds, int heroDamage, int friendlyFireEnemyDamage,
            Transform hero, HeroStats heroStats, Material matRing, Material matFill, Color sparkColor)
        {
            _radius = Mathf.Max(0.8f, radius);
            _delay = Mathf.Max(0.2f, delaySeconds);
            _heroDamage = heroDamage;
            _friendlyFireEnemyDamage = friendlyFireEnemyDamage;
            _hero = hero;
            _heroStats = heroStats;
            _sparkColor = sparkColor;

            Vector3 p = transform.position;
            p.y = 0f;
            transform.position = p;

            // Outer telegraph ring
            var outer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outer.name = "OuterRing";
            outer.transform.SetParent(transform, false);
            outer.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            outer.transform.localScale = new Vector3(_radius * 2f, 0.02f, _radius * 2f);
            if (matRing != null) outer.GetComponent<MeshRenderer>().sharedMaterial = matRing;
            var outerCol = outer.GetComponent<Collider>();
            if (outerCol != null) Destroy(outerCol);

            // Inner expanding charge disc
            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inner.name = "InnerCharge";
            inner.transform.SetParent(transform, false);
            inner.transform.localPosition = new Vector3(0f, 0.036f, 0f);
            inner.transform.localScale = new Vector3(0.2f, 0.025f, 0.2f);
            if (matFill != null) inner.GetComponent<MeshRenderer>().sharedMaterial = matFill;
            var innerCol = inner.GetComponent<Collider>();
            if (innerCol != null) Destroy(innerCol);
            _innerFill = inner.transform;
        }

        private void Update()
        {
            if (_detonated) return;
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _delay);

            if (_innerFill != null)
            {
                float pulse = t > 0.72f ? (1f + 0.06f * Mathf.Sin(_elapsed * 38f)) : 1f;
                float diam = Mathf.Lerp(0.18f, _radius * 2f, t) * pulse;
                _innerFill.localScale = new Vector3(diam, 0.025f, diam);
            }

            if (_elapsed >= _delay)
                Detonate();
        }

        private void Detonate()
        {
            if (_detonated) return;
            _detonated = true;

            Vector3 center = transform.position;
            if (_hero != null && _heroStats != null)
            {
                Vector3 d = _hero.position - center;
                d.y = 0f;
                if (d.magnitude <= _radius)
                {
                    bool hurt = _heroStats.TakeDamage(_heroDamage);
                    if (hurt)
                    {
                        CombatAudio.Instance?.PlayPlayerHurt(_heroStats.CurrentShield > 0);
                        CombatFeedback.Instance?.Shake(0.36f);
                        CombatFeedback.Instance?.HitStop(0.05f);
                    }
                }
            }

            if (_friendlyFireEnemyDamage > 0)
            {
                var list = WaveArenaManager.ActiveEnemies;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (i >= list.Count) continue;
                    EnemyBase e = list[i];
                    if (e == null || e.IsDead) continue;
                    Vector3 d = e.transform.position - center;
                    d.y = 0f;
                    if (d.magnitude <= _radius)
                    {
                        Vector3 away = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
                        e.TakeDamage(_friendlyFireEnemyDamage, true, away * 10f, e.transform.position);
                    }
                }
            }

            CombatPoolManager.Instance?.PlayHitSparks(center + new Vector3(0f, 0.6f, 0f), _sparkColor, 24);
            CombatAudio.Instance?.PlayEnemyDeath();
            CombatFeedback.Instance?.Shake(0.28f);
            Destroy(gameObject);
        }
    }
}
