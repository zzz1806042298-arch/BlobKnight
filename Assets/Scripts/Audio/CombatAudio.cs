using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Synthesized procedural PCM audio layer for Soul Knight combat (shots, meme weapons, crits, pickups,
    /// dash, victory sting, and ambient dungeon bed) with Music/SFX gain controls and -6 dB pause ducking.
    /// </summary>
    public class CombatAudio : MonoBehaviour
    {
        public static CombatAudio Instance { get; private set; }
        public static float MusicVolume { get; set; } = 0.45f;
        public static float SfxVolume { get; set; } = 0.78f;

        private const string PrefMusic = "BlobKnight_MusicVol";
        private const string PrefSfx = "BlobKnight_SfxVol";
        private const int SampleRate = 22050;

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;
        private float _duckMultiplier = 1f;
        private float _targetDuckMultiplier = 1f;

        private AudioClip _pistolShot;
        private AudioClip _shotgunShot;
        private AudioClip _staffShot;
        private AudioClip _fishShot;
        private AudioClip _bubbleShot;
        private AudioClip _bananaShot;
        private AudioClip _thunderFishShot;
        private AudioClip _gatlingShot;
        private AudioClip _frostShot;
        private AudioClip _orbitalShot;
        private AudioClip _lightningZap;
        private AudioClip _freezeChime;
        private AudioClip _hitThud;
        private AudioClip _critChime;
        private AudioClip _enemyDeath;
        private AudioClip _pickupBlip;
        private AudioClip _dashWhoosh;
        private AudioClip _playerHurt;
        private AudioClip _shieldRecharge;
        private AudioClip _uiClick;
        private AudioClip _milestoneSting;
        private AudioClip _defeatSting;
        private AudioClip _ambientBed;

        private void Awake()
        {
            Instance = this;
            MusicVolume = PlayerPrefs.GetFloat(PrefMusic, MusicVolume);
            SfxVolume = PlayerPrefs.GetFloat(PrefSfx, SfxVolume);

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;

            GenerateAllClips();

            _ambientSource.clip = _ambientBed;
            _ambientSource.volume = 0.16f * MusicVolume * _duckMultiplier;
            _ambientSource.Play();
        }

        private void Update()
        {
            if (_ambientSource == null) return;
            float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            _duckMultiplier = Mathf.Lerp(_duckMultiplier, _targetDuckMultiplier, k);
            _ambientSource.volume = 0.16f * MusicVolume * _duckMultiplier;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetPausedDucking(bool paused)
        {
            // -6 dB linear attenuation (~0.5x) while paused
            _targetDuckMultiplier = paused ? 0.50f : 1.0f;
        }

        public void ApplyVolumeSettings(bool saveLocal = true)
        {
            MusicVolume = Mathf.Clamp01(MusicVolume);
            SfxVolume = Mathf.Clamp01(SfxVolume);
            if (_ambientSource != null)
                _ambientSource.volume = 0.16f * MusicVolume * _duckMultiplier;
            if (saveLocal)
            {
                PlayerPrefs.SetFloat(PrefMusic, MusicVolume);
                PlayerPrefs.SetFloat(PrefSfx, SfxVolume);
                PlayerPrefs.Save();
            }
        }

        public void PlayWeaponShot(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.StarburstShotgun: PlaySfx(_shotgunShot, 0.72f, 0.06f); break;
                case WeaponKind.JadeStaff:        PlaySfx(_staffShot, 0.48f, 0.08f); break;
                case WeaponKind.SaltedFishCannon: PlaySfx(_fishShot, 0.75f, 0.07f); break;
                case WeaponKind.BounceBubbleGun:  PlaySfx(_bubbleShot, 0.52f, 0.10f); break;
                case WeaponKind.LaserBanana:      PlaySfx(_bananaShot, 0.54f, 0.08f); break;
                case WeaponKind.ThunderFishKing:  PlaySfx(_thunderFishShot, 0.80f, 0.06f); break;
                case WeaponKind.GatlingBubble:    PlaySfx(_gatlingShot, 0.38f, 0.12f); break;
                case WeaponKind.FrostBoomerang:   PlaySfx(_frostShot, 0.54f, 0.08f); break;
                case WeaponKind.OrbitalStarCannon:PlaySfx(_orbitalShot, 0.82f, 0.05f); break;
                default:                          PlaySfx(_pistolShot, 0.50f, 0.08f); break;
            }
        }

        public void PlayHit(bool isCrit) => PlaySfx(isCrit ? _critChime : _hitThud, isCrit ? 0.65f : 0.48f, 0.09f);
        public void PlayLightningZap() => PlaySfx(_lightningZap, 0.46f, 0.12f);
        public void PlayFreezeChime() => PlaySfx(_freezeChime, 0.48f, 0.07f);
        public void PlayEnemyDeath() => PlaySfx(_enemyDeath, 0.58f, 0.10f);
        public void PlayPickup() => PlaySfx(_pickupBlip, 0.55f, 0.08f);
        public void PlayDash() => PlaySfx(_dashWhoosh, 0.48f, 0.08f);
        public void PlayPlayerHurt(bool shieldOnly) => PlaySfx(_playerHurt, shieldOnly ? 0.52f : 0.72f, 0.05f);
        public void PlayShieldRecharge() => PlaySfx(_shieldRecharge, 0.42f, 0.04f);
        public void PlayUiClick() => PlaySfx(_uiClick, 0.55f, 0.05f);
        public void PlayMilestone() => PlaySfx(_milestoneSting, 0.72f, 0f);
        public void PlayDefeat() => PlaySfx(_defeatSting, 0.72f, 0f);

        private void PlaySfx(AudioClip clip, float vol, float pitchVar)
        {
            if (clip == null || _sfxSource == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            _sfxSource.PlayOneShot(clip, vol * SfxVolume);
        }

        private void GenerateAllClips()
        {
            _pistolShot = SynthPitchSweep("Sfx_Pistol", 0.085f, 920f, 260f, 0.25f, true);
            _shotgunShot = SynthBurst("Sfx_Shotgun", 0.17f, 240f, 65f, 0.65f);
            _staffShot = SynthPitchSweep("Sfx_Staff", 0.075f, 1180f, 740f, 0.08f, false);
            _fishShot = SynthBurst("Sfx_Fish", 0.16f, 310f, 95f, 0.42f);
            _bubbleShot = SynthPitchSweep("Sfx_Bubble", 0.085f, 440f, 1180f, 0.04f, false);
            _bananaShot = SynthPitchSweep("Sfx_Banana", 0.090f, 1460f, 520f, 0.12f, true);
            _thunderFishShot = SynthBurst("Sfx_ThunderFish", 0.19f, 520f, 110f, 0.58f);
            _gatlingShot = SynthPitchSweep("Sfx_Gatling", 0.055f, 520f, 1280f, 0.08f, false);
            _frostShot = SynthPitchSweep("Sfx_Frost", 0.11f, 1680f, 940f, 0.14f, false);
            _orbitalShot = SynthBurst("Sfx_Orbital", 0.22f, 180f, 55f, 0.72f);
            _lightningZap = SynthPitchSweep("Sfx_Zap", 0.075f, 1920f, 420f, 0.35f, true);
            _freezeChime = SynthTriad("Sfx_Freeze", new[] { 1319f, 1760f }, 0.06f, 0.02f);
            _hitThud = SynthPitchSweep("Sfx_Hit", 0.065f, 340f, 120f, 0.25f, false);
            _critChime = SynthTriad("Sfx_Crit", new[] { 988f, 1319f }, 0.055f, 0.02f);
            _enemyDeath = SynthBurst("Sfx_EnemyDeath", 0.18f, 380f, 90f, 0.45f);
            _pickupBlip = SynthPitchSweep("Sfx_Pickup", 0.09f, 880f, 1320f, 0f, false);
            _dashWhoosh = SynthNoiseSweep("Sfx_Dash", 0.14f);
            _playerHurt = SynthBurst("Sfx_Hurt", 0.15f, 220f, 80f, 0.50f);
            _shieldRecharge = SynthPitchSweep("Sfx_Shield", 0.13f, 520f, 880f, 0f, false);
            _uiClick = SynthNoiseSweep("Sfx_UiClick", 0.022f);
            _milestoneSting = SynthTriad("Sfx_Milestone", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.115f, 0.03f);
            _defeatSting = SynthTriad("Sfx_Defeat", new[] { 440f, 392f, 329.63f, 261.63f }, 0.14f, 0.02f);
            _ambientBed = SynthAmbientBed("Amb_Dungeon", 5.0f);
        }

        private static AudioClip SynthPitchSweep(string name, float dur, float fStart, float fEnd, float noiseMix, bool softSquare)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += (freq / SampleRate) * Mathf.PI * 2f;
                float wave = Mathf.Sin(phase);
                if (softSquare) wave = Mathf.Sign(wave) * Mathf.Pow(Mathf.Abs(wave), 0.55f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float env = FadeEnvelope(i, len) * Mathf.Pow(1f - t, 1.35f);
                data[i] = Mathf.Clamp((wave * (1f - noiseMix) + noise * noiseMix) * env * 0.65f, -1f, 1f);
            }
            return CreateClip(name, data);
        }

        private static AudioClip SynthBurst(string name, float dur, float fStart, float fEnd, float noiseMix)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            float phase = 0f;
            float lpNoise = 0f;
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(fStart, fEnd, Mathf.Pow(t, 0.6f));
                phase += (freq / SampleRate) * Mathf.PI * 2f;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = Mathf.Lerp(lpNoise, raw, 0.35f);
                float env = FadeEnvelope(i, len) * Mathf.Pow(1f - t, 1.6f);
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * (1f - noiseMix) + lpNoise * noiseMix) * env * 0.8f, -1f, 1f);
            }
            return CreateClip(name, data);
        }

        private static AudioClip SynthNoiseSweep(string name, float dur)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            float lp = 0f;
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, Mathf.Lerp(0.45f, 0.12f, t));
                float env = FadeEnvelope(i, len) * Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Clamp(lp * env * 0.7f, -1f, 1f);
            }
            return CreateClip(name, data);
        }

        private static AudioClip SynthTriad(string name, float[] freqs, float noteDur, float overlap)
        {
            float step = Mathf.Max(0.02f, noteDur - overlap);
            float totalDur = step * (freqs.Length - 1) + noteDur;
            int totalSamples = Mathf.RoundToInt(totalDur * SampleRate);
            float[] data = new float[totalSamples];

            for (int n = 0; n < freqs.Length; n++)
            {
                int startSample = Mathf.RoundToInt(n * step * SampleRate);
                int noteSamples = Mathf.RoundToInt(noteDur * SampleRate);
                float phase = 0f;
                for (int i = 0; i < noteSamples && startSample + i < totalSamples; i++)
                {
                    float t = (float)i / noteSamples;
                    phase += (freqs[n] / SampleRate) * Mathf.PI * 2f;
                    float wave = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.25f;
                    float env = FadeEnvelope(i, noteSamples) * (1f - 0.55f * t);
                    data[startSample + i] = Mathf.Clamp(data[startSample + i] + wave * env * 0.42f, -1f, 1f);
                }
            }
            return CreateClip(name, data);
        }

        private static AudioClip SynthAmbientBed(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            var rng = new System.Random(4207);
            float brown = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.04f, -0.5f, 0.5f);
                float swell = Mathf.Sin(t * Mathf.PI * 2f) * 0.12f * Mathf.Sin(i * (110f / SampleRate) * Mathf.PI * 2f);
                data[i] = Mathf.Clamp((brown * 0.65f + swell) * 0.35f, -1f, 1f);
            }
            int fade = Mathf.Min(2048, len / 8);
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                data[i] = Mathf.Lerp(data[len - fade + i], data[i], k);
            }
            return CreateClip(name, data);
        }

        private static float FadeEnvelope(int i, int len)
        {
            int fadeSamples = Mathf.Min(len / 4, Mathf.RoundToInt(0.005f * SampleRate));
            if (fadeSamples <= 1) return 1f;
            if (i < fadeSamples) return (float)i / fadeSamples;
            if (i > len - fadeSamples) return (float)(len - i) / fadeSamples;
            return 1f;
        }

        private static AudioClip CreateClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
