using UnityEngine;

public class TrampolinePad : MonoBehaviour
{
    [Header("Bounce Settings")]
    [SerializeField] private float bounceForce = 14f;       
    [SerializeField] private float bounceCooldown = 0.15f;   

    [Header("Optional Audio & Visual")]
    [SerializeField] private AudioClip bounceClip;
    [SerializeField] private Transform visualMesh;           
    [SerializeField] private float squashScaleY = 0.65f;
    [SerializeField] private float squashSpeed = 12f;

    [Header("Optional Animation")]
    [SerializeField] private Animator trampolineAnimator;
    [SerializeField] private string bounceTriggerName = "Bounce";

    private float lastBounceTime = -999f;
    private Vector3 initialVisualScale;

    private void Awake()
    {
        if (visualMesh != null)
        {
            initialVisualScale = visualMesh.localScale;
        }

        if (trampolineAnimator == null)
        {
            trampolineAnimator = GetComponentInChildren<Animator>();
        }
    }

    private void Update()
    {
        
        if (visualMesh != null)
        {
            Vector3 targetScale = initialVisualScale;
            visualMesh.localScale = Vector3.Lerp(visualMesh.localScale, targetScale, squashSpeed * Time.deltaTime);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryBounce(other);
    }

    private void OnTriggerStay(Collider other)
    {
        
        TryBounce(other);
    }

    private void TryBounce(Collider other)
    {
        if (Time.time - lastBounceTime < bounceCooldown) return;

        Player player = other.GetComponent<Player>();
        if (player == null)
        {
            player = other.GetComponentInParent<Player>();
        }

        if (player != null)
        {
            lastBounceTime = Time.time;

            
            player.Bounce(bounceForce);

            
            if (trampolineAnimator != null)
            {
                trampolineAnimator.ResetTrigger(bounceTriggerName);
                trampolineAnimator.SetTrigger(bounceTriggerName);
            }

            
            if (visualMesh != null)
            {
                visualMesh.localScale = new Vector3(
                    initialVisualScale.x,
                    initialVisualScale.y * squashScaleY,
                    initialVisualScale.z
                );
            }

            
            if (bounceClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(bounceClip);
            }
        }
    }
}