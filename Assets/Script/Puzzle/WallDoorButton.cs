using UnityEngine;

public class WallDoorButton : Identity, IInteractable
{
    [Header("Door Puzzle Target")]
    [SerializeField] private DoorPuzzleManager doorPuzzleManager;

    private bool isTriggered = false;

    public void Use(Player player)
    {
        if (isTriggered || doorPuzzleManager == null) return;

        isTriggered = true;
        doorPuzzleManager.OpenDoors();
        Debug.Log($"{IdentityName} pressed permanently -> Doors opening.");
    }
}