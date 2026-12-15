using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EntityAIWalk : MonoBehaviour
{
    public enum WalkAnimationMode
    {
        BothDirectionsWithFlip,
        PositiveXOnly,
        NegativeXOnly,
        SeparateLeftRightClips
    }

    [Header("Pohyb a èasy")]
    [SerializeField] private float walkSpeed = 1.5f;
    [SerializeField] private float minWalkTime = 1.0f;
    [SerializeField] private float maxWalkTime = 3.0f;
    [SerializeField] private float minIdleTime = 1.0f;
    [SerializeField] private float maxIdleTime = 3.5f;

    [Header("Hranice pohybu")]
    [SerializeField] private bool usePatrolBounds = true;
    [SerializeField] private float patrolDistance = 3f;

    [Header("Kontrola pøekážek / okraje")]
    [SerializeField] private Transform wallCheck;
    [SerializeField] private float checkDistance = 0.25f;
    [SerializeField] private LayerMask obstacleLayer;

    [Header("Vzhled a animátor")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField] private WalkAnimationMode walkAnimationMode = WalkAnimationMode.BothDirectionsWithFlip;
    [SerializeField] private string speedParamName = "Speed";
    [SerializeField] private string moveXParamName = "MoveX";
    [SerializeField] private bool flipSprite = true;
    [SerializeField] private bool spriteFacesLeft = false;

    [Header("Kotvy pøedmìtù a efektù (volitelné)")]
    [SerializeField] private Transform handAnchor;
    [SerializeField] private Transform effectAnchor;

    private Rigidbody2D rb;
    private float startX;
    private int direction = 1;
    private bool isWalking = false;
    private float stateTimer = 0f;
    private bool hasSpeedParam = false;
    private bool hasMoveXParam = false;

    private float handBaseScaleX = 1f;
    private float effectBaseScaleX = 1f;
    private float handBasePosX = 0f;
    private float effectBasePosX = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        startX = transform.position.x;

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
        ChooseNextState(initialRandom: true);
    }

    private void CacheAnimatorParameters()
    {
        hasSpeedParam = false;
        hasMoveXParam = false;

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
        }
    }

    private void Update()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            ChooseNextState(initialRandom: false);
        }

        if (isWalking)
        {
            if (usePatrolBounds)
            {
                if (direction > 0 && transform.position.x >= startX + patrolDistance)
                {
                    direction = -1;
                }
                else if (direction < 0 && transform.position.x <= startX - patrolDistance)
                {
                    direction = 1;
                }
            }

            if (wallCheck != null && obstacleLayer.value != 0)
            {
                Vector2 rayDir = direction > 0 ? Vector2.right : Vector2.left;
                RaycastHit2D hit = Physics2D.Raycast(wallCheck.position, rayDir, checkDistance, obstacleLayer);
                if (hit.collider != null)
                {
                    direction *= -1;
                }
            }

            UpdateFacing();
        }

        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        float vx = isWalking ? direction * walkSpeed : 0f;
        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    private void ChooseNextState(bool initialRandom)
    {
        isWalking = !isWalking;

        if (isWalking)
        {
            stateTimer = Random.Range(minWalkTime, maxWalkTime);
            if (!initialRandom || Random.value > 0.5f)
            {
                direction = Random.value > 0.5f ? 1 : -1;
            }
            UpdateFacing();
        }
        else
        {
            stateTimer = Random.Range(minIdleTime, maxIdleTime);
        }
    }

    private void UpdateFacing()
    {
        bool movingLeft = direction < 0;
        bool faceLeft = spriteFacesLeft ? !movingLeft : movingLeft;

        if (flipSprite && spriteRenderer != null && walkAnimationMode != WalkAnimationMode.SeparateLeftRightClips)
        {
            spriteRenderer.flipX = faceLeft;
        }

        float signX = movingLeft ? -1f : 1f;
        float yawY = movingLeft ? 180f : 0f;

        if (handAnchor != null)
        {
            Vector3 s = handAnchor.localScale;
            s.x = handBaseScaleX;
            handAnchor.localScale = s;

            Vector3 p = handAnchor.localPosition;
            p.x = handBasePosX * signX;
            handAnchor.localPosition = p;

            Vector3 e = handAnchor.localEulerAngles;
            e.y = yawY;
            handAnchor.localEulerAngles = e;
        }

        if (effectAnchor != null)
        {
            Vector3 s = effectAnchor.localScale;
            s.x = effectBaseScaleX;
            effectAnchor.localScale = s;

            Vector3 p = effectAnchor.localPosition;
            p.x = effectBasePosX * signX;
            effectAnchor.localPosition = p;

            Vector3 e = effectAnchor.localEulerAngles;
            e.y = yawY;
            effectAnchor.localEulerAngles = e;
        }
    }

    private void UpdateAnimator()
    {
        if (animator == null)
        {
            return;
        }

        bool movingRight = isWalking && direction > 0;
        bool movingLeft = isWalking && direction < 0;

        bool playWalkAnim = false;
        switch (walkAnimationMode)
        {
            case WalkAnimationMode.BothDirectionsWithFlip:
            case WalkAnimationMode.SeparateLeftRightClips:
                playWalkAnim = isWalking;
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
            float animSpeed = playWalkAnim ? Mathf.Max(Mathf.Abs(rb.linearVelocity.x), walkSpeed * 0.1f) : 0f;
            animator.SetFloat(speedParamName, animSpeed);
        }

        if (hasMoveXParam)
        {
            float moveXValue = isWalking ? direction : 0f;
            animator.SetFloat(moveXParamName, moveXValue);
        }
    }

    private void OnDrawGizmosSelected()
    {
        float centerX = Application.isPlaying ? startX : transform.position.x;

        if (usePatrolBounds)
        {
            Gizmos.color = Color.cyan;
            Vector3 left = new Vector3(centerX - patrolDistance, transform.position.y, transform.position.z);
            Vector3 right = new Vector3(centerX + patrolDistance, transform.position.y, transform.position.z);
            Gizmos.DrawLine(left, right);
        }

        if (wallCheck != null)
        {
            Gizmos.color = Color.red;
            Vector3 rayDir = direction > 0 ? Vector3.right : Vector3.left;
            Gizmos.DrawLine(wallCheck.position, wallCheck.position + rayDir * checkDistance);
        }
    }
}