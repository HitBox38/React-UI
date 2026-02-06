using UnityEngine;
using UnityEngine.InputSystem;

namespace ReactUI.Player
{
    /// <summary>
    /// Controls player movement and jumping in a 2D platformer.
    /// Uses Unity's new Input System for input handling.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float acceleration = 50f;
        [SerializeField] private float deceleration = 50f;
        [SerializeField] private float velocityPower = 0.9f;

        [Header("Jump Settings")]
        [SerializeField] private float jumpForce = 14f;
        [SerializeField] private float coyoteTime = 0.15f;
        [SerializeField] private float jumpBufferTime = 0.1f;
        [SerializeField] private float fallMultiplier = 2.5f;
        [SerializeField] private float lowJumpMultiplier = 2f;

        [Header("Ground Detection")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private float groundCheckRadius = 0.2f;
        [SerializeField] private LayerMask groundLayer;

        [Header("Sprite Settings")]
        [SerializeField] private bool flipSpriteOnDirectionChange = true;

        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;

        private Vector2 moveInput;
        private bool jumpHeld;

        private float coyoteTimeCounter;
        private float jumpBufferCounter;
        private bool isGrounded;
        private bool wasGrounded;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();

            if (groundCheck == null)
            {
                CreateGroundCheck();
            }
        }

        private void Start()
        {
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Auto-detect ground layer if not set.
            if (groundLayer.value == 0)
            {
                int groundLayerIndex = LayerMask.NameToLayer("Ground");
                if (groundLayerIndex >= 0)
                {
                    groundLayer = 1 << groundLayerIndex;
                    Debug.Log($"[PlayerController] Auto-detected Ground layer: {groundLayerIndex}");
                }
                else
                {
                    // Fallback: use Default layer (better than nothing).
                    groundLayer = 1 << 0;
                    Debug.LogWarning("[PlayerController] Ground layer not found, using Default layer for ground detection.");
                }
            }
        }

        private void Update()
        {
            CheckGrounded();
            HandleCoyoteTime();
            HandleJumpBuffer();
            HandleSpriteFlip();
        }

        private void FixedUpdate()
        {
            ApplyMovement();
            ApplyJump();
            ApplyBetterJumpPhysics();
        }

        #region Input System Callbacks

        // PlayerInput (Input System) default behavior is "Send Messages".
        // In that mode it calls:
        // - OnMove(InputValue value)
        // - OnJump(InputValue value)
        //
        // Your error happens because PlayerInput is trying to call OnMove(InputValue),
        // but we only had OnMove(CallbackContext). These signatures MUST match.
        public void OnMove(InputValue value)
        {
            moveInput = value.Get<Vector2>();
        }

        public void OnJump(InputValue value)
        {
            if (value.isPressed)
            {
                jumpBufferCounter = jumpBufferTime;
                jumpHeld = true;
            }
            else
            {
                jumpHeld = false;
            }
        }

        // Optional compatibility: if PlayerInput notification behavior is changed to
        // "Invoke C# Events" and you wire it manually, these can still be used.
        public void OnMove(InputAction.CallbackContext context) => moveInput = context.ReadValue<Vector2>();
        public void OnJump(InputAction.CallbackContext context)
        {
            if (context.started)
            {
                jumpBufferCounter = jumpBufferTime;
                jumpHeld = true;
            }

            if (context.canceled)
            {
                jumpHeld = false;
            }
        }

        #endregion

        #region Movement

        private void ApplyMovement()
        {
            float targetSpeed = moveInput.x * moveSpeed;
            float speedDifference = targetSpeed - rb.linearVelocity.x;
            float accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? acceleration : deceleration;
            float movement = Mathf.Pow(Mathf.Abs(speedDifference) * accelRate, velocityPower) * Mathf.Sign(speedDifference);

            rb.AddForce(movement * Vector2.right);
        }

        private void HandleSpriteFlip()
        {
            if (!flipSpriteOnDirectionChange || spriteRenderer == null)
                return;

            if (moveInput.x > 0.01f)
            {
                spriteRenderer.flipX = false;
            }
            else if (moveInput.x < -0.01f)
            {
                spriteRenderer.flipX = true;
            }
        }

        #endregion

        #region Jumping

        private void ApplyJump()
        {
            if (jumpBufferCounter > 0f && coyoteTimeCounter > 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                jumpBufferCounter = 0f;
                coyoteTimeCounter = 0f;
            }
        }

        private void ApplyBetterJumpPhysics()
        {
            if (rb.linearVelocity.y < 0)
            {
                rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
            }
            else if (rb.linearVelocity.y > 0 && !jumpHeld)
            {
                rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1) * Time.fixedDeltaTime;
            }
        }

        private void HandleCoyoteTime()
        {
            if (isGrounded)
            {
                coyoteTimeCounter = coyoteTime;
            }
            else
            {
                coyoteTimeCounter -= Time.deltaTime;
            }
        }

        private void HandleJumpBuffer()
        {
            if (jumpBufferCounter > 0f)
            {
                jumpBufferCounter -= Time.deltaTime;
            }
        }

        #endregion

        #region Ground Detection

        private void CheckGrounded()
        {
            wasGrounded = isGrounded;

            if (groundCheck != null)
            {
                isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
            }
            else
            {
                isGrounded = false;
            }

            if (isGrounded && !wasGrounded)
            {
                OnLanded();
            }
        }

        private void OnLanded()
        {
            // Can be used for landing effects, sounds, etc.
        }

        private void CreateGroundCheck()
        {
            GameObject groundCheckObj = new GameObject("GroundCheck");
            groundCheckObj.transform.SetParent(transform);
            groundCheckObj.transform.localPosition = new Vector3(0, -0.5f, 0);
            groundCheck = groundCheckObj.transform;
        }

        #endregion

        #region Public Properties

        public bool IsGrounded => isGrounded;
        public bool IsMoving => Mathf.Abs(moveInput.x) > 0.01f;
        public Vector2 Velocity => rb.linearVelocity;

        #endregion

        #region Editor Visualization

        private void OnDrawGizmosSelected()
        {
            if (groundCheck != null)
            {
                Gizmos.color = isGrounded ? Color.green : Color.red;
                Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
            }
        }

        #endregion
    }
}
