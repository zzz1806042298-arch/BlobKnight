using Unity.Cinemachine;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Slow 3D orbiting backdrop camera (~5 deg/s) during the Title Screen (RunState.Ready),
    /// framing our yellow hero off-center (rule of thirds) in the live dungeon room and blending
    /// smoothly into CM_TopDownCam via Cinemachine Priority when the player starts the run.
    /// </summary>
    public class TitleOrbitCamera : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera titleCam;
        [SerializeField] private Transform heroTarget;
        [SerializeField] private float orbitRadius = 5.4f;
        [SerializeField] private float orbitHeight = 2.55f;
        [SerializeField] private float orbitSpeedDegPerSec = 5.2f;

        private float _angleDeg = 166f;

        public void Bind(CinemachineCamera cam, Transform hero)
        {
            titleCam = cam;
            heroTarget = hero;
        }

        private void Start()
        {
            if (titleCam == null)
                titleCam = GetComponent<CinemachineCamera>();
            if (heroTarget == null)
            {
                var ctrl = FindAnyObjectByType<BlobHeroController>();
                if (ctrl != null) heroTarget = ctrl.transform;
            }

            UpdateCameraPose(0f);
            SyncPriority();
        }

        private void LateUpdate()
        {
            bool isTitle = GameLoop.Instance == null || GameLoop.Instance.State == RunState.Ready;
            SyncPriority();

            if (!isTitle) return;

            _angleDeg = (_angleDeg + orbitSpeedDegPerSec * Time.unscaledDeltaTime) % 360f;
            UpdateCameraPose(_angleDeg);
        }

        private void SyncPriority()
        {
            if (titleCam == null) return;
            bool isTitle = GameLoop.Instance == null || GameLoop.Instance.State == RunState.Ready;
            int desired = isTitle ? 25 : 0;
            if (titleCam.Priority.Value != desired)
                titleCam.Priority.Value = desired;
        }

        private void UpdateCameraPose(float angleDeg)
        {
            if (heroTarget == null) return;

            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 pivot = heroTarget.position + new Vector3(0f, 0.92f, 0f);
            Vector3 offset = new Vector3(Mathf.Sin(rad) * orbitRadius, orbitHeight, Mathf.Cos(rad) * orbitRadius);
            transform.position = pivot + offset;

            Vector3 forward = (pivot - transform.position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            // Frame the yellow hero cleanly unobstructed in the center open band between title and bottom controls
            Vector3 lookPoint = pivot + right * 0.25f + new Vector3(0f, 0.12f, 0f);
            transform.rotation = Quaternion.LookRotation((lookPoint - transform.position).normalized, Vector3.up);
        }
    }
}
