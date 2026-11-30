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

    [Header("Puzzle Solved Event")]
    [SerializeField] private UnityEvent onItemPlaced;

    private CarryableObject placedItem;
    public bool IsOccupied => placedItem != null;

    private void Reset()
    {
        snapPoint = transform;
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
        item.ApplyPuzzleSnap(finalPos, finalRot, lockItemAfterPlaced, disablePhysicsOnSnap);

        onItemPlaced?.Invoke();
        return true;
    }
}