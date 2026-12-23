using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Soft organic flicker for dungeon wall torches (light intensity + cel flame scale).
    /// </summary>
    public class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private Light pointLight;
        [SerializeField] private Transform flameVisual;
        [SerializeField] private float baseIntensity = 3.2f;
        [SerializeField] private float flickerAmp = 0.55f;
        [SerializeField] private float flickerSpeed = 6.5f;

        private float _seed;
        private Vector3 _baseFlameScale;

        public void Bind(Light lightRef, Transform flameRef, float intensity = 3.2f)
        {
            pointLight = lightRef;
            flameVisual = flameRef;
            baseIntensity = intensity;
        }

        private void Awake()
        {
            _seed = Random.Range(0f, 100f);
            if (flameVisual != null)
                _baseFlameScale = flameVisual.localScale;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * flickerSpeed);
            float delta = (n - 0.5f) * 2f;

            if (pointLight != null)
                pointLight.intensity = baseIntensity + delta * flickerAmp;

            if (flameVisual != null)
            {
                float sy = 1f + delta * 0.14f;
                float sxz = 1f - delta * 0.06f;
                flameVisual.localScale = new Vector3(_baseFlameScale.x * sxz, _baseFlameScale.y * sy, _baseFlameScale.z * sxz);
            }
        }
    }
}
