using UnityEngine;
using UnityEngine.InputSystem;
using Aksara.Combat;
using Aksara.Core;

namespace Aksara.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class IsometricHeroController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float rotationSpeed = 18f;
        [SerializeField] private float gravity = -20f;

        [Header("Dash")]
        [SerializeField] private float dashSpeed = 18f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.7f;

        [Header("Aiming & Combat")]
        [SerializeField] private float aimPlaneHeight = 1.1f;
        [SerializeField] private float fireCooldown = 0.22f;
        [SerializeField] private SpellCaster spellCaster;
        [SerializeField] private Animator animator;

        private CharacterController _controller;
        private Camera _mainCam;
        private float _verticalVelocity;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private Vector3 _dashDirection;
        private float _fireCooldownTimer;
        private Vector3 _aimDirection = Vector3.forward;

        private static readonly int HashMoveX = Animator.StringToHash("MoveX");
        private static readonly int HashMoveY = Animator.StringToHash("MoveY");
        private static readonly int HashDash = Animator.StringToHash("Dash");
        private static readonly int HashCast = Animator.StringToHash("Cast");

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spellCaster == null) spellCaster = GetComponent<SpellCaster>();
        }

        private void Start()
        {
            _mainCam = Camera.main;
        }

        private void Update()
        {
            if (_mainCam == null) _mainCam = Camera.main;

            float dt = Time.deltaTime;
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= dt;
            if (_fireCooldownTimer > 0f) _fireCooldownTimer -= dt;

            Vector2 moveInput = ReadMoveInput();
            Vector3 worldMove = CameraRelativeDirection(moveInput);

            UpdateAimDirection();
            HandleDash(worldMove, dt);
            HandleMovement(worldMove, dt);
            HandleCast();
            UpdateAnimator(worldMove);
        }

        private Vector2 ReadMoveInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;

            float x = 0f;
            float y = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;

            Vector2 input = new Vector2(x, y);
            return input.sqrMagnitude > 1f ? input.normalized : input;
        }

        private Vector3 CameraRelativeDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector3.zero;

            Vector3 camForward = _mainCam != null ? _mainCam.transform.forward : Vector3.forward;
            Vector3 camRight = _mainCam != null ? _mainCam.transform.right : Vector3.right;

            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 dir = camForward * input.y + camRight * input.x;
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }

        private void UpdateAimDirection()
        {
            if (BulletTimeController.IsBulletTimeActive) return;

            var mouse = Mouse.current;
            if (mouse == null || _mainCam == null) return;

            Vector2 mousePos = mouse.position.ReadValue();
            Ray ray = _mainCam.ScreenPointToRay(mousePos);
            Plane aimPlane = new Plane(Vector3.up, new Vector3(0f, transform.position.y + aimPlaneHeight, 0f));

            if (aimPlane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 toAim = hitPoint - transform.position;
                toAim.y = 0f;
                if (toAim.sqrMagnitude > 0.001f)
                {
                    _aimDirection = toAim.normalized;
                    Quaternion targetRot = Quaternion.LookRotation(_aimDirection, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                }
            }
        }

        private void HandleDash(Vector3 worldMove, float dt)
        {
            if (BulletTimeController.IsBulletTimeActive) return;

            var kb = Keyboard.current;
            bool dashPressed = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame);

            if (dashPressed && _dashTimer <= 0f && _dashCooldownTimer <= 0f)
            {
                _dashDirection = worldMove.sqrMagnitude > 0.01f ? worldMove.normalized : _aimDirection;
                _dashTimer = dashDuration;
                _dashCooldownTimer = dashCooldown;
                if (animator != null) animator.SetTrigger(HashDash);
            }

            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
            }
        }

        private void HandleMovement(Vector3 worldMove, float dt)
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += gravity * dt;
            }

            Vector3 horizontal = _dashTimer > 0f
                ? _dashDirection * dashSpeed
                : worldMove * moveSpeed;

            Vector3 velocity = horizontal + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * dt);
        }

        private void HandleCast()
        {
            if (BulletTimeController.IsBulletTimeActive) return;

            var mouse = Mouse.current;
            if (mouse == null || spellCaster == null) return;

            if (mouse.leftButton.isPressed && _fireCooldownTimer <= 0f)
            {
                _fireCooldownTimer = spellCaster.Program != null ? spellCaster.CurrentCooldown : fireCooldown;
                spellCaster.CastProgram(_aimDirection);
                if (animator != null) animator.SetTrigger(HashCast);
            }
        }

        private void UpdateAnimator(Vector3 worldMove)
        {
            if (animator == null) return;

            Vector3 localMove = transform.InverseTransformDirection(worldMove);
            animator.SetFloat(HashMoveX, localMove.x, 0.08f, Time.deltaTime);
            animator.SetFloat(HashMoveY, localMove.z, 0.08f, Time.deltaTime);
        }
    }
}
