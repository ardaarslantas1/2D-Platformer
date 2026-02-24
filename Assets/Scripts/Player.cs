using System.Collections;
using System.IO.IsolatedStorage;
using TMPro;
using UnityEditor.Callbacks;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.InputSystem;

public class NewMonoBehaviourScript : MonoBehaviour
{
    [Header("Components")]
    public Rigidbody2D rb;
    public Animator anim;
    public SpriteRenderer sr;

    [Header("Movement Variable")]
    public float speed;
    public float jumpForce;
    public float jumpCutMultiplier = 0.5f;
    public float normalGravity;
    public float fallGravity;
    public float jumpGravity;
    public int extraJumpValue = 0;
    public int extraJumps;
    private float coyoteTime = 0.2f;
    private float coyoteTimeCounter;

    private float jumpBufferTime = 0.15f;
    public float jumpBufferCounter;

    public PlayerInput playerInput;
    //Inputs
    public Vector2 moveInput;
    private bool jumpPressed;
    private bool jumpReleased;
    public int facingDirection = 1;

    // --- YENİ EKLENEN AYARLAR BAŞLANGIÇ ---
    [Header("Detection Settings (Algılama)")]
    public Transform groundCheck;
    public LayerMask groundLayer;
    
    [Tooltip("Zemin kutusunun boyutu")]
    public Vector2 groundCheckSize = new Vector2(0.75f, 0.1f);
    
    [Tooltip("Zemin kutusunu aşağı kaydırma miktarı")]
    public float groundCheckYOffset = -0.15f;
    public float groundCheckXOffset = 0.1f; 

    [Header("Wall Check Settings")]
    public LayerMask wallLayer;
    [Tooltip("Duvar kontrol kutusunun karakterden ne kadar uzakta olacağı")]
    public float wallCheckDistance = 0.52f; 
    [Tooltip("Duvar kontrol kutusunun boyutu")]
    public Vector2 wallCheckSize = new Vector2(0.2f, 0.7f);

    [Header("Corner Correction Settings (Kafa Kurtarma)")]
    [Tooltip("Işınların (Ray) uzunluğu")]
    public float cornerRayLength = 0.3f;
    [Tooltip("Işınların yerden yüksekliği")]
    public float cornerHeightOffset = 0.46f;
    [Tooltip("Dış kenar ışınının merkeze uzaklığı (Yeşil/Kırmızı dış)")]
    public float cornerOuterWidth = 0.38f;
    [Tooltip("İç ışının merkeze uzaklığı (Yeşil/Kırmızı iç)")]
    public float cornerInnerWidth = 0.13f;
    [Tooltip("Karakteri ne kadar iteceği")]
    public float cornerPushAmount = 0.17f;
    // --- YENİ EKLENEN AYARLAR BİTİŞ ---

    [Header("Dash Ghost Settings")]
    public GameObject ghostPrefab; // Adım 1'de yaptığın Prefab'ı buraya at
    public float ghostDelay = 0.05f; // Ne sıklıkla hayalet çıkacak?

    private bool isGrounded;

    public float ApexThreshold;
    public float apexSpeedMultiplier;

    public float apexGravity;

    public float acceleration;
    public float decceleration;
    public float velPower;

    public float maxFallSpeed = -25f;

    //Dash Mechanic
    private bool canDash = true;
    private bool isDashing;
    private float dashingPower = 22f;
    private float dashingTime = 0.2f;
    private float dashingCooldown = 1f;
    private bool dashPressed;
    //WallJump
    private bool isTouchingLeft;
    private bool isTouchingRight;
   
    private bool wallJumping;
    public float climbSpeed;


    private float touchingLeftOrRight;
    private float wallJumpCoyoteTime = 0.2f;
    private float wallJumpCoyoteTimeCounter;
    private float walljumplockTime = 0.3f;
    private float walljumplockCounter;
    private float wallcontrolCooldown = 0.1f;
    private float wallcontrolCounter;

    private void Start()
    {
        extraJumps = extraJumpValue;
        rb.gravityScale = normalGravity;
        if(sr == null) sr = GetComponent<SpriteRenderer>();
    }
    void Update()
    {
        if (isDashing)
        {
            return;
        }

        Flip();
        HandleAnimations();
        
    }
    void FixedUpdate()
    {
        if (isDashing)
        {
            return;
        }

        ApplyVariableGravity();
        CheckGrounded();
        HandleJump();
        HandleMovement();
        HandleDash();
        HandleCornerCorrection();
    }
    void Awake()
    {
        Application.targetFrameRate = 60; // veya 120
    }
    private void HandleDash()
    {
        if (dashPressed && canDash && !isDashing)
        {
            StartCoroutine(Dash());
        }
        dashPressed = false;
    }
    private IEnumerator Dash()
    {
        canDash = false;
        isDashing = true;
        dashPressed = false;
        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(facingDirection * dashingPower, 0f);
        StartCoroutine(ShowGhosts());
        yield return new WaitForSeconds(dashingTime);
        rb.gravityScale = originalGravity;
        isDashing = false;
        yield return new WaitForSeconds(dashingCooldown);
        canDash = true;
    }
    private IEnumerator ShowGhosts()
    {
        while (isDashing)
        {
            // Prefab'dan yeni bir hayalet oluştur
            GameObject ghostObj = Instantiate(ghostPrefab, transform.position, transform.rotation);
            
            // GhostScript'e ulaş ve sprite'ı ayarla
            GhostScript ghost = ghostObj.GetComponent<GhostScript>();
            if (ghost != null)
            {
                // Mevcut Sprite'ı ve Scale'i gönderiyoruz
                ghost.SetSprite(sr.sprite, sr.flipX, transform.localScale);
            }

            // Bir sonraki hayalet için bekle
            yield return new WaitForSeconds(ghostDelay);
        }
    }

    private void HandleBufferJump()
    {
        if (jumpPressed)
        {
            jumpPressed = false;
            jumpReleased = false;
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

    }
    private void HandleCoyoteWallJump()
    {
        if (isTouchingLeft || isTouchingRight)
        {
            wallJumpCoyoteTimeCounter = wallJumpCoyoteTime;
        }
        else
        {
            wallJumpCoyoteTimeCounter -= Time.deltaTime;
        }
    }
    private void HandleWallJumpLock()
    {
        walljumplockCounter -= Time.deltaTime;
    }
    private void HandleControlCooldown()
    {
        wallcontrolCounter -= Time.deltaTime;
    }

    private void HandleCoyote()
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
    private void HandleMovement()
    {
        float TargetSpeed = moveInput.x * speed;
        float speedDif = TargetSpeed - rb.linearVelocity.x;
        float accelRate = (Mathf.Abs(TargetSpeed) > 0.01f) ? acceleration : decceleration;
        float currentSpeed = rb.linearVelocity.x;
        float movement = Mathf.Pow(Mathf.Abs(speedDif) * accelRate, velPower) * Mathf.Sign(speedDif); //speed accel formula
         if (wallcontrolCounter > 0)
        {
            return;
        }

        if (Mathf.Abs(rb.linearVelocity.y) < ApexThreshold && !isGrounded)  //Speed on Apex
        {
            TargetSpeed *= apexSpeedMultiplier;

        }
        else
        {
            TargetSpeed = moveInput.x * speed;
        }
        rb.linearVelocity = new Vector2((Mathf.Lerp(currentSpeed, TargetSpeed, accelRate * Time.fixedDeltaTime)), rb.linearVelocity.y);

    }
    private void HandleJump()
    {
        HandleCoyoteWallJump();
        HandleCoyote();
        HandleBufferJump();
        HandleWallJumpLock();
        HandleControlCooldown();
        if (isGrounded)
        {
            extraJumps = extraJumpValue;
        }
        if (coyoteTimeCounter > 0f && jumpBufferCounter > 0f && !(isTouchingLeft || isTouchingRight || wallJumpCoyoteTimeCounter > 0)) //jump on ground
        {
            jumpBufferCounter = 0f;
            coyoteTimeCounter = 0f;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }
        else if (jumpBufferCounter > 0 && !isGrounded && extraJumps > 0) //double jump
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            extraJumps--;
            jumpBufferCounter = 0;
        }

        if (jumpReleased)
        {
            if (rb.linearVelocity.y > 0) //still going up
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            }
            jumpReleased = false;
        }

        // --- GÜNCELLENEN KISIM: DEĞİŞKENLER KULLANILIYOR ---
        isTouchingLeft = Physics2D.OverlapBox(new Vector2(gameObject.transform.position.x - wallCheckDistance, gameObject.transform.position.y),   
        wallCheckSize, 0f, wallLayer);
        
        isTouchingRight = Physics2D.OverlapBox(new Vector2(gameObject.transform.position.x + wallCheckDistance, gameObject.transform.position.y),
        wallCheckSize, 0f, wallLayer);
        // ---------------------------------------------------

        if (isTouchingLeft)
        {
            touchingLeftOrRight = 1;
        }
        else if (isTouchingRight)
        {
            touchingLeftOrRight = -1;
        }
        if (isTouchingLeft && rb.linearVelocity.y < 0 && moveInput.x < -0.5f && !wallJumping) //climb left
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, climbSpeed);
            //jumpBufferCounter = 0;
            wallJumpCoyoteTimeCounter = wallJumpCoyoteTime;
        }
        if (isTouchingRight && rb.linearVelocity.y < 0 && moveInput.x > 0.5f && !wallJumping) //climb left
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, climbSpeed);
            //jumpBufferCounter = 0;
            wallJumpCoyoteTimeCounter = wallJumpCoyoteTime;
        }

        if ((isTouchingLeft || isTouchingRight) && !isGrounded && rb.linearVelocity.y < 0 && !(jumpBufferCounter > 0) && !wallJumping) //sliding
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.1f);

        }
        if (jumpBufferCounter > 0f && (isTouchingLeft || isTouchingRight || wallJumpCoyoteTimeCounter > 0) && walljumplockCounter < 0)
        {
            wallJumping = true;
            wallJumpCoyoteTimeCounter = 0;
        }
        if (wallJumping)
        {
            float TargetSpeed = moveInput.x * speed;
            float accelRate = (Mathf.Abs(TargetSpeed) > 0.01f) ? acceleration : decceleration;
            float currentSpeed = rb.linearVelocity.x;
            facingDirection = (int)Mathf.Sign(touchingLeftOrRight);
            rb.linearVelocity = new Vector2(facingDirection * speed * 1.4f, jumpForce);
            wallJumping = false;
            jumpBufferCounter = 0;
            walljumplockCounter = walljumplockTime;
            wallcontrolCounter = wallcontrolCooldown;
        }
    }
    
    private void HandleCornerCorrection()
    {
        // --- GÜNCELLENEN KISIM: DEĞİŞKENLER KULLANILIYOR ---
        
        // Right Edge hesaplaması
        Vector3 rightEdge = transform.position + new Vector3(cornerOuterWidth * facingDirection, cornerHeightOffset, 0);
        Vector3 endRightEdge = rightEdge + Vector3.up * cornerRayLength;
        
        Vector3 rightLine = transform.position + new Vector3(cornerInnerWidth * facingDirection, cornerHeightOffset, 0f);
        Vector3 endRightLine = rightLine + Vector3.up * cornerRayLength;

        // Left Edge hesaplaması (Orijinal koddaki 0.07f farkı korumak için outerWidth'e ekleme yaptım)
        // Eğer simetrik olsun istersen +0.07f'i silebilirsin.
        float leftOuterOffset = cornerOuterWidth + 0.07f; 
        
        Vector3 leftEdge = transform.position + new Vector3(-leftOuterOffset * facingDirection, cornerHeightOffset, 0f);
        Vector3 endLeftEdge = leftEdge + Vector3.up * cornerRayLength;
        
        // Orijinal kodda leftLine -0.2f idi, innerWidth değişkenine bağlayabiliriz veya manuel bırakabiliriz. 
        // Burada senin kontrolün için innerWidth'i biraz artırarak kullanıyorum.
        Vector3 leftLine = transform.position + new Vector3(-0.2f * facingDirection, cornerHeightOffset, 0f);
        Vector3 endLeftLine = leftLine + Vector3.up * cornerRayLength;


        bool leftEdgeClear = Physics2D.Raycast(leftEdge, Vector2.up, cornerRayLength, groundLayer);
        bool leftLineHit = Physics2D.Raycast(leftLine, Vector2.up, cornerRayLength, groundLayer);
        bool rightEdgeClear = Physics2D.Raycast(rightEdge, Vector2.up, cornerRayLength, groundLayer);
        bool rightLineHit = Physics2D.Raycast(rightLine, Vector2.up, cornerRayLength, groundLayer);
        
        if (facingDirection == 1)
        {
            if (leftEdgeClear && !leftLineHit && !rightLineHit && !rightEdgeClear)
            {
                rb.position = new Vector2(rb.position.x + cornerPushAmount, rb.position.y);
            }

            if (rightEdgeClear && !rightLineHit && !leftEdgeClear && !leftLineHit)
            {
                rb.position = new Vector2(rb.position.x - cornerPushAmount, rb.position.y);
            }
        }
        else if (facingDirection == -1) {
            if (rightEdgeClear && !rightLineHit && !leftEdgeClear && !leftLineHit)
            {
                rb.position = new Vector2(rb.position.x + cornerPushAmount, rb.position.y);
            }
            if (leftEdgeClear && !leftLineHit && !rightLineHit && !rightEdgeClear)
            {
                rb.position = new Vector2(rb.position.x - cornerPushAmount, rb.position.y);
            }
        }
        // ---------------------------------------------------
    }


    void ApplyVariableGravity()
    {
        if (Mathf.Abs(rb.linearVelocity.y) < ApexThreshold && !isGrounded)
        {
            rb.gravityScale = apexGravity; //on apex

        }
        if (rb.linearVelocity.y < maxFallSpeed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, maxFallSpeed); //max fallspeed
        }
        if (rb.linearVelocity.y < -0.1f) //Falling
        {
            rb.gravityScale = fallGravity;
        }
        else if (rb.linearVelocity.y > 0.1f) //rising
        {
            rb.gravityScale = jumpGravity;
        }
        else
        {
            rb.gravityScale = normalGravity;
        }
    }
    void CheckGrounded()
    {
        // --- GÜNCELLENEN KISIM: Zemin kontrolünü biraz aşağı kaydırıyoruz ---
        Vector2 checkPos = new Vector2(groundCheck.position.x + groundCheckXOffset, groundCheck.position.y + groundCheckYOffset);
        isGrounded = Physics2D.OverlapBox(checkPos, groundCheckSize, 0f, groundLayer | wallLayer);
        // ------------------------------------------------------------------
    }

    void HandleAnimations()
    {
        anim.SetBool("stop", (extraJumpValue > 999));
        anim.SetBool("isDoubleJumping", (!isGrounded && extraJumps < extraJumpValue && rb.linearVelocity.y > 0.1f));
        anim.SetBool("isJumping", rb.linearVelocity.y > 0.1f);
        anim.SetBool("isGrounded", isGrounded);
        anim.SetFloat("yVelocity", rb.linearVelocity.y);
        anim.SetBool("isIdle", Mathf.Abs(moveInput.x) < 0.1f && isGrounded);
        anim.SetBool("isWalking", Mathf.Abs(moveInput.x) > 0.1f && isGrounded);
    }
    void Flip()
    {
        if (moveInput.x > 0.1f)
        {
            facingDirection = 1;
        }
        else if (moveInput.x < -0.1f)
        {
            facingDirection = -1;
        }
        transform.localScale = new Vector3(1.2f * facingDirection, 1.2f, 1);
    }
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }
    public void OnDash(InputValue value)
    {
        if (value.isPressed)
        {
            dashPressed = true;
        }
        else
        {
            dashPressed = false;
        }
    }
    public void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            jumpPressed = true;       // buffer’a sinyal gönder
            jumpReleased = false;
        }
        else
        {
            jumpReleased = true;      // tuş bırakıldı
        }
    }


    private void OnDrawGizmosSelected()
    {
        // --- GİZMOS DA ARTIK DEĞİŞKENLERDEN OKUYOR ---
        
        // 1. Ground Check
        Gizmos.color = Color.red;
        if (groundCheck != null)
        {
            Vector2 drawPos = new Vector2(groundCheck.position.x + groundCheckXOffset, groundCheck.position.y + groundCheckYOffset);
            Gizmos.DrawWireCube(drawPos, groundCheckSize);
        }

        // 2. Wall Check
        Gizmos.color = Color.blue;
        Gizmos.DrawCube(new Vector2(gameObject.transform.position.x - wallCheckDistance, gameObject.transform.position.y), wallCheckSize);
        Gizmos.DrawCube(new Vector2((gameObject.transform.position.x + wallCheckDistance), gameObject.transform.position.y), wallCheckSize);

        // 3. Corner Correction
        Gizmos.color = Color.green;
        Vector3 rightEdge = transform.position + new Vector3(cornerOuterWidth * facingDirection, cornerHeightOffset, 0);
        Vector3 endRightEdge = rightEdge + Vector3.up * cornerRayLength;
        Gizmos.DrawLine(rightEdge, endRightEdge);
        
        Vector3 rightLine = transform.position + new Vector3(cornerInnerWidth * facingDirection, cornerHeightOffset, 0f);
        Vector3 endRightLine = rightLine + Vector3.up * cornerRayLength;
        Gizmos.DrawLine(rightLine, endRightLine);
        
        Gizmos.color = Color.red;
        float leftOuterOffset = cornerOuterWidth + 0.07f;
        Vector3 leftEdge = transform.position + new Vector3(-leftOuterOffset * facingDirection, cornerHeightOffset, 0f);
        Vector3 endLeftEdge = leftEdge + Vector3.up * cornerRayLength;
        Gizmos.DrawLine(leftEdge, endLeftEdge);
        
        Vector3 leftLine = transform.position + new Vector3(-0.2f * facingDirection, cornerHeightOffset, 0f);
        Vector3 endLeftLine = leftLine + Vector3.up * cornerRayLength;
        Gizmos.DrawLine(leftLine, endLeftLine);
        // ---------------------------------------------------

    }
    
}