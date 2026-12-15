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

    [Header("Otáèení postavy a pøedmìtù v ruce")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool flipSprite = true;
    [SerializeField] private Transform handAnchor;
    [SerializeField] private Transform effectAnchor;

    private float handBaseScaleX = 1f;
    private float effectBaseScaleX = 1f;
    private float handBasePosX = 0f;
    private float effectBasePosX = 0f;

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

        if (handAnchor != null)
        {
            handBaseScaleX = Mathf.Abs(handAnchor.localScale.x);
            if (handBaseScaleX < 0.0001f) handBaseScaleX = 1f;
            handBasePosX = Mathf.Abs(handAnchor.localPosition.x);
        }

        if (effectAnchor != null)
        {
            effectBaseScaleX = Mathf.Abs(effectAnchor.localScale.x);
            if (effectBaseScaleX < 0.0001f) effectBaseScaleX = 1f;
            effectBasePosX = Mathf.Abs(effectAnchor.localPosition.x);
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
        if (Mathf.Abs(moveX) <= 0.01f)
        {
            return;
        }

        bool faceLeft = moveX < 0f;

        if (flipSprite && spriteRenderer != null && walkAnimationMode != WalkAnimationMode.SeparateLeftRightClips)
        {
            spriteRenderer.flipX = faceLeft;
        }

        float signX = faceLeft ? -1f : 1f;

        if (handAnchor != null)
        {
            Vector3 p = handAnchor.localPosition;
            p.x = handBasePosX * signX;
            handAnchor.localPosition = p;

            Vector3 s = handAnchor.localScale;
            s.x = handBaseScaleX * signX;
            handAnchor.localScale = s;
        }

        if (effectAnchor != null)
        {
            Vector3 p = effectAnchor.localPosition;
            p.x = effectBasePosX * signX;
            effectAnchor.localPosition = p;

            Vector3 s = effectAnchor.localScale;
            s.x = effectBaseScaleX * signX;
            effectAnchor.localScale = s;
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