using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Procedural squash-and-stretch, idle breathing, waddling gait, limb swing, lean/bank,
    /// periodic eye blink, and pooled footfall dust puffs for the yellow blob hero.
    /// </summary>
    public class BlobHeroMotion : MonoBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private Transform bodyVisual;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform leftEye;
        [SerializeField] private Transform rightEye;
        [SerializeField] private ParticleSystem dustPuffs;

        [Header("Tunables (live-tunable in Play mode)")]
        [SerializeField] private float stepFreq = 2.6f;
        [SerializeField] private float bobAmp = 0.085f;
        [SerializeField] private float waddleRollDeg = 5.2f;
        [SerializeField] private float limbSwingDeg = 32f;
        [SerializeField] private float leanDeg = 9f;
        [SerializeField] private float bankDeg = 6f;
        [SerializeField] private float idleBreatheFreq = 0.65f;
        [SerializeField] private float idleBreatheAmp = 0.028f;

        private BlobHeroController _controller;
        private Vector3 _bodyBaseLocalPos;
        private Vector3 _bodyBaseScale;
        private Quaternion _leftArmRestRot;
        private Quaternion _rightArmRestRot;
        private Quaternion _leftLegRestRot;
        private Quaternion _rightLegRestRot;
        private Vector3 _leftEyeBaseScale;
        private Vector3 _rightEyeBaseScale;

        private float _gaitPhase;
        private float _gaitBlend;
        private Vector3 _prevVelocity;
        private float _currentPitch;
        private float _currentBank;
        private float _squashTimer;
        private float _squashDir; // +1 stretch on dash, -1 squash on land/recover
        private float _blinkCooldown = 2.6f;
        private float _blinkTimer;
        private float _puffTimer;

        public void BindParts(
            Transform body, Transform lArm, Transform rArm,
            Transform lLeg, Transform rLeg,
            Transform lEye, Transform rEye,
            ParticleSystem puffs)
        {
            bodyVisual = body;
            leftArm = lArm;
            rightArm = rArm;
            leftLeg = lLeg;
            rightLeg = rLeg;
            leftEye = lEye;
            rightEye = rEye;
            dustPuffs = puffs;
        }

        private void Awake()
        {
            _controller = GetComponent<BlobHeroController>();
            CacheRestPoses();
        }

        private void OnEnable()
        {
            if (_controller != null)
            {
                _controller.OnDashStarted += HandleDashStarted;
                _controller.OnDashEnded += HandleDashEnded;
            }
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.OnDashStarted -= HandleDashStarted;
                _controller.OnDashEnded -= HandleDashEnded;
            }
        }

        private void CacheRestPoses()
        {
            if (bodyVisual != null)
            {
                _bodyBaseLocalPos = bodyVisual.localPosition;
                _bodyBaseScale = bodyVisual.localScale;
            }
            if (leftArm != null) _leftArmRestRot = leftArm.localRotation;
            if (rightArm != null) _rightArmRestRot = rightArm.localRotation;
            if (leftLeg != null) _leftLegRestRot = leftLeg.localRotation;
            if (rightLeg != null) _rightLegRestRot = rightLeg.localRotation;
            if (leftEye != null) _leftEyeBaseScale = leftEye.localScale;
            if (rightEye != null) _rightEyeBaseScale = rightEye.localScale;
        }

        private void HandleDashStarted(Vector3 dir)
        {
            _squashTimer = 0.20f;
            _squashDir = 1f;
            if (dustPuffs != null)
                dustPuffs.Emit(9);
        }

        private void HandleDashEnded()
        {
            _squashTimer = 0.16f;
            _squashDir = -1f;
            if (dustPuffs != null)
                dustPuffs.Emit(6);
        }

        private void Update()
        {
            if (bodyVisual == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 vel = _controller != null ? _controller.Velocity : Vector3.zero;
            float speedN = _controller != null ? _controller.NormalizedSpeed : 0f;
            bool dashing = _controller != null && _controller.IsDashing;

            // Smooth settle blend: never freezes hard on stop
            float targetBlend = dashing ? 0.35f : speedN;
            _gaitBlend = Mathf.MoveTowards(_gaitBlend, targetBlend, dt / 0.24f);

            // Advance gait cycle
            _gaitPhase += dt * stepFreq * Mathf.PI * 2f * Mathf.Lerp(0.35f, 1.0f, _gaitBlend);
            float walkSin = Mathf.Sin(_gaitPhase);
            float walkBounce = Mathf.Abs(Mathf.Sin(_gaitPhase));

            // Idle breathing (always subtly alive when standing still)
            float idleWeight = 1f - Mathf.Clamp01(_gaitBlend * 1.4f);
            float breathe = Mathf.Sin(Time.time * idleBreatheFreq * Mathf.PI * 2f);
            float idleYOffset = breathe * 0.018f * idleWeight;

            // Lean into acceleration & bank into lateral velocity
            Vector3 localVel = transform.InverseTransformDirection(vel);
            Vector3 accel = (vel - _prevVelocity) / Mathf.Max(dt, 0.001f);
            _prevVelocity = vel;
            Vector3 localAccel = transform.InverseTransformDirection(accel);

            float targetPitch = Mathf.Clamp(localVel.z / 7.5f, -1f, 1f) * leanDeg
                              + Mathf.Clamp(localAccel.z / 28f, -1f, 1f) * 4f;
            if (dashing) targetPitch = 20f;

            float targetBank = -Mathf.Clamp(localVel.x / 7.5f, -1f, 1f) * bankDeg
                             + walkSin * waddleRollDeg * _gaitBlend;

            float damp = 1f - Mathf.Exp(-14f * dt);
            _currentPitch = Mathf.Lerp(_currentPitch, targetPitch, damp);
            _currentBank = Mathf.Lerp(_currentBank, targetBank, damp);

            // Apply body bob & tilt
            float yBob = walkBounce * bobAmp * _gaitBlend + idleYOffset;
            bodyVisual.localPosition = _bodyBaseLocalPos + new Vector3(0f, yBob, 0f);
            bodyVisual.localRotation = Quaternion.Euler(_currentPitch, 0f, _currentBank);

            // Squash & stretch (idle breathing + dash impulse)
            float scaleY = 1f + breathe * idleBreatheAmp * idleWeight;
            float scaleXZ = 1f - breathe * (idleBreatheAmp * 0.55f) * idleWeight;

            if (_squashTimer > 0f)
            {
                _squashTimer = Mathf.Max(0f, _squashTimer - dt);
                float k = _squashTimer / 0.20f;
                if (_squashDir > 0f)
                {
                    // Stretch forward/tall slightly during dash
                    scaleY *= Mathf.Lerp(1f, 0.88f, k);
                    scaleXZ *= Mathf.Lerp(1f, 1.16f, k);
                }
                else
                {
                    // Cute plump squash recovery
                    scaleY *= Mathf.Lerp(1f, 0.84f, k);
                    scaleXZ *= Mathf.Lerp(1f, 1.14f, k);
                }
            }
            bodyVisual.localScale = new Vector3(_bodyBaseScale.x * scaleXZ, _bodyBaseScale.y * scaleY, _bodyBaseScale.z * scaleXZ);

            // Opposite-phase leg & arm swing + gentle idle arm sway
            float legAngle = walkSin * limbSwingDeg * _gaitBlend;
            float idleArmSway = Mathf.Sin(Time.time * idleBreatheFreq * Mathf.PI * 2f + 0.6f) * 3.5f * idleWeight;
            float armAngle = walkSin * (limbSwingDeg * 0.72f) * _gaitBlend;

            if (leftLeg != null)
                leftLeg.localRotation = _leftLegRestRot * Quaternion.Euler(legAngle, 0f, 0f);
            if (rightLeg != null)
                rightLeg.localRotation = _rightLegRestRot * Quaternion.Euler(-legAngle, 0f, 0f);

            if (leftArm != null)
                leftArm.localRotation = _leftArmRestRot * Quaternion.Euler(-armAngle, 0f, idleArmSway);
            if (rightArm != null)
                rightArm.localRotation = _rightArmRestRot * Quaternion.Euler(armAngle, 0f, -idleArmSway);

            // Periodic cute eye blink
            UpdateEyeBlink(dt);

            // Footfall dust puffs while running
            if (!dashing && _gaitBlend > 0.55f && dustPuffs != null)
            {
                _puffTimer -= dt;
                if (_puffTimer <= 0f)
                {
                    _puffTimer = 0.22f;
                    dustPuffs.Emit(3);
                }
            }
        }

        private void UpdateEyeBlink(float dt)
        {
            if (leftEye == null || rightEye == null) return;

            if (_blinkTimer > 0f)
            {
                _blinkTimer -= dt;
                float t = 1f - Mathf.Clamp01(_blinkTimer / 0.13f);
                float closed = Mathf.Sin(t * Mathf.PI);
                float yFactor = Mathf.Lerp(1f, 0.14f, closed);
                leftEye.localScale = new Vector3(_leftEyeBaseScale.x, _leftEyeBaseScale.y * yFactor, _leftEyeBaseScale.z);
                rightEye.localScale = new Vector3(_rightEyeBaseScale.x, _rightEyeBaseScale.y * yFactor, _rightEyeBaseScale.z);
            }
            else
            {
                leftEye.localScale = _leftEyeBaseScale;
                rightEye.localScale = _rightEyeBaseScale;
                _blinkCooldown -= dt;
                if (_blinkCooldown <= 0f)
                {
                    _blinkTimer = 0.13f;
                    _blinkCooldown = Random.Range(2.8f, 5.2f);
                }
            }
        }
    }
}
