using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Delayed floor AoE telegraph ring + explosion used by BombSlime detonation and MagmaTitan Phase-2 meteors.
    /// Supports friendly-fire chain reactions against nearby enemies!
    /// </summary>
    public class GroundHazardRing : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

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

            // 12-segment hollow perimeter ring so tiles, traps, and hero stay crisp inside the telegraph!
            var ringMpb = new MaterialPropertyBlock();
            ringMpb.SetColor(BaseColorId, _sparkColor);
            ringMpb.SetColor(EmissionId, _sparkColor * 1.15f);
            const int segCount = 12;
            float segLen = (2f * Mathf.PI * _radius / segCount) * 1.08f;
            for (int i = 0; i < segCount; i++)
            {
                float ang = (360f / segCount) * i;
                float rad = ang * Mathf.Deg2Rad;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = $"RingSeg_{i}";
                seg.transform.SetParent(transform, false);
                seg.transform.localPosition = new Vector3(Mathf.Sin(rad) * _radius, 0.03f, Mathf.Cos(rad) * _radius);
                seg.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
                seg.transform.localScale = new Vector3(segLen, 0.035f, 0.14f);
                var segMr = seg.GetComponent<MeshRenderer>();
                if (matRing != null) segMr.sharedMaterial = matRing;
                segMr.SetPropertyBlock(ringMpb);
                var segCol = seg.GetComponent<Collider>();
                if (segCol != null) Destroy(segCol);
            }

            // Inner expanding charge disc with softer tinted emission so overlapping rings never blow out
            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inner.name = "InnerCharge";
            inner.transform.SetParent(transform, false);
            inner.transform.localPosition = new Vector3(0f, 0.018f, 0f);
            inner.transform.localScale = new Vector3(0.2f, 0.014f, 0.2f);
            var innerMr = inner.GetComponent<MeshRenderer>();
            if (matFill != null) innerMr.sharedMaterial = matFill;
            var fillMpb = new MaterialPropertyBlock();
            fillMpb.SetColor(BaseColorId, _sparkColor * 0.55f);
            fillMpb.SetColor(EmissionId, _sparkColor * 0.35f);
            innerMr.SetPropertyBlock(fillMpb);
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
