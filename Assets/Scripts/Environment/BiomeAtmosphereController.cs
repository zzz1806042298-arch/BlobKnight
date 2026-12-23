using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Controls per-biome atmospheric depth fog, directional light warmth tint, and a world-space
    /// floating ambient particle emitter (golden dust motes / rising magma embers / astral sparkles).
    /// </summary>
    public class BiomeAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Transform heroTransform;
        [SerializeField] private Material particleMaterial;

        private ParticleSystem _ambientPs;
        private Light _sunLight;
        private int _currentBiome = -1;

        public void Configure(Transform hero, Material matParticle)
        {
            heroTransform = hero;
            particleMaterial = matParticle;
        }

        private void Awake()
        {
            EnsureParticleSystem();
        }

        private void Start()
        {
            if (heroTransform == null)
            {
                var ctrl = FindAnyObjectByType<BlobHeroController>();
                if (ctrl != null) heroTransform = ctrl.transform;
            }
            EnsureSunLight();
            ApplyBiome(0);
        }

        private void LateUpdate()
        {
            if (_ambientPs != null && heroTransform != null)
            {
                Vector3 p = heroTransform.position;
                _ambientPs.transform.position = new Vector3(p.x, 2.5f, p.z);
            }
        }

        public void ApplyBiome(int biomeIndex)
        {
            if (_currentBiome == biomeIndex) return;
            _currentBiome = biomeIndex;

            EnsureSunLight();
            EnsureParticleSystem();

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 24f;
            RenderSettings.fogEndDistance = 58f;

            var main = _ambientPs.main;
            var vel = _ambientPs.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;

            switch (biomeIndex)
            {
                case 1: // Magma Forge: fiery rising embers
                    RenderSettings.fogColor = Palette.MagmaFog;
                    if (_sunLight != null)
                    {
                        _sunLight.color = Palette.KeyLightWarm;
                        _sunLight.intensity = 1.28f;
                    }
                    main.startColor = Palette.MagmaGlow;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.24f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                    vel.y = new ParticleSystem.MinMaxCurve(0.95f, 2.1f);
                    vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                    break;

                case 2: // Astral Sanctum: violet-gold starlight sparkles
                    RenderSettings.fogColor = Palette.AstralFog;
                    if (_sunLight != null)
                    {
                        _sunLight.color = Palette.RimTint;
                        _sunLight.intensity = 1.22f;
                    }
                    main.startColor = new ParticleSystem.MinMaxGradient(Palette.AstralGlow, Palette.AstralStarGold);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 4.4f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.28f, 0.28f);
                    vel.y = new ParticleSystem.MinMaxCurve(0.22f, 0.65f);
                    vel.z = new ParticleSystem.MinMaxCurve(-0.28f, 0.28f);
                    break;

                case 3: // Frost Clockwork: crisp drifting snow & ice crystals
                    RenderSettings.fogColor = Palette.FrostFog;
                    if (_sunLight != null)
                    {
                        _sunLight.color = Palette.FrostIce;
                        _sunLight.intensity = 1.24f;
                    }
                    main.startColor = new ParticleSystem.MinMaxGradient(Palette.FrostIce, Palette.DustMote);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 4.8f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.50f, -0.15f);
                    vel.y = new ParticleSystem.MinMaxCurve(-1.40f, -0.65f);
                    vel.z = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
                    break;

                default: // Crypt of Slimes: cozy drifting golden dust motes
                    RenderSettings.fogColor = Palette.CryptFog;
                    if (_sunLight != null)
                    {
                        _sunLight.color = Palette.KeyLightWarm;
                        _sunLight.intensity = 1.20f;
                    }
                    main.startColor = Palette.WithAlpha(Palette.DustMote, 0.68f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(3.0f, 5.2f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.20f, 0.20f);
                    vel.y = new ParticleSystem.MinMaxCurve(0.12f, 0.42f);
                    vel.z = new ParticleSystem.MinMaxCurve(-0.20f, 0.20f);
                    break;
            }

            if (!_ambientPs.isPlaying)
                _ambientPs.Play();
        }

        private void EnsureSunLight()
        {
            if (_sunLight != null) return;
            var lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    _sunLight = lights[i];
                    break;
                }
            }
        }

        private void EnsureParticleSystem()
        {
            if (_ambientPs != null) return;

            var go = new GameObject("BiomeAmbientParticles");
            go.transform.SetParent(transform, false);
            _ambientPs = go.AddComponent<ParticleSystem>();

            var main = _ambientPs.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            main.loop = true;
            main.maxParticles = 90;
            main.startSpeed = 0f;
            main.startColor = Palette.WithAlpha(Palette.DustMote, 0.68f);

            var emission = _ambientPs.emission;
            emission.rateOverTime = 16f;

            var shape = _ambientPs.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 4.5f, 18f);

            var colOverLife = _ambientPs.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Palette.TintWhite, 0f), new GradientColorKey(Palette.TintWhite, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0.75f, 0.72f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (particleMaterial != null)
                renderer.sharedMaterial = particleMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
