using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class PuzzlePlacementSlot : MonoBehaviour
{
    [Header("Allowed Item")]
    [Tooltip("ระบุชื่อ Identity Name ของของที่รับ เช่น Ladder (ปล่อยว่างหากรับทุกชิ้นที่ยกได้)")]
    [SerializeField] private string requiredIdentityName = "";

    [Header("Snap Placement")]
    [SerializeField] private Transform snapPoint;
    [SerializeField] private Vector3 snapLocalPositionOffset = Vector3.zero;
    [SerializeField] private Vector3 snapLocalEulerOffset = Vector3.zero;
    [SerializeField] private bool lockItemAfterPlaced = true;
    [SerializeField] private bool disablePhysicsOnSnap = true;

    [Header("Snap Zone Prompt UI ([Q])")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string hintMessage = "Place Wood Here [Q]";
    [SerializeField] private string playerTag = "Player";

    [Header("Puzzle Solved Event")]
    [SerializeField] private UnityEvent onItemPlaced;

    private CarryableObject placedItem;
    private CarryableObject activeCarriedItem;
    public bool IsOccupied => placedItem != null;

    private void Reset()
    {
        snapPoint = transform;
    }

    private void Start()
    {
        if (promptPanel != null)
        {
            promptPanel.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsOccupied || !other.CompareTag(playerTag)) return;

        // ระงับ Text [E] ของไอเทมที่ผู้เล่นกำลังถืออยู่เมื่อเข้ามาในโซน Snap
        activeCarriedItem = other.GetComponentInChildren<CarryableObject>();
        if (activeCarriedItem != null)
        {
            activeCarriedItem.SetSuppressedBySnapZone(true);
        }

        if (promptText != null) promptText.text = hintMessage;
        if (promptPanel != null) promptPanel.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        if (activeCarriedItem != null)
        {
            activeCarriedItem.SetSuppressedBySnapZone(false);
            activeCarriedItem = null;
        }

        if (promptPanel != null) promptPanel.SetActive(false);
    }

    public bool CanAccept(CarryableObject item)
    {
        if (item == null || IsOccupied) return false;

        if (!string.IsNullOrEmpty(requiredIdentityName) && item.IdentityName != requiredIdentityName)
        {
            return false;
        }

        return true;
    }

    public bool TrySnapItem(CarryableObject item)
    {
        if (!CanAccept(item)) return false;

        Transform anchor = snapPoint != null ? snapPoint : transform;
        Vector3 finalPos = anchor.TransformPoint(snapLocalPositionOffset);
        Quaternion finalRot = anchor.rotation * Quaternion.Euler(snapLocalEulerOffset);

        placedItem = item;
        item.SetSuppressedBySnapZone(false);
        item.ApplyPuzzleSnap(finalPos, finalRot, lockItemAfterPlaced, disablePhysicsOnSnap);

        if (activeCarriedItem == item)
        {
            activeCarriedItem = null;
        }

        // ซ่อนข้อความของโซน Snap ทันทีเมื่อวางของสำเร็จ
        if (promptPanel != null)
        {
            promptPanel.SetActive(false);
        }

        onItemPlaced?.Invoke();
        return true;
    }
}