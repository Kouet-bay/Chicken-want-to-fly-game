using TMPro;
using UnityEngine;

public class CarryableObject : Identity, ICollectible
{
    [Header("Ladder Carry Orientation")]
    [SerializeField] private bool isLadder = false;
    [SerializeField] private Vector3 carryHorizontalEuler = new Vector3(90f, 0f, 0f);
    [SerializeField] private Vector3 carryLocalOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Puzzle Snap Settings")]
    [SerializeField] private float puzzleSnapSearchRadius = 2.5f;

    [Header("Normal Interact Prompt UI ([E])")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string promptMessage = "[E] Pick Up";
    [SerializeField] private string playerTag = "Player";

    private Rigidbody rb;
    private Collider col;
    private bool isLockedInPuzzle = false;
    private bool isCarried = false;
    private bool isPlayerInRange = false;
    private bool isSuppressedBySnapZone = false;
    private bool isBuried = false;

    public bool IsCarried => isCarried;
    public bool IsLockedInPuzzle => isLockedInPuzzle;
    public bool IsBuried => isBuried;

    private bool CanShowInteractPrompt => !isCarried && !isLockedInPuzzle && !isSuppressedBySnapZone && !isBuried;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();

        HidePrompt();
    }

    void Update()
    {
        if (!CanShowInteractPrompt)
        {
            HidePrompt();
            return;
        }

        if (isPlayerInRange)
        {
            ShowPrompt();
        }
    }

    public void SetBuried(bool buried)
    {
        isBuried = buried;
        if (isBuried)
        {
            HidePrompt();
        }
        else if (isPlayerInRange && CanShowInteractPrompt)
        {
            ShowPrompt();
        }
    }

    public void SetSuppressedBySnapZone(bool suppressed)
    {
        isSuppressedBySnapZone = suppressed;
        if (isSuppressedBySnapZone || isLockedInPuzzle)
        {
            HidePrompt();
        }
    }

    public void OnPickUp(Transform carrySocket)
    {
        if (isLockedInPuzzle || isBuried) return;

        isCarried = true;
        HidePrompt();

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

        isCarried = false;
        isSuppressedBySnapZone = false;

        PuzzlePlacementSlot nearestSlot = FindBestPuzzleSlot(puzzleSnapSearchRadius);
        if (nearestSlot != null && nearestSlot.TrySnapItem(this))
        {
            return;
        }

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

        if (isPlayerInRange && CanShowInteractPrompt)
        {
            ShowPrompt();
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
        if (isLockedInPuzzle)
        {
            isCarried = false;
            isSuppressedBySnapZone = false;
            isPlayerInRange = false;
            HidePrompt();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        isPlayerInRange = true;

        if (CanShowInteractPrompt)
        {
            ShowPrompt();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        isPlayerInRange = false;
        HidePrompt();
    }

    private void ShowPrompt()
    {
        if (!CanShowInteractPrompt) return;
        if (promptText != null) promptText.text = promptMessage;
        if (promptPanel != null && !promptPanel.activeSelf) promptPanel.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptPanel != null && promptPanel.activeSelf) promptPanel.SetActive(false);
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