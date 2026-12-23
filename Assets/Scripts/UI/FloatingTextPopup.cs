using System;
using TMPro;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Pooled world-space floating text popup for damage numbers, crits, and pickup feedback.
    /// </summary>
    public class FloatingTextPopup : MonoBehaviour
    {
        private TextMeshPro _tmp;
        private Action<FloatingTextPopup> _onRelease;
        private Vector3 _velocity;
        private float _elapsed;
        private float _duration;
        private float _baseScale;
        private Color _baseColor;
        private bool _active;

        private void Awake()
        {
            EnsureTmp();
        }

        private void EnsureTmp()
        {
            if (_tmp != null) return;
            _tmp = GetComponent<TextMeshPro>();
            if (_tmp == null) _tmp = gameObject.AddComponent<TextMeshPro>();
            _tmp.alignment = TextAlignmentOptions.Center;
            _tmp.fontStyle = FontStyles.Bold;
            _tmp.textWrappingMode = TextWrappingModes.NoWrap;
            _tmp.sortingOrder = 50;
        }

        public void Show(
            Vector3 worldPos, string text, Color color, TMP_FontAsset font,
            float fontSize, float duration, Action<FloatingTextPopup> releaseCallback)
        {
            EnsureTmp();
            _onRelease = releaseCallback;
            _duration = Mathf.Max(0.2f, duration);
            _elapsed = 0f;
            _baseColor = color;
            _baseScale = 1f;
            _active = true;

            transform.position = worldPos + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), 0.1f, UnityEngine.Random.Range(-0.12f, 0.12f));
            transform.localScale = Vector3.one * 0.2f;
            _velocity = new Vector3(UnityEngine.Random.Range(-0.45f, 0.45f), 2.15f, 0f);

            if (font != null) _tmp.font = font;
            _tmp.fontSize = fontSize;
            _tmp.text = text;
            _tmp.color = color;
            _tmp.outlineWidth = 0.22f;
            _tmp.outlineColor = Palette.ShadowTint;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_active) return;

            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _duration);

            transform.position += _velocity * dt;
            _velocity.y = Mathf.Lerp(2.15f, 0.35f, t);

            // Face main camera cleanly
            Camera cam = Camera.main;
            if (cam != null)
                transform.rotation = cam.transform.rotation;

            // Pop in with OutBack then gently settle
            float scale = t < 0.28f
                ? Mathf.Lerp(0.35f, _baseScale * 1.15f, Ease.OutBack(t / 0.28f))
                : Mathf.Lerp(_baseScale * 1.15f, _baseScale * 0.85f, (t - 0.28f) / 0.72f);
            transform.localScale = Vector3.one * scale;

            // Fade out cleanly in final 35%
            float alpha = t > 0.65f ? 1f - (t - 0.65f) / 0.35f : 1f;
            _tmp.color = Palette.WithAlpha(_baseColor, alpha);

            if (_elapsed >= _duration)
            {
                _active = false;
                gameObject.SetActive(false);
                _onRelease?.Invoke(this);
            }
        }
    }
}
