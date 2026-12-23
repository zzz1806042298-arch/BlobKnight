using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Soft indigo contact shadow disc anchored on the dungeon floor underneath its parent character,
    /// scaling subtly as the character hops or levitates.
    /// </summary>
    public class GroundShadowDisc : MonoBehaviour
    {
        [SerializeField] private Material shadowMaterial;
        [SerializeField] private float baseRadius = 0.72f;
        [SerializeField] private Transform trackedVisual;
        [SerializeField] private float groundY = 0.024f;

        private Transform _discTransform;

        public void Initialize(Material mat, float radius, Transform visualRoot = null)
        {
            shadowMaterial = mat;
            baseRadius = radius;
            trackedVisual = visualRoot;
            EnsureDisc();
        }

        private void Start()
        {
            EnsureDisc();
        }

        private void EnsureDisc()
        {
            if (_discTransform != null)
            {
                if (shadowMaterial != null)
                {
                    var mr = _discTransform.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = shadowMaterial;
                }
                return;
            }

            Transform existing = transform.Find("ContactShadowDisc");
            if (existing != null)
            {
                _discTransform = existing;
                if (shadowMaterial != null)
                {
                    var mr = _discTransform.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = shadowMaterial;
                }
                return;
            }

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ContactShadowDisc";
            quad.transform.SetParent(transform, false);
            var col = quad.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (shadowMaterial != null)
                renderer.sharedMaterial = shadowMaterial;

            _discTransform = quad.transform;
            UpdateDiscPose();
        }

        private void LateUpdate()
        {
            if (_discTransform == null) return;
            UpdateDiscPose();
        }

        private void UpdateDiscPose()
        {
            Vector3 parentPos = transform.position;
            _discTransform.position = new Vector3(parentPos.x, groundY, parentPos.z);
            _discTransform.rotation = Quaternion.Euler(90f, 0f, 0f);

            float hopY = trackedVisual != null ? Mathf.Max(0f, trackedVisual.localPosition.y) : 0f;
            float scaleFactor = Mathf.Clamp(1f - hopY * 0.25f, 0.55f, 1.05f);
            float diameter = baseRadius * 2f * scaleFactor;
            _discTransform.localScale = new Vector3(diameter, diameter, 1f);
        }
    }
}
