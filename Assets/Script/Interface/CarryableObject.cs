using UnityEngine;

public class CarryableObject : Identity, ICollectible
{
    [Header("Ladder Carry Orientation")]
    [SerializeField] private bool isLadder = false;
    [SerializeField] private Vector3 carryHorizontalEuler = new Vector3(90f, 0f, 0f);
    [SerializeField] private Vector3 carryLocalOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Puzzle Snap Settings")]
    [SerializeField] private float puzzleSnapSearchRadius = 2.5f;

    private Rigidbody rb;
    private Collider col;
    private bool isLockedInPuzzle = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
    }

    public void OnPickUp(Transform carrySocket)
    {
        if (isLockedInPuzzle) return;

        if (rb != null)
        {
            rb.isKinematic = true;
        }
        if (col != null)
        {
            col.enabled = false;
        }

        transform.SetParent(carrySocket);
        transform.localPosition = carryLocalOffset;
        transform.localRotation = isLadder
            ? Quaternion.Euler(carryHorizontalEuler)
            : Quaternion.identity;
    }

    public void OnUse(Player player)
    {
        Debug.Log($"{IdentityName} is being carried.");
    }

    public void OnDrop()
    {
        if (isLockedInPuzzle) return;

        // 1. ถ้าอยู่ใกล้จุดแก้ปริศนาที่รับของชิ้นนี้ได้ ให้ Snap เข้าตำแหน่งทันที
        PuzzlePlacementSlot nearestSlot = FindBestPuzzleSlot(puzzleSnapSearchRadius);
        if (nearestSlot != null && nearestSlot.TrySnapItem(this))
        {
            return;
        }

        // 2. ถ้าไม่ได้วางลงจุดปริศนา ให้ปลด Parent และเซ็ตฟิสิกส์ของ Rigidbody ให้เหมือน Cube
        transform.SetParent(null);

        if (col != null)
        {
            col.enabled = true;
        }
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.None;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(Vector3.up * 3f + transform.forward * 2f, ForceMode.Impulse);
        }
    }

    public void ApplyPuzzleSnap(Vector3 worldPos, Quaternion worldRot, bool lockAfterPlaced, bool disablePhysics)
    {
        transform.SetParent(null);
        transform.SetPositionAndRotation(worldPos, worldRot);

        if (col != null)
        {
            col.enabled = true;
        }

        if (rb != null && disablePhysics)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        isLockedInPuzzle = lockAfterPlaced;
    }

    private PuzzlePlacementSlot FindBestPuzzleSlot(float searchRadius)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, searchRadius);
        PuzzlePlacementSlot bestSlot = null;
        float bestDist = float.MaxValue;

        foreach (Collider hit in hits)
        {
            PuzzlePlacementSlot slot = hit.GetComponentInParent<PuzzlePlacementSlot>();
            if (slot != null && slot.CanAccept(this))
            {
                float dist = Vector3.Distance(transform.position, slot.transform.position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestSlot = slot;
                }
            }
        }

        return bestSlot;
    }
}