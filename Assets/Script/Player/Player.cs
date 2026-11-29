using UnityEngine;

public class Player : MonoBehaviour, IDamageable
{
    // ==========================================
    // 1. HEALTH & LIVES (ระบบเลือด/หัวใจ สำหรับรองรับ Enemy และ Potion)
    // ==========================================
    [Header("Health Settings")]
    [SerializeField] private int maxHp = 100;
    private int hp;

    public int MaxHp => maxHp;
    public int Hp 
    { 
        get => hp; 
        set => hp = Mathf.Clamp(value, 0, maxHp); 
    }

    [Header("Damage Cooldown / Invulnerability")]
    [SerializeField] private float invulnerabilityDuration = 0.5f; 
    private float invulnerabilityTimer = 0f;
    private bool isInvulnerable = false;

    // ==========================================
    // 2. MOVEMENT & GRAVITY (ระบบการเคลื่อนที่)
    // ==========================================
    [Header("Movement Settings")]
    [SerializeField] private float movementSpeed = 5f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float jumpHeight = 1.5f;

    [Header("Glide Settings (Automatic Chicken Fall)")]
    [SerializeField] private float glideGravity = -3.0f; 

    private float currentSpeedMultiplier = 1f; // ตัวคูณความเร็ว (ใช้กับบ่อโคลน)

    // ==========================================
    // 3. DASH & STAMINA (ระบบแดชและสตามิน่า)
    // ==========================================
    [Header("Dash & Stamina Settings")]
    [SerializeField] private float dashSpeed = 20f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 1f;
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaCostPerDash = 25f; 
    [SerializeField] private float staminaRegenRate = 25f;   
    [SerializeField] private float staminaRegenDelay = 0.5f; 
    
    private float currentStamina;
    private float staminaRegenTimer = 0f;
    private bool isDashing = false;
    private float dashTimeLeft;
    private float dashCooldownTimer;
    private Vector3 dashDirection = Vector3.forward;

    private float currentDashMultiplier = 1f; // ตัวคูณระยะ Dash (ใช้กับบ่อโคลน)

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;

    // ==========================================
    // 4. CARRY & INTERACTION (ระบบกด E)
    // ==========================================
    [Header("Carry System & Interaction")]
    [SerializeField] private Transform carrySocket;    
    [SerializeField] private float carryRange = 2f;    
    [SerializeField] private LayerMask collectibleLayer;
    private ICollectible carriedItem;                

    // ==========================================
    // 5. ANIMATION & AUDIO (ระบบแอนิเมชันและเสียงเอฟเฟกต์)
    // ==========================================
    [Header("Animation & Audio")]
    [SerializeField] private Animator animator;
    [SerializeField] private float footstepInterval = 0.4f;

    [Header("Animator State Names (ชื่อ State ใน Base Layer)")]
    [SerializeField] private string idleStateName = "Idle";
    [SerializeField] private string walkStateName = "Armature|Chicken_Walk";
    [SerializeField] private string floatStateName = "Armature|Chicken_Float";
    [SerializeField] private float stateCrossFadeDuration = 0.05f;

    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private AudioClip[] mudFootstepClips;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip landClip;
    [SerializeField] private AudioClip dashClip;
    [SerializeField] private AudioClip hurtClip;
    [SerializeField] private AudioClip pickUpClip;
    [SerializeField] private AudioClip dropClip;

    private float footstepTimer = 0f;
    private bool wasGroundedLastFrame = true;
    private bool isInMud = false;
    private string currentForcedState = "";

    private CharacterController controller;
    private Transform camTransform; 
    private Vector3 velocity;
    private bool isGrounded;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Hp = maxHp; // กำหนดเลือดเริ่มต้น
        currentStamina = maxStamina; 
        
        if (Camera.main != null)
        {
            camTransform = Camera.main.transform;
        }
    }

    void Update()
    {
        isGrounded = controller.isGrounded;

        HandleTimers();
        HandleStaminaRegeneration();
        UpdateUI();
        
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");
        Vector3 inputDir = new Vector3(moveX, 0f, moveZ).normalized;
        
        if (Input.GetKeyDown(KeyCode.LeftShift) && dashCooldownTimer <= 0 && !isDashing)
        {
            if (currentStamina >= staminaCostPerDash)
            {
                StartDash(inputDir);
            }
            else
            {
                Debug.Log("Stamina ไม่พอสำหรับการ Dash!");
            }
        }

        if (isDashing)
        {
            float effectiveDashSpeed = dashSpeed * currentDashMultiplier;
            velocity.x = dashDirection.x * effectiveDashSpeed;
            velocity.z = dashDirection.z * effectiveDashSpeed;

            dashTimeLeft -= Time.deltaTime;
            if (dashTimeLeft <= 0)
            {
                isDashing = false;
            }
        }
        else
        {
            HandleNormalMovement(inputDir);
        }
        
        HandleGravity();
        controller.Move(velocity * Time.deltaTime);

        // อัปเดต Animation และเสียงเดิน/แตะพื้นหลังการเคลื่อนที่
        HandleAnimationAndMovementSFX();
        
        HandleInteractions();
    }

    private void HandleTimers()
    {
        if (dashCooldownTimer > 0) dashCooldownTimer -= Time.deltaTime;
        if (isInvulnerable)
        {
            invulnerabilityTimer -= Time.deltaTime;
            if (invulnerabilityTimer <= 0f) isInvulnerable = false;
        }
    }

    private void HandleNormalMovement(Vector3 inputDir)
    {
        Vector3 moveDir = Vector3.zero;

        if (inputDir != Vector3.zero)
        {
            if (camTransform != null)
            {
                Vector3 forward = camTransform.forward;
                Vector3 right = camTransform.right;
                forward.y = 0f; right.y = 0f;
                forward.Normalize(); right.Normalize();
                moveDir = (forward * inputDir.z + right * inputDir.x).normalized;
            }
            else
            {
                moveDir = inputDir;
            }
            Turn(moveDir);
        }

        float effectiveSpeed = movementSpeed * currentSpeedMultiplier;
        velocity.x = moveDir.x * effectiveSpeed;
        velocity.z = moveDir.z * effectiveSpeed;

        if (Input.GetButtonDown("Jump") && isGrounded) Jump();
    }

    private void HandleGravity()
    {
        if (isGrounded && jumpAirborneTimer <= 0f)
        {
            if (velocity.y < -2f) velocity.y = -2f;
        }
        else
        {
            if (velocity.y < 0f) velocity.y += glideGravity * Time.deltaTime;
            else velocity.y += gravity * Time.deltaTime;
        }
    }

    public void Turn(Vector3 moveDirection)
    {
        if (moveDirection != Vector3.zero && !float.IsNaN(moveDirection.x) && moveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            targetRotation.eulerAngles = new Vector3(0f, targetRotation.eulerAngles.y, 0f);
            transform.rotation = targetRotation; 
        }
    }

    public void Jump()
    {
        velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        isGrounded = false;
        groundedGraceTimer = 0f;
        jumpAirborneTimer = 0.25f;

        ForceGlideAnimation();

        if (animator != null) animator.SetTrigger("Jump");
        PlayPlayerSFX(jumpClip);
    }

    private void StartDash(Vector3 inputDir)
    {
        isDashing = true;
        dashTimeLeft = dashDuration * currentDashMultiplier;
        dashCooldownTimer = dashCooldown;

        currentStamina -= staminaCostPerDash;
        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        staminaRegenTimer = 0f; 

        if (inputDir != Vector3.zero && camTransform != null)
        {
            Vector3 forward = camTransform.forward;
            Vector3 right = camTransform.right;
            forward.y = 0f; right.y = 0f;
            forward.Normalize(); right.Normalize();
            dashDirection = (forward * inputDir.z + right * inputDir.x).normalized;
        }
        else if (inputDir != Vector3.zero) dashDirection = inputDir;
        else dashDirection = transform.forward;

        dashDirection.y = 0f;
        dashDirection.Normalize();
        if (dashDirection == Vector3.zero || float.IsNaN(dashDirection.x)) dashDirection = transform.forward;

        Turn(dashDirection);

        if (animator != null) animator.SetTrigger("Dash");
        PlayPlayerSFX(dashClip);
    }

    // ==========================================
    // EXTERNAL API (รองรับโคลน, สตามิน่า, เลือด และอุปกรณ์)
    // ==========================================
    public void EnterMud(float speedMult, float dashMult)
    {
        currentSpeedMultiplier = speedMult;
        currentDashMultiplier = dashMult;
        isInMud = true;
    }

    public void ExitMud()
    {
        currentSpeedMultiplier = 1f;
        currentDashMultiplier = 1f;
        isInMud = false;
    }

    // เพิ่มเมธอดนี้สำหรับแทรมโพลีน
    public void Bounce(float force)
    {
        velocity.y = force;
        isGrounded = false;
        groundedGraceTimer = 0f;
        jumpAirborneTimer = 0.25f;

        ForceGlideAnimation();
    }

    public void RestoreStamina(float amount)
    {
        currentStamina += amount;
        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        staminaRegenTimer = 0f; 
        Debug.Log($"Stamina Restored! Current Stamina: {currentStamina}/{maxStamina}");
    }

    // แก้ Error PotionSO: เมธอด Heal
    public void Heal(int amount)
    {
        Hp += amount;
        Debug.Log($"Player healed! Current HP: {Hp}/{maxHp}");
    }

    // แก้ Error EquipmentSO: เมธอด Equip
    public void Equip(EquipmentSO equipment)
    {
        if (equipment != null)
        {
            Debug.Log($"{gameObject.name} equipped {equipment.itemName}.");
        }
    }

    private void HandleStaminaRegeneration()
    {
        if (!isDashing && currentStamina < maxStamina)
        {
            staminaRegenTimer += Time.deltaTime;
            if (staminaRegenTimer >= staminaRegenDelay)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
            }
        }
    }

    private void UpdateUI()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateStaminaUI(currentStamina, maxStamina);
        }
    }

    private void HandleInteractions()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (carriedItem == null)
            {
                if (!TryInteractWithObject()) TryPickUpItem();
            }
            else carriedItem.OnUse(this);
        }
        
        if (Input.GetKeyDown(KeyCode.Q) && carriedItem != null)
        {
            carriedItem.OnDrop();
            carriedItem = null;
            PlayPlayerSFX(dropClip);
        }
    }

    private void TryPickUpItem()
    {
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, carryRange, collectibleLayer);
        if (hitColliders.Length > 0)
        {
            foreach (var hitCollider in hitColliders)
            {
                ICollectible collectible = hitCollider.GetComponent<ICollectible>();
                if (collectible != null)
                {
                    carriedItem = collectible;
                    carriedItem.OnPickUp(carrySocket);
                    PlayPlayerSFX(pickUpClip);
                    break;
                }
            }
        }
    }

    private bool TryInteractWithObject()
    {
        RaycastHit hit;
        if (Physics.Raycast(transform.position + transform.up * 0.8f, transform.forward, out hit, carryRange))
        {
            IInteractable interactable = hit.collider.GetComponent<IInteractable>();
            if (interactable != null)
            {
                interactable.Use(this);
                return true; 
            }
        }
        return false;
    }

    public void ClearCarriedItem()
    {
        carriedItem = null;
    }

    public void TakeDamage(int damage, Character attacker)
    {
        if (isInvulnerable) return; 
        isInvulnerable = true;
        invulnerabilityTimer = invulnerabilityDuration;

        Hp -= damage; // หักเลือดเมื่อโดนโจมตี

        if (animator != null) animator.SetTrigger("Hurt");
        PlayPlayerSFX(hurtClip);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPlayerTakeDamage();
        }
    }

    public void RespawnAt(Vector3 checkpointPos)
    {
        controller.enabled = false;
        transform.position = checkpointPos;
        controller.enabled = true;

        Hp = maxHp;
        currentStamina = maxStamina; 
        velocity = Vector3.zero;
        ExitMud();
        isInvulnerable = false;
        invulnerabilityTimer = 0f;
    }

    // ==========================================
    // 6. ANIMATION & SFX HELPERS
    // ==========================================
    private float groundedGraceTimer = 0f;
    private float jumpAirborneTimer = 0f;

    private void ForceGlideAnimation()
    {
        if (animator != null && !string.IsNullOrEmpty(floatStateName))
        {
            int glideHash = Animator.StringToHash(floatStateName);
            if (animator.HasState(0, glideHash))
            {
                animator.Play(glideHash, 0, 0f);
                currentForcedState = floatStateName;
            }
        }
    }

    private void HandleAnimationAndMovementSFX()
    {
        Vector3 horizontalVel = new Vector3(velocity.x, 0f, velocity.z);
        float horizontalSpeed = horizontalVel.magnitude;

        if (jumpAirborneTimer > 0f)
        {
            jumpAirborneTimer -= Time.deltaTime;
        }

        // กันค่า controller.isGrounded กระพริบเป็น false ชั่วคราวตอนเดินบนพื้นราบ/เนินเตี้ย
        if (jumpAirborneTimer <= 0f)
        {
            if (controller.isGrounded)
            {
                groundedGraceTimer = 0.08f;
            }
            else if (groundedGraceTimer > 0f)
            {
                groundedGraceTimer -= Time.deltaTime;
            }
        }

        bool effectiveGrounded = (jumpAirborneTimer <= 0f) && (controller.isGrounded || groundedGraceTimer > 0f);
        isGrounded = effectiveGrounded;

        // เสียงแตะพื้นเมื่อเพิ่งลงถึงพื้น
        if (!wasGroundedLastFrame && effectiveGrounded)
        {
            PlayPlayerSFX(landClip);
            footstepTimer = 0.1f;
        }
        wasGroundedLastFrame = effectiveGrounded;

        // เสียงฝีเท้าตอนเดิน/วิ่งบนพื้น (ไม่เล่นตอน Dash)
        if (effectiveGrounded && !isDashing && horizontalSpeed > 0.2f)
        {
            float currentInterval = footstepInterval / Mathf.Max(currentSpeedMultiplier, 0.2f);
            footstepTimer -= Time.deltaTime;

            if (footstepTimer <= 0f)
            {
                AudioClip[] pool = (isInMud && mudFootstepClips != null && mudFootstepClips.Length > 0)
                    ? mudFootstepClips
                    : footstepClips;

                if (pool != null && pool.Length > 0)
                {
                    int index = Random.Range(0, pool.Length);
                    PlayPlayerSFX(pool[index]);
                }

                footstepTimer = currentInterval;
            }
        }
        else
        {
            footstepTimer = 0f;
        }

        // ส่งค่าและเปลี่ยนท่าแบบทันที (ไม่รอท่าเดิมเล่นจบและไม่ค้างท่าเดินตอนลอย/ร่อน)
        if (animator != null)
        {
            animator.SetFloat("Speed", horizontalSpeed);
            animator.SetBool("IsGrounded", effectiveGrounded);
            animator.SetFloat("VerticalVelocity", velocity.y);

            string desiredState;

            if (!effectiveGrounded || jumpAirborneTimer > 0f)
            {
                desiredState = floatStateName;
            }
            else if (horizontalSpeed > 0.05f)
            {
                desiredState = walkStateName;
            }
            else
            {
                desiredState = idleStateName;
            }

            if (!string.IsNullOrEmpty(desiredState) && desiredState != currentForcedState)
            {
                int stateHash = Animator.StringToHash(desiredState);
                if (animator.HasState(0, stateHash))
                {
                    animator.CrossFadeInFixedTime(stateHash, stateCrossFadeDuration, 0, 0f);
                    currentForcedState = desiredState;
                }
            }
        }
    }

    private void PlayPlayerSFX(AudioClip clip)
    {
        if (clip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(clip);
        }
    }
}