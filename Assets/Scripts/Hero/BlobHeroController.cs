using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlobKnight
{
    /// <summary>
    /// Top-down Soul Knight style movement and dash controller for our yellow hero.
    /// Uses Unity Input System and keeps a CharacterController plus kinematic trigger collider for pickups.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class BlobHeroController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 7.2f;
        [SerializeField] private float acceleration = 36f;
        [SerializeField] private float deceleration = 42f;
        [SerializeField] private float turnSpeed = 16f;

        [Header("Dash / Dodge")]
        [SerializeField] private float dashSpeed = 18.5f;
        [SerializeField] private float dashDuration = 0.21f;
        [SerializeField] private float dashCooldown = 0.65f;

        private CharacterController _controller;
        private Vector3 _velocity;
        private Vector3 _aimDirection = Vector3.forward;
        private Vector3 _dashDirection = Vector3.forward;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private Vector2? _scriptedMoveInput;

        public Vector3 Velocity => _velocity;
        public float MaxSpeed => moveSpeed;
        public float NormalizedSpeed => Mathf.Clamp01(new Vector2(_velocity.x, _velocity.z).magnitude / Mathf.Max(0.01f, moveSpeed));
        public bool IsDashing => _dashTimer > 0f;
        public bool IsInvulnerable => _dashTimer > 0f;
        public float DashCooldownNormalized => dashCooldown > 0.001f ? Mathf.Clamp01(1f - _dashCooldownTimer / dashCooldown) : 1f;
        public Vector3 AimDirection => _aimDirection;
        public float MoveSpeedMultiplier { get; set; } = 1f;

        public event Action<Vector3> OnDashStarted;
        public event Action OnDashEnded;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running)
            {
                _velocity = Vector3.zero;
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_dashCooldownTimer > 0f)
                _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - dt);

            Vector2 moveInput = ReadMoveInput();
            Vector3 desiredDir = new Vector3(moveInput.x, 0f, moveInput.y);
            if (desiredDir.sqrMagnitude > 1f)
                desiredDir.Normalize();

            if (ReadDashPressed())
                TriggerDash(desiredDir);

            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
                _velocity = _dashDirection * (dashSpeed * MoveSpeedMultiplier);
                if (_dashTimer <= 0f)
                {
                    _dashTimer = 0f;
                    _velocity = _dashDirection * (moveSpeed * 0.65f * MoveSpeedMultiplier);
                    OnDashEnded?.Invoke();
                }
            }
            else
            {
                Vector3 targetVel = desiredDir * (moveSpeed * MoveSpeedMultiplier);
                float rate = desiredDir.sqrMagnitude > 0.01f ? acceleration : deceleration;
                _velocity = Vector3.MoveTowards(_velocity, targetVel, rate * dt);
            }

            // Apply grounded horizontal motion + slight downward stick force
            Vector3 motion = _velocity * dt;
            motion.y = -9.81f * dt;
            _controller.Move(motion);

            UpdateFacing(desiredDir, dt);
        }

        public void SetScriptedMoveInput(Vector2? input)
        {
            _scriptedMoveInput = input;
        }

        public void SetOverrideAimDirection(Vector3 worldDir)
        {
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude > 0.001f)
                _aimDirection = worldDir.normalized;
        }

        public bool TriggerDash(Vector3 fallbackDir = default)
        {
            if (_dashTimer > 0f || _dashCooldownTimer > 0f)
                return false;

            Vector3 dir = fallbackDir;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f)
            {
                dir = new Vector3(_velocity.x, 0f, _velocity.z);
                if (dir.sqrMagnitude < 0.01f)
                    dir = transform.forward;
            }
            _dashDirection = dir.normalized;
            _dashTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;
            OnDashStarted?.Invoke(_dashDirection);
            return true;
        }

        private Vector2 ReadMoveInput()
        {
            if (_scriptedMoveInput.HasValue)
                return _scriptedMoveInput.Value;

            Keyboard kb = Keyboard.current;
            if (kb == null) return Vector2.zero;

            float x = 0f;
            float y = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            return new Vector2(x, y);
        }

        private bool ReadDashPressed()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool keyDash = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame);
            bool mouseDash = mouse != null && mouse.rightButton.wasPressedThisFrame;
            return keyDash || mouseDash;
        }

        private void UpdateFacing(Vector3 moveDir, float dt)
        {
            Vector3 lookDir = _aimDirection;

            // Default to movement direction if mouse is stationary or unavailable; otherwise smooth mouse aim when moving mouse
            if (IsDashing)
            {
                lookDir = _dashDirection;
            }
            else if (TryGetMouseWorldDirection(out Vector3 mouseDir) && MouseMovedRecently())
            {
                lookDir = mouseDir;
            }
            else if (moveDir.sqrMagnitude > 0.02f)
            {
                lookDir = moveDir;
            }

            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                _aimDirection = lookDir.normalized;
                Quaternion targetRot = Quaternion.LookRotation(_aimDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSpeed * dt));
            }
        }

        private float _lastMouseMoveTime = -10f;
        private Vector2 _lastMousePos;

        private bool MouseMovedRecently()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;
            Vector2 pos = mouse.position.ReadValue();
            if ((pos - _lastMousePos).sqrMagnitude > 4f)
            {
                _lastMousePos = pos;
                _lastMouseMoveTime = Time.time;
            }
            return (Time.time - _lastMouseMoveTime) < 1.5f;
        }

        private bool TryGetMouseWorldDirection(out Vector3 dir)
        {
            dir = Vector3.zero;
            Mouse mouse = Mouse.current;
            Camera cam = Camera.main;
            if (mouse == null || cam == null) return false;

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            Plane ground = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            if (ground.Raycast(ray, out float dist))
            {
                Vector3 hit = ray.GetPoint(dist);
                Vector3 delta = hit - transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude > 0.12f)
                {
                    dir = delta.normalized;
                    return true;
                }
            }
            return false;
        }
    }
}
