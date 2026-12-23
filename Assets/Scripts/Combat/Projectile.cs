using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Pooled cel-shaded glowing projectile supporting Soul Knight roguelike modifiers:
    /// wall ricochet bouncing, multi-enemy piercing, and explosive AoE splash!
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Action<Projectile> _releaseCallback;

        private Vector3 _direction;
        private float _speed;
        private int _damage;
        private bool _isCrit;
        private float _knockback;
        private bool _fromPlayer;
        private float _lifeRemaining;
        private float _radius;
        private int _bouncesLeft;
        private int _pierceLeft;
        private float _splashRadius;
        private bool _applyFreeze;
        private bool _applyChainLightning;
        private Color _tint;
        private bool _active;

        private readonly RaycastHit[] _hits = new RaycastHit[10];
        private readonly HashSet<EnemyBase> _hitEnemies = new HashSet<EnemyBase>();

        public bool FromPlayer => _fromPlayer;
        public bool IsActive => _active;

        private void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        public void Launch(
            Vector3 startPos, Vector3 dir, float speed, int damage, bool isCrit,
            float knockback, bool fromPlayer, float scale, Color color,
            float maxLifetime, Action<Projectile> onRelease,
            int bounces = 0, int pierce = 0, float splashRadius = 0f,
            bool applyFreeze = false, bool applyChainLightning = false)
        {
            _releaseCallback = onRelease;
            dir.y = 0f;
            _direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            _speed = speed;
            _damage = damage;
            _isCrit = isCrit;
            _knockback = knockback;
            _fromPlayer = fromPlayer;
            _lifeRemaining = maxLifetime;
            _radius = Mathf.Max(0.14f, scale * 0.55f);
            _bouncesLeft = Mathf.Max(0, bounces);
            _pierceLeft = Mathf.Max(0, pierce);
            _splashRadius = Mathf.Max(0f, splashRadius);
            _applyFreeze = applyFreeze;
            _applyChainLightning = applyChainLightning;
            _tint = color;
            _active = true;
            _hitEnemies.Clear();

            transform.position = startPos;
            transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);
            transform.localScale = new Vector3(scale, scale, scale * (fromPlayer ? 1.45f : 1.0f));

            if (_renderer != null)
            {
                _renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, color);
                _mpb.SetColor(EmissionId, color * (isCrit ? 2.4f : 1.7f));
                _renderer.SetPropertyBlock(_mpb);
            }

            gameObject.SetActive(true);
        }

        public void ForceDestroyBySkill()
        {
            Despawn(true, transform.position);
        }

        private void Update()
        {
            if (!_active) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _lifeRemaining -= dt;
            if (_lifeRemaining <= 0f)
            {
                Despawn(false);
                return;
            }

            float stepDist = _speed * dt;
            int hitCount = Physics.SphereCastNonAlloc(
                transform.position, _radius, _direction, _hits, stepDist + 0.05f,
                ~0, QueryTriggerInteraction.Collide);

            float closestDist = float.MaxValue;
            RaycastHit bestHit = default;
            bool hitValid = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _hits[i].collider;
                if (col == null) continue;

                if (col.isTrigger)
                {
                    if (_fromPlayer)
                    {
                        var e = col.GetComponentInParent<EnemyBase>();
                        if (e != null && !_hitEnemies.Contains(e) && _hits[i].distance < closestDist)
                        {
                            closestDist = _hits[i].distance;
                            bestHit = _hits[i];
                            hitValid = true;
                        }
                    }
                    continue;
                }

                if (_fromPlayer && col.GetComponentInParent<BlobHeroController>() != null)
                    continue;
                if (!_fromPlayer && col.GetComponentInParent<EnemyBase>() != null)
                    continue;

                if (_fromPlayer)
                {
                    var e = col.GetComponentInParent<EnemyBase>();
                    if (e != null && _hitEnemies.Contains(e))
                        continue;
                }

                if (_hits[i].distance < closestDist)
                {
                    closestDist = _hits[i].distance;
                    bestHit = _hits[i];
                    hitValid = true;
                }
            }

            if (hitValid)
            {
                Vector3 hitPoint = bestHit.point != Vector3.zero ? bestHit.point : transform.position + _direction * closestDist;
                Collider hitCol = bestHit.collider;

                if (_fromPlayer)
                {
                    EnemyBase enemy = hitCol.GetComponentInParent<EnemyBase>();
                    if (enemy != null)
                    {
                        _hitEnemies.Add(enemy);
                        enemy.TakeDamage(_damage, _isCrit, _direction * _knockback, hitPoint);
                        if (_applyFreeze)
                            enemy.ApplyFreeze(1.35f);
                        if (_applyChainLightning)
                            ApplyChainLightning(enemy);
                        if (_splashRadius > 0.1f)
                            ApplySplashDamage(hitPoint, enemy);

                        if (_pierceLeft > 0)
                        {
                            _pierceLeft--;
                            CombatPoolManager.Instance?.PlayHitSparks(hitPoint, _tint, 6);
                            transform.position += _direction * (stepDist + 0.25f);
                            return;
                        }

                        Despawn(true, hitPoint);
                        return;
                    }
                }
                else
                {
                    HeroStats hero = hitCol.GetComponentInParent<HeroStats>();
                    if (hero != null)
                    {
                        bool hurt = hero.TakeDamage(_damage);
                        if (hurt)
                        {
                            CombatAudio.Instance?.PlayPlayerHurt(hero.CurrentShield > 0);
                            CombatFeedback.Instance?.Shake(0.32f);
                            CombatFeedback.Instance?.HitStop(0.05f);
                        }
                        Despawn(true, hitPoint);
                        return;
                    }
                }

                // Hit wall or pillar: ricochet bounce if bounces remaining!
                if (_bouncesLeft > 0)
                {
                    _bouncesLeft--;
                    Vector3 normal = bestHit.normal;
                    normal.y = 0f;
                    if (normal.sqrMagnitude < 0.001f) normal = -_direction;
                    normal.Normalize();
                    _direction = Vector3.Reflect(_direction, normal).normalized;
                    transform.position = hitPoint + normal * (_radius + 0.08f);
                    transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);
                    _hitEnemies.Clear(); // bounced bullet can hit enemies on the rebound!
                    CombatPoolManager.Instance?.PlayHitSparks(hitPoint, _tint, 6);
                    CombatAudio.Instance?.PlayUiClick();
                    return;
                }

                if (_fromPlayer && _splashRadius > 0.1f)
                    ApplySplashDamage(hitPoint, null);

                Despawn(true, hitPoint);
                return;
            }

            transform.position += _direction * stepDist;
        }

        private void ApplyChainLightning(EnemyBase originEnemy)
        {
            if (originEnemy == null) return;
            Vector3 originPos = originEnemy.transform.position + new Vector3(0f, 0.85f, 0f);
            var list = WaveArenaManager.ActiveEnemies;

            // Find up to 2 nearest other living enemies within 5.2m
            EnemyBase best1 = null, best2 = null;
            float d1 = 5.2f * 5.2f, d2 = 5.2f * 5.2f;
            for (int i = 0; i < list.Count; i++)
            {
                EnemyBase e = list[i];
                if (e == null || e.IsDead || e == originEnemy) continue;
                float sq = (e.transform.position - originEnemy.transform.position).sqrMagnitude;
                if (sq < d1)
                {
                    d2 = d1; best2 = best1;
                    d1 = sq; best1 = e;
                }
                else if (sq < d2)
                {
                    d2 = sq; best2 = e;
                }
            }

            int arcDmg = Mathf.Max(6, Mathf.RoundToInt(_damage * 0.55f));
            bool zappedAny = false;
            if (best1 != null && !best1.IsDead)
            {
                zappedAny = true;
                CombatPoolManager.Instance?.SpawnLightningBeam(originPos, best1.transform.position + new Vector3(0f, 0.85f, 0f));
                best1.TakeDamage(arcDmg, false, Vector3.zero, best1.transform.position + new Vector3(0f, 0.7f, 0f));
                CombatPoolManager.Instance?.PlayHitSparks(best1.transform.position + new Vector3(0f, 0.8f, 0f), Palette.LightningCyan, 6);
            }
            if (best2 != null && !best2.IsDead)
            {
                zappedAny = true;
                CombatPoolManager.Instance?.SpawnLightningBeam(originPos, best2.transform.position + new Vector3(0f, 0.85f, 0f));
                best2.TakeDamage(arcDmg, false, Vector3.zero, best2.transform.position + new Vector3(0f, 0.7f, 0f));
                CombatPoolManager.Instance?.PlayHitSparks(best2.transform.position + new Vector3(0f, 0.8f, 0f), Palette.LightningCyan, 6);
            }
            if (zappedAny)
                CombatAudio.Instance?.PlayLightningZap();
        }

        private void ApplySplashDamage(Vector3 center, EnemyBase alreadyHit)
        {
            CombatPoolManager.Instance?.PlayHitSparks(center, Palette.AccentFire, 18);
            CombatFeedback.Instance?.Shake(0.18f);

            int splashDmg = Mathf.Max(6, Mathf.RoundToInt(_damage * 0.65f));
            var list = WaveArenaManager.ActiveEnemies;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i >= list.Count) continue;
                EnemyBase e = list[i];
                if (e == null || e.IsDead || e == alreadyHit) continue;
                Vector3 delta = e.transform.position - center;
                delta.y = 0f;
                if (delta.magnitude <= _splashRadius)
                {
                    Vector3 pushDir = delta.sqrMagnitude > 0.01f ? delta.normalized : _direction;
                    e.TakeDamage(splashDmg, false, pushDir * (_knockback * 0.8f), e.transform.position);
                }
            }
        }

        private void Despawn(bool spawnImpactVfx, Vector3? impactPoint = null)
        {
            if (!_active) return;
            _active = false;
            if (spawnImpactVfx)
            {
                Vector3 p = impactPoint ?? transform.position;
                CombatPoolManager.Instance?.PlayHitSparks(p, _isCrit ? Palette.CritGold : _tint, _isCrit ? 12 : 7);
            }
            gameObject.SetActive(false);
            _releaseCallback?.Invoke(this);
        }
    }
}
