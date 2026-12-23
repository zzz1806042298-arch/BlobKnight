using System;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Pooled cel-shaded glowing projectile used by both the hero and ranged dungeon enemies.
    /// Uses continuous sphere-sweep checks so fast bullets never tunnel through pillars or targets.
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
        private Color _tint;
        private bool _active;

        private readonly RaycastHit[] _hits = new RaycastHit[8];

        private void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        public void Launch(
            Vector3 startPos, Vector3 dir, float speed, int damage, bool isCrit,
            float knockback, bool fromPlayer, float scale, Color color,
            float maxLifetime, Action<Projectile> onRelease)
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
            _tint = color;
            _active = true;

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

                // Ignore unrelated triggers like pickups or hero pickup sphere
                if (col.isTrigger)
                {
                    if (_fromPlayer && col.GetComponentInParent<EnemyBase>() != null)
                    {
                        if (_hits[i].distance < closestDist)
                        {
                            closestDist = _hits[i].distance;
                            bestHit = _hits[i];
                            hitValid = true;
                        }
                    }
                    continue;
                }

                // Ignore own faction solid colliders
                if (_fromPlayer && col.GetComponentInParent<BlobHeroController>() != null)
                    continue;
                if (!_fromPlayer && col.GetComponentInParent<EnemyBase>() != null)
                    continue;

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
                        enemy.TakeDamage(_damage, _isCrit, _direction * _knockback, hitPoint);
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

                // Hit a dungeon wall, pillar, or crate
                Despawn(true, hitPoint);
                return;
            }

            transform.position += _direction * stepDist;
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
