using UnityEngine;

public class Player : MonoBehaviour, IDamageable
{
    // ==========================================
    // 1. HEALTH & INVULNERABILITY (ระบบเลือดและอมตะชั่วคราว)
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

    [Header("Damage Cooldown")]
    [SerializeField] private float invulnerabilityDuration = 0.5f;
    private float invulnerabilityTimer = 0f;
    private bool isInvulnerable = false;

    // ==========================================
    // 2. MOVEMENT & GLIDE (ระบบเคลื่อนที่และร่อน)
    // ==========================================
    [Header("Movement Settings")]
    [SerializeField] private float movementSpeed = 5f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float jumpHeight = 1.5f;

    [Header("Glide Settings (Automatic Chicken Fall)")]
    [SerializeField] private float glideGravity = -3.0f;

    private float currentSpeedMultiplier = 1f;
    private bool isInMud = false;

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
    private float dashTimeLeft = 0f;
    private float dashCooldownTimer = 0f;
    private Vector3 dashDirection = Vector3.forward;
    private float currentDashMultiplier = 1f;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;

    // ==========================================
    // 4. CARRY & INTERACTION (ปุ่ม E: ยก/ใช้/โต้ตอบ | ปุ่ม Q: วางของ)
    // ==========================================
    [Header("Carry System & Interaction")]
    [SerializeField] private Transform carrySocket;
    [SerializeField] private float carryRange = 2f;
    [SerializeField] private LayerMask collectibleLayer;
    private ICollectible carriedItem;

    // ==========================================
    // 5. ANIMATION & AUDIO (ระบบแอนิเมชันและเสียง)
    // ==========================================
    [Header("Animation & State Names")]
    [SerializeField] private Animator animator;
    [SerializeField] private string idleStateName = "Idle";
    [SerializeField] private string walkStateName = "Armature|Chicken_Walk";
    [SerializeField] private string floatStateName = "Armature|Chicken_Float";
    [SerializeField] private float stateCrossFadeDuration = 0.05f;

    [Header("Audio Clips")]
    [SerializeField] private float footstepInterval = 0.4f;
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private AudioClip[] mudFootstepClips;
    [SerializeField] private AudioClip flapClip;
    [SerializeField] [Range(0f, 1f)] private float flapVolume = 0.5f;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip landClip;
    [SerializeField] private AudioClip dashClip;
    [SerializeField] private AudioClip hurtClip;
    [SerializeField] private AudioClip pickUpClip;
    [SerializeField] private AudioClip dropClip;

    // ==========================================
    // 6. INTERNAL REFERENCES & TIMERS
    // ==========================================
    private CharacterController controller;
    private AudioSource flapSource;
    private Transform camTransform;

    private Vector3 velocity;
    private bool isGrounded;
    private bool wasGroundedLastFrame = true;

    private float footstepTimer = 0f;
    private float groundedGraceTimer = 0f;
    private float jumpAirborneTimer = 0f;
    private float climbGraceTimer = 0f;
    private string currentForcedState = "";

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        flapSource = GetComponent<AudioSource>();
        Hp = maxHp;
        currentStamina = maxStamina;

        if (Camera.main != null)
        {
            camTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        isGrounded = controller.isGrounded;

        HandleTimers();
        HandleStaminaRegeneration();
        UpdateUI();

        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");
        Vector3 inputDir = new Vector3(moveX, 0f, moveZ).normalized;

        if (Input.GetKeyDown(KeyCode.LeftShift) && dashCooldownTimer <= 0f && !isDashing)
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
            if (dashTimeLeft <= 0f)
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

        HandleAnimationAndMovementSFX();
        HandleInteractions();
    }

    // ==========================================
    // MOVEMENT & COMBAT LOGIC
    // ==========================================
    private void HandleTimers()
    {
        if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;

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
                forward.y = 0f;
                right.y = 0f;
                forward.Normalize();
                right.Normalize();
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

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            Jump();
        }
    }

    private void HandleGravity()
    {
        if (climbGraceTimer > 0f)
        {
            velocity.y = 0f;
            return;
        }

        if (isGrounded && jumpAirborneTimer <= 0f)
        {
            if (velocity.y < -2f) velocity.y = -2f;
        }
        else
        {
            float currentGravity = (velocity.y < 0f) ? glideGravity : gravity;
            velocity.y += currentGravity * Time.deltaTime;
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
        climbGraceTimer = 0f;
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

        currentStamina = Mathf.Clamp(currentStamina - staminaCostPerDash, 0f, maxStamina);
        staminaRegenTimer = 0f;

        if (inputDir != Vector3.zero && camTransform != null)
        {
            Vector3 forward = camTransform.forward;
            Vector3 right = camTransform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();
            dashDirection = (forward * inputDir.z + right * inputDir.x).normalized;
        }
        else if (inputDir != Vector3.zero)
        {
            dashDirection = inputDir;
        }
        else
        {
            dashDirection = transform.forward;
        }

        dashDirection.y = 0f;
        dashDirection.Normalize();
        if (dashDirection == Vector3.zero || float.IsNaN(dashDirection.x))
        {
            dashDirection = transform.forward;
        }

        Turn(dashDirection);

        if (animator != null) animator.SetTrigger("Dash");
        PlayPlayerSFX(dashClip);
    }

    private void HandleStaminaRegeneration()
    {
        if (!isDashing && currentStamina < maxStamina)
        {
            staminaRegenTimer += Time.deltaTime;
            if (staminaRegenTimer >= staminaRegenDelay)
            {
                currentStamina = Mathf.Clamp(currentStamina + staminaRegenRate * Time.deltaTime, 0f, maxStamina);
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

    // ==========================================
    // INTERACTION & CARRY LOGIC
    // ==========================================
    private void HandleInteractions()
    {
        // ปุ่ม E: ยกของ / โต้ตอบกับสิ่งของ / ใช้งานของที่ถืออยู่
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (carriedItem == null)
            {
                if (!TryInteractWithObject())
                {
                    TryPickUpItem();
                }
            }
            else
            {
                carriedItem.OnUse(this);
            }
        }

        // ปุ่ม Q: วางของที่ถืออยู่ลง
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
        foreach (Collider hitCollider in hitColliders)
        {
            ICollectible collectible = hitCollider.GetComponentInParent<ICollectible>();
            if (collectible != null)
            {
                carriedItem = collectible;
                carriedItem.OnPickUp(carrySocket);
                PlayPlayerSFX(pickUpClip);
                break;
            }
        }
    }

    private bool TryInteractWithObject()
    {
        if (Physics.Raycast(transform.position + transform.up * 0.8f, transform.forward, out RaycastHit hit, carryRange))
        {
            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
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

    // ==========================================
    // EXTERNAL API (โคลน, บันได, แทรมโพลีน, เลือด, สตามิน่า)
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

    public void ClimbStep(float verticalDelta)
    {
        if (controller != null && controller.enabled)
        {
            velocity.y = 0f;
            jumpAirborneTimer = 0f;
            climbGraceTimer = 0.12f;
            controller.Move(Vector3.up * verticalDelta);
        }
    }

    public void Bounce(float force)
    {
        velocity.y = force;
        isGrounded = false;
        groundedGraceTimer = 0f;
        climbGraceTimer = 0f;
        jumpAirborneTimer = 0.25f;

        ForceGlideAnimation();
    }

    public void RestoreStamina(float amount)
    {
        currentStamina = Mathf.Clamp(currentStamina + amount, 0f, maxStamina);
        staminaRegenTimer = 0f;
        Debug.Log($"Stamina Restored! Current Stamina: {currentStamina}/{maxStamina}");
    }

    public void Heal(int amount)
    {
        Hp += amount;
        Debug.Log($"Player healed! Current HP: {Hp}/{maxHp}");
    }

    public void Equip(EquipmentSO equipment)
    {
        if (equipment != null)
        {
            Debug.Log($"{gameObject.name} equipped {equipment.itemName}.");
        }
    }

    public void TakeDamage(int damage, Character attacker)
    {
        if (isInvulnerable) return;

        isInvulnerable = true;
        invulnerabilityTimer = invulnerabilityDuration;
        Hp -= damage;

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
        climbGraceTimer = 0f;
        jumpAirborneTimer = 0f;
        UpdateFlapAudio(false);
    }

    // ==========================================
    // ANIMATION & AUDIO HELPERS
    // ==========================================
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

    private void UpdateFlapAudio(bool isGliding)
    {
        if (flapSource == null)
        {
            flapSource = GetComponent<AudioSource>();
            if (flapSource == null) return;
        }

        if (isGliding && flapClip != null)
        {
            flapSource.volume = flapVolume;
            if (!flapSource.isPlaying || flapSource.clip != flapClip)
            {
                flapSource.clip = flapClip;
                flapSource.loop = true;
                flapSource.Play();
            }
        }
        else if (flapSource.isPlaying && flapSource.clip == flapClip)
        {
            flapSource.Stop();
        }
    }

    private void HandleAnimationAndMovementSFX()
    {
        Vector3 horizontalVel = new Vector3(velocity.x, 0f, velocity.z);
        float horizontalSpeed = horizontalVel.magnitude;

        if (climbGraceTimer > 0f) climbGraceTimer -= Time.deltaTime;
        if (jumpAirborneTimer > 0f) jumpAirborneTimer -= Time.deltaTime;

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

        bool isClimbing = climbGraceTimer > 0f;
        bool effectiveGrounded = (jumpAirborneTimer <= 0f) && (controller.isGrounded || groundedGraceTimer > 0f || isClimbing);
        isGrounded = effectiveGrounded;

        if (!wasGroundedLastFrame && effectiveGrounded)
        {
            PlayPlayerSFX(landClip);
            footstepTimer = 0.1f;
        }
        wasGroundedLastFrame = effectiveGrounded;

        if (effectiveGrounded && !isClimbing && !isDashing && horizontalSpeed > 0.2f)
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
                    PlayPlayerSFX(pool[Random.Range(0, pool.Length)]);
                }

                footstepTimer = currentInterval;
            }
        }
        else
        {
            footstepTimer = 0f;
        }

        bool isGliding = !isClimbing && (!effectiveGrounded || jumpAirborneTimer > 0f);
        UpdateFlapAudio(isGliding);

        if (animator != null)
        {
            animator.SetFloat("Speed", horizontalSpeed);
            animator.SetBool("IsGrounded", effectiveGrounded);
            animator.SetFloat("VerticalVelocity", velocity.y);

            string desiredState;
            if (isGliding)
            {
                desiredState = floatStateName;
            }
            else if (horizontalSpeed > 0.05f || isClimbing)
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