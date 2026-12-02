using UnityEngine;

public class DoorPuzzleManager : MonoBehaviour
{
    [Header("Sliding Doors (2 Panels)")]
    [SerializeField] private Transform leftDoor;
    [Tooltip("ทิศทางเลื่อนเทียบกับแกน Local ของบานซ้าย เช่น (-1, 0, 0) หรือ (0, 0, -1)")]
    [SerializeField] private Vector3 leftLocalOpenOffset = new Vector3(-2f, 0f, 0f);

    [SerializeField] private Transform rightDoor;
    [Tooltip("ทิศทางเลื่อนเทียบกับแกน Local ของบานขวา เช่น (1, 0, 0) หรือ (0, 0, 1)")]
    [SerializeField] private Vector3 rightLocalOpenOffset = new Vector3(2f, 0f, 0f);

    [Header("Slide Settings")]
    [SerializeField] private float slideSpeed = 3f;
    [SerializeField] private bool openPermanently = true;

    private bool isPuzzleSolved = false;

    private Vector3 leftClosedLocalPos;
    private Vector3 leftTargetLocalPos;

    private Vector3 rightClosedLocalPos;
    private Vector3 rightTargetLocalPos;

    private void Start()
    {
        if (leftDoor != null)
        {
            leftDoor.gameObject.SetActive(true);
            leftClosedLocalPos = leftDoor.localPosition;
            leftTargetLocalPos = leftClosedLocalPos;
        }

        if (rightDoor != null)
        {
            rightDoor.gameObject.SetActive(true);
            rightClosedLocalPos = rightDoor.localPosition;
            rightTargetLocalPos = rightClosedLocalPos;
        }
    }

    private void Update()
    {
        if (leftDoor != null && leftDoor.localPosition != leftTargetLocalPos)
        {
            leftDoor.localPosition = Vector3.MoveTowards(
                leftDoor.localPosition,
                leftTargetLocalPos,
                slideSpeed * Time.deltaTime
            );
        }

        if (rightDoor != null && rightDoor.localPosition != rightTargetLocalPos)
        {
            rightDoor.localPosition = Vector3.MoveTowards(
                rightDoor.localPosition,
                rightTargetLocalPos,
                slideSpeed * Time.deltaTime
            );
        }
    }

    public void SetPlateState(int plateID, bool isPressed)
    {
        if (isPuzzleSolved) return;

        if (isPressed)
        {
            OpenDoors();
        }
    }

    public void OpenDoors()
    {
        if (openPermanently)
        {
            isPuzzleSolved = true;
        }

        if (leftDoor != null)
        {
            leftTargetLocalPos = leftClosedLocalPos + leftLocalOpenOffset;
        }

        if (rightDoor != null)
        {
            rightTargetLocalPos = rightClosedLocalPos + rightLocalOpenOffset;
        }
    }
}