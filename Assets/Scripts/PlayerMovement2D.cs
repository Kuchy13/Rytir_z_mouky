using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement2D : MonoBehaviour
{
    public enum WalkAnimationMode
    {
        BothDirectionsWithFlip, 
        PositiveXOnly,          
        NegativeXOnly,          
        SeparateLeftRightClips  
    }

    [Header("Rychlost a smìr")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool allowVerticalMovement = false;

    [Header("Skok (pro boèní 2D hru)")]
    [SerializeField] private bool canJump = true;
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Otáèení postavy")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool flipSprite = true;

    [Header("Animátor")]
    [SerializeField] private Animator animator;
    [SerializeField] private WalkAnimationMode walkAnimationMode = WalkAnimationMode.BothDirectionsWithFlip;
    [SerializeField] private string speedParamName = "Speed";
    [SerializeField] private string moveXParamName = "MoveX";
    [SerializeField] private string isGroundedParamName = "IsGrounded";

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private bool isGrounded;
    private bool hasSpeedParam;
    private bool hasMoveXParam;
    private bool hasIsGroundedParam;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        CacheAnimatorParameters();
    }

    private void CacheAnimatorParameters()
    {
        hasSpeedParam = false;
        hasMoveXParam = false;
        hasIsGroundedParam = false;

        if (animator == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (!string.IsNullOrEmpty(speedParamName) && param.name == speedParamName)
            {
                hasSpeedParam = true;
            }

            if (!string.IsNullOrEmpty(moveXParamName) && param.name == moveXParamName)
            {
                hasMoveXParam = true;
            }

            if (!string.IsNullOrEmpty(isGroundedParamName) && param.name == isGroundedParamName)
            {
                hasIsGroundedParam = true;
            }
        }
    }

    private void Update()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = allowVerticalMovement ? Input.GetAxisRaw("Vertical") : 0f;

        moveInput = new Vector2(moveX, moveY);
        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }

        if (canJump && !allowVerticalMovement)
        {
            if (groundCheck != null)
            {
                isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
            }

            if (Input.GetKeyDown(KeyCode.W) && isGrounded)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            }
        }

        UpdateFacing(moveX);
        UpdateAnimator(moveX);
    }

    private void FixedUpdate()
    {
        if (allowVerticalMovement)
        {
            rb.linearVelocity = moveInput * moveSpeed;
        }
        else
        {
            rb.linearVelocity = new Vector2(moveInput.x * moveSpeed, rb.linearVelocity.y);
        }
    }

    private void UpdateFacing(float moveX)
    {
        if (spriteRenderer == null)
        {
            return;
        }

        if (walkAnimationMode == WalkAnimationMode.SeparateLeftRightClips)
        {
            spriteRenderer.flipX = false;
            return;
        }

        if (flipSprite && Mathf.Abs(moveX) > 0.01f)
        {
            spriteRenderer.flipX = moveX < 0f;
        }
    }

    private void UpdateAnimator(float moveX)
    {
        if (animator == null)
        {
            return;
        }

        bool movingRight = moveX > 0.01f;
        bool movingLeft = moveX < -0.01f;
        bool hasHorizontalInput = movingRight || movingLeft;

        bool playWalkAnim = false;
        switch (walkAnimationMode)
        {
            case WalkAnimationMode.BothDirectionsWithFlip:
            case WalkAnimationMode.SeparateLeftRightClips:
                playWalkAnim = hasHorizontalInput;
                break;

            case WalkAnimationMode.PositiveXOnly:
                playWalkAnim = movingRight;
                break;

            case WalkAnimationMode.NegativeXOnly:
                playWalkAnim = movingLeft;
                break;
        }

        if (hasSpeedParam)
        {
            float speedValue = playWalkAnim ? Mathf.Max(Mathf.Abs(rb.linearVelocity.x), 0.1f) : 0f;
            animator.SetFloat(speedParamName, speedValue);
        }

        if (hasMoveXParam)
        {
            float moveXValue = hasHorizontalInput ? Mathf.Sign(moveX) : 0f;
            animator.SetFloat(moveXParamName, moveXValue);
        }

        if (hasIsGroundedParam)
        {
            animator.SetBool(isGroundedParamName, isGrounded);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}