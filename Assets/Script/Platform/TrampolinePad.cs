using UnityEngine;

public class TrampolinePad : MonoBehaviour
{
    [Header("Bounce Settings")]
    [SerializeField] private float bounceForce = 14f;       // ความแรงในการเด้งขึ้นแกน Y
    [SerializeField] private float bounceCooldown = 0.15f;   // กันการเด้งซ้ำถี่เกินไปในเสี้ยววินาที

    [Header("Optional Audio & Visual")]
    [SerializeField] private AudioClip bounceClip;
    [SerializeField] private Transform visualMesh;           // ถ้าอยากให้แผ่นยุบ-เด้งขยับตาม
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
        // คืนรูปทรงแผ่นแทรมโพลีนกลับสู่ปกติอย่างนุ่มนวล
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
        // เผื่อกรณีผู้เล่นหล่นลงมาทับตรงๆ หรือเดินเข้าชนขอบ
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

            // สั่งให้ Player เด้งขึ้น
            player.Bounce(bounceForce);

            // สั่งเล่นแอนิเมชันเด้งบนแทรมโพลีน
            if (trampolineAnimator != null)
            {
                trampolineAnimator.ResetTrigger(bounceTriggerName);
                trampolineAnimator.SetTrigger(bounceTriggerName);
            }

            // ยุบ Visual เล็กน้อยตอนโดนเหยียบ
            if (visualMesh != null)
            {
                visualMesh.localScale = new Vector3(
                    initialVisualScale.x,
                    initialVisualScale.y * squashScaleY,
                    initialVisualScale.z
                );
            }

            // เล่นเสียง SFX ผ่าน AudioManager ถ้ามี
            if (bounceClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(bounceClip);
            }
        }
    }
}