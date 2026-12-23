using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Smoothed yaw-free proxy transform followed by Cinemachine so the top-down camera
    /// never whips with the hero's rotation while giving subtle look-ahead in movement/aim direction.
    /// </summary>
    public class TopDownLookAheadTarget : MonoBehaviour
    {
        [SerializeField] private Transform heroTransform;
        [SerializeField] private BlobHeroController heroController;
        [SerializeField] private float lookAheadDistance = 1.6f;
        [SerializeField] private float smoothSpeed = 7.5f;

        private Vector3 _currentOffset;

        public void Bind(Transform hero, BlobHeroController controller)
        {
            heroTransform = hero;
            heroController = controller;
            if (hero != null)
                transform.position = hero.position;
        }

        private void LateUpdate()
        {
            if (heroTransform == null) return;

            Vector3 desiredOffset = Vector3.zero;
            if (heroController != null)
            {
                Vector3 velDir = heroController.Velocity;
                velDir.y = 0f;
                if (velDir.sqrMagnitude > 0.25f)
                    desiredOffset = velDir.normalized * (lookAheadDistance * heroController.NormalizedSpeed);
                else
                    desiredOffset = heroController.AimDirection * (lookAheadDistance * 0.35f);
            }

            float k = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
            _currentOffset = Vector3.Lerp(_currentOffset, desiredOffset, k);
            transform.position = heroTransform.position + _currentOffset;
            transform.rotation = Quaternion.identity;
        }
    }
}
