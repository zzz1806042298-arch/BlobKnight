using System;
using System.Collections;
using UnityEngine;

namespace BlobKnight
{
    public enum PickupKind
    {
        EnergyOrb,
        GoldCoin,
        HealHeart
    }

    /// <summary>
    /// Soul Knight style dropped loot orb/coin/heart: arcs out on drop, bobs gently,
    /// magnetically zips toward the hero when close, and triggers pop + burst + blip + floating text.
    /// </summary>
    public class PickupItem : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Action<PickupItem> _onRelease;

        private PickupKind _kind;
        private int _value;
        private Color _color;
        private Transform _heroTransform;
        private HeroStats _heroStats;

        private Vector3 _dropStart;
        private Vector3 _dropTarget;
        private float _dropElapsed;
        private float _dropDuration = 0.34f;
        private bool _active;
        private bool _collected;

        private void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        public void Spawn(Vector3 origin, PickupKind kind, int value, Transform hero, HeroStats stats, Action<PickupItem> releaseCb)
        {
            _kind = kind;
            _value = value;
            _heroTransform = hero;
            _heroStats = stats;
            _onRelease = releaseCb;
            _dropElapsed = 0f;
            _active = true;
            _collected = false;

            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float dist = UnityEngine.Random.Range(0.75f, 1.85f);
            _dropStart = origin + new Vector3(0f, 0.45f, 0f);
            _dropTarget = new Vector3(
                Mathf.Clamp(origin.x + Mathf.Cos(angle) * dist, -9.8f, 9.8f),
                0.38f,
                Mathf.Clamp(origin.z + Mathf.Sin(angle) * dist, -6.8f, 6.8f));

            transform.position = _dropStart;

            switch (kind)
            {
                case PickupKind.GoldCoin:
                    _color = Palette.AccentGold;
                    transform.localScale = new Vector3(0.32f, 0.32f, 0.12f);
                    break;
                case PickupKind.HealHeart:
                    _color = Palette.AccentHeal;
                    transform.localScale = new Vector3(0.34f, 0.34f, 0.34f);
                    break;
                default:
                    _color = Palette.AccentEnergy;
                    transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
                    break;
            }

            if (_renderer != null)
            {
                _renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, _color);
                _mpb.SetColor(EmissionId, _color * 1.45f);
                _renderer.SetPropertyBlock(_mpb);
            }

            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_active || _collected) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            transform.Rotate(0f, 165f * dt, 0f, Space.World);

            // 1. Initial scatter arc
            if (_dropElapsed < _dropDuration)
            {
                _dropElapsed += dt;
                float t = Mathf.Clamp01(_dropElapsed / _dropDuration);
                Vector3 pos = Vector3.Lerp(_dropStart, _dropTarget, Ease.OutCubic(t));
                pos.y += Mathf.Sin(t * Mathf.PI) * 0.95f;
                transform.position = pos;
                return;
            }

            // 2. Idle hover & magnetic attraction toward hero
            float bobY = 0.38f + Mathf.Sin(Time.time * 4.5f + transform.position.x) * 0.08f;
            if (_heroTransform != null)
            {
                Vector3 toHero = _heroTransform.position + new Vector3(0f, 0.65f, 0f) - transform.position;
                float dist = toHero.magnitude;
                float magnetRadius = _heroStats != null ? _heroStats.PickupMagnetRadius : 4.2f;

                if (dist <= 0.85f)
                {
                    Collect();
                    return;
                }

                if (dist < magnetRadius)
                {
                    float pullSpeed = Mathf.Lerp(15f, 5.5f, dist / magnetRadius);
                    transform.position += toHero.normalized * (pullSpeed * dt);
                    return;
                }
            }

            Vector3 p = transform.position;
            p.y = bobY;
            transform.position = p;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_active || _collected || _dropElapsed < _dropDuration * 0.55f) return;
            if (other.GetComponentInParent<BlobHeroController>() != null)
                Collect();
        }

        private void Collect()
        {
            if (_collected) return;
            _collected = true;
            _active = false;

            string label = "";
            switch (_kind)
            {
                case PickupKind.GoldCoin:
                    GameLoop.Instance?.AddCoins(_value);
                    label = $"+{_value} G";
                    break;
                case PickupKind.HealHeart:
                    _heroStats?.Heal(_value);
                    label = $"+{_value} HP";
                    break;
                default:
                    _heroStats?.RestoreEnergy(_value);
                    label = $"+{_value} MP";
                    break;
            }

            Vector3 popPos = _heroTransform != null ? _heroTransform.position + new Vector3(0f, 1.55f, 0f) : transform.position;
            CombatPoolManager.Instance?.PlayHitSparks(transform.position, _color, 10);
            CombatPoolManager.Instance?.ShowFloatingText(popPos, label, _color, 4.4f, 0.65f);
            CombatAudio.Instance?.PlayPickup();

            // Gentle collector scale-pop feel feedback
            if (_heroTransform != null)
            {
                Transform bodyVisual = _heroTransform.Find("BodyVisual");
                if (bodyVisual != null && CombatPoolManager.Instance != null)
                    CombatPoolManager.Instance.TriggerCollectorPop(bodyVisual);
            }

            gameObject.SetActive(false);
            _onRelease?.Invoke(this);
        }
    }
}
