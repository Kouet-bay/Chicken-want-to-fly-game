using UnityEngine;

public class PressurePlate : MonoBehaviour
{
    [SerializeField] private DoorPuzzleManager doorPuzzleManager;
    [SerializeField] private int plateID = 1;
    [SerializeField] private bool allowCarryableObject = true;

    private int objectsOnPlate = 0;

    private void OnTriggerEnter(Collider other)
    {
        if (IsValidTarget(other))
        {
            objectsOnPlate++;
            UpdatePlateState(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsValidTarget(other))
        {
            objectsOnPlate = Mathf.Max(0, objectsOnPlate - 1);
            if (objectsOnPlate == 0)
            {
                UpdatePlateState(false);
            }
        }
    }

    private bool IsValidTarget(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            return true;
        }

        if (allowCarryableObject && other.GetComponentInParent<CarryableObject>() != null)
        {
            return true;
        }

        return false;
    }

    private void UpdatePlateState(bool isPressed)
    {
        if (doorPuzzleManager != null)
        {
            doorPuzzleManager.SetPlateState(plateID, isPressed);
        }
    }
}