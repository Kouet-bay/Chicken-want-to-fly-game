using UnityEngine;

public class AmbientNPC : MonoBehaviour
{
    private enum NPCState
    {
        IdleAction,
        Walking
    }

    [Header("Movement & Roaming")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float roamRadius = 4f;
    [SerializeField] private float turnSpeed = 8f;
    [SerializeField] private float arrivalThreshold = 0.2f;
    [SerializeField] private float gravity = -20f;

    [Header("Action & Idle Timing")]
    [SerializeField] private float minIdleTime = 1.5f;
    [SerializeField] private float maxIdleTime = 4f;
    [SerializeField] private float minWalkTime = 2f;
    [SerializeField] private float maxWalkTime = 5f;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string idleActionStateName = "Armature|Playing_Mud";
    [SerializeField] private string walkStateName = "Armature|Walking";
    [SerializeField] private string[] extraActionTriggers;
    [SerializeField] private float crossFadeDuration = 0.1f;

    [Header("Ambient Audio (เสียงหมู / เสียงไก่ / เสียงประกอบ)")]
    [SerializeField] private AudioClip[] ambientClips;
    [SerializeField] private float minSoundInterval = 3f;
    [SerializeField] private float maxSoundInterval = 8f;
    [SerializeField] [Range(0f, 1f)] private float soundVolume = 1f;
    [SerializeField] private float maxHearDistance = 20f;

    private NPCState currentState = NPCState.IdleAction;
    private Vector3 originPosition;
    private Vector3 targetPosition;
    private float stateTimer = 0f;
    private float soundTimer = 0f;
    private float verticalVelocity = 0f;
    private string currentAnimState = "";

    private CharacterController characterController;
    private Transform playerTransform;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void Start()
    {
        originPosition = transform.position;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }

        soundTimer = Random.Range(minSoundInterval * 0.5f, maxSoundInterval);
        EnterIdleAction();
    }

    private void Update()
    {
        HandleSoundTimer();

        switch (currentState)
        {
            case NPCState.IdleAction:
                UpdateIdleAction();
                break;
            case NPCState.Walking:
                UpdateWalking();
                break;
        }

        ApplyGravityOnly();
    }

    private void EnterIdleAction()
    {
        currentState = NPCState.IdleAction;
        stateTimer = Random.Range(minIdleTime, maxIdleTime);

        PlayAnimationState(idleActionStateName);

        if (animator != null && extraActionTriggers != null && extraActionTriggers.Length > 0)
        {
            if (Random.value < 0.65f)
            {
                string chosenTrigger = extraActionTriggers[Random.Range(0, extraActionTriggers.Length)];
                if (!string.IsNullOrEmpty(chosenTrigger))
                {
                    animator.ResetTrigger(chosenTrigger);
                    animator.SetTrigger(chosenTrigger);
                }
            }
        }
    }

    private void UpdateIdleAction()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            EnterWalking();
        }
    }

    private void EnterWalking()
    {
        currentState = NPCState.Walking;
        stateTimer = Random.Range(minWalkTime, maxWalkTime);
        targetPosition = PickRandomPointAroundOrigin();

        PlayAnimationState(walkStateName);
    }

    private void UpdateWalking()
    {
        stateTimer -= Time.deltaTime;

        Vector3 toTarget = targetPosition - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude <= arrivalThreshold || stateTimer <= 0f)
        {
            EnterIdleAction();
            return;
        }

        Vector3 moveDir = toTarget.normalized;

        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            targetRot.eulerAngles = new Vector3(0f, targetRot.eulerAngles.y, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        Vector3 displacement = moveDir * moveSpeed * Time.deltaTime;

        if (characterController != null && characterController.enabled)
        {
            characterController.Move(displacement);
        }
        else
        {
            transform.position += displacement;
        }
    }

    private void ApplyGravityOnly()
    {
        if (characterController != null && characterController.enabled)
        {
            if (characterController.isGrounded && verticalVelocity < -2f)
            {
                verticalVelocity = -2f;
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }

            characterController.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        }
    }

    private Vector3 PickRandomPointAroundOrigin()
    {
        Vector2 randomCircle = Random.insideUnitCircle * roamRadius;
        return new Vector3(
            originPosition.x + randomCircle.x,
            originPosition.y,
            originPosition.z + randomCircle.y
        );
    }

    private void HandleSoundTimer()
    {
        if (ambientClips == null || ambientClips.Length == 0) return;

        soundTimer -= Time.deltaTime;
        if (soundTimer <= 0f)
        {
            soundTimer = Random.Range(minSoundInterval, maxSoundInterval);

            if (playerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, playerTransform.position);
                if (dist > maxHearDistance) return;
            }

            AudioClip clip = ambientClips[Random.Range(0, ambientClips.Length)];
            if (clip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(clip);
            }
        }
    }

    private void PlayAnimationState(string stateName)
    {
        if (animator == null || string.IsNullOrEmpty(stateName)) return;

        if (stateName != currentAnimState)
        {
            string resolvedState = ResolveStateName(stateName);
            if (!string.IsNullOrEmpty(resolvedState))
            {
                int stateHash = Animator.StringToHash(resolvedState);
                animator.CrossFadeInFixedTime(stateHash, crossFadeDuration, 0, 0f);
                currentAnimState = stateName;
            }
            else
            {
                Debug.LogWarning($"[AmbientNPC] ไม่พบ State '{stateName}' ใน Animator ของ {gameObject.name}");
            }
        }
    }

    private string ResolveStateName(string requestedName)
    {
        int directHash = Animator.StringToHash(requestedName);
        if (animator.HasState(0, directHash))
        {
            return requestedName;
        }

        string[] candidates =
        {
            requestedName,
            "Armature|" + requestedName,
            requestedName.Replace("Armature|", ""),
            requestedName.ToLower(),
            requestedName.ToUpper()
        };

        foreach (string candidate in candidates)
        {
            int hash = Animator.StringToHash(candidate);
            if (animator.HasState(0, hash))
            {
                return candidate;
            }
        }

        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? originPosition : transform.position;
        Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.35f);
        Gizmos.DrawWireSphere(center, roamRadius);
    }
}