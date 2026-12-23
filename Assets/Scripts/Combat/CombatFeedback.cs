using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Single owner of Cinemachine Impulse screenshake and micro hit-stop freeze frames
    /// so impacts feel punchy and never fight Pause timeScale.
    /// </summary>
    public class CombatFeedback : MonoBehaviour
    {
        public static CombatFeedback Instance { get; private set; }

        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private float shakeMultiplier = 1f;

        private Coroutine _hitStopRoutine;
        private Coroutine _bulletTimeRoutine;

        private void Awake()
        {
            Instance = this;
            if (impulseSource == null)
                impulseSource = GetComponent<CinemachineImpulseSource>();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Shake(float strength)
        {
            if (impulseSource == null || strength <= 0.001f) return;
            Vector3 vel = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.5f, 0.5f), Random.Range(-1f, 1f)).normalized;
            impulseSource.GenerateImpulseWithVelocity(vel * (strength * shakeMultiplier));
        }

        public void HitStop(float durationSeconds = 0.045f)
        {
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running) return;
            if (_bulletTimeRoutine != null)
            {
                StopCoroutine(_bulletTimeRoutine);
                _bulletTimeRoutine = null;
            }
            if (_hitStopRoutine != null) StopCoroutine(_hitStopRoutine);
            _hitStopRoutine = StartCoroutine(DoHitStop(Mathf.Clamp(durationSeconds, 0.02f, 0.09f)));
        }

        public void TriggerBulletTime(float duration = 0.45f, float scale = 0.55f)
        {
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running) return;
            if (_hitStopRoutine != null) return;
            if (_bulletTimeRoutine != null) StopCoroutine(_bulletTimeRoutine);
            _bulletTimeRoutine = StartCoroutine(DoBulletTime(Mathf.Clamp(duration, 0.12f, 1.2f), Mathf.Clamp(scale, 0.25f, 0.85f)));
        }

        private IEnumerator DoHitStop(float duration)
        {
            Time.timeScale = 0.06f;
            yield return new WaitForSecondsRealtime(duration);
            if (GameLoop.Instance == null || GameLoop.Instance.State == RunState.Running)
                Time.timeScale = 1f;
            _hitStopRoutine = null;
        }

        private IEnumerator DoBulletTime(float duration, float scale)
        {
            Time.timeScale = scale;
            yield return new WaitForSecondsRealtime(duration);
            if (GameLoop.Instance == null || GameLoop.Instance.State == RunState.Running)
                Time.timeScale = 1f;
            _bulletTimeRoutine = null;
        }
    }
}
