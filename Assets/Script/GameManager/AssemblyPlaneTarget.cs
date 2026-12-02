using System.Collections;
using TMPro;
using UnityEngine;

public class AssemblyPlaneTarget : MonoBehaviour
{
    [Header("Plane Models")]
    [SerializeField] private GameObject incompletePlaneModel;
    [SerializeField] private GameObject completedPlaneModel;

    [Header("Final Piece Settings")]
    [SerializeField] private bool countPlaneAsFinalPiece = true;
    [SerializeField] private int planeFinalPieceId = 10;

    [Header("Door & Access Settings")]
    [SerializeField] private bool requireDoorOpen = false;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private KeyCode placeKey = KeyCode.Q;
    [SerializeField] private float acceptRadius = 4.5f;
    [SerializeField] private AudioClip placeClip;
    [SerializeField] private AudioClip completeClip;

    [Header("Prompt UI ([Q])")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string holdPartMessage = "Hold a part and press [Q] to place";
    [SerializeField] private string placePartMessage = "[Q] Place Part on Plane";
    [SerializeField] private string completeMessage = "Quest Complete! Open door & exit";

    private bool isPlayerInRange = false;
    private Transform playerTransform;
    private bool isWaitingForDrop = false;

    private void Start()
    {
        if (incompletePlaneModel != null) incompletePlaneModel.SetActive(true);
        if (completedPlaneModel != null) completedPlaneModel.SetActive(false);
        HidePrompt();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        isPlayerInRange = true;
        playerTransform = other.transform;
        RefreshPrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        isPlayerInRange = false;
        playerTransform = null;
        HidePrompt();
    }

    private void Update()
    {
        if (requireDoorOpen) return;

        // สำรองกรณี Trigger ข้ามเฟรม: ถ้าผู้เล่นอยู่ใกล้เครื่องบินในระยะ acceptRadius ก็ให้ใช้งานได้เช่นกัน
        if (!isPlayerInRange && playerTransform != null)
        {
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist <= acceptRadius)
            {
                isPlayerInRange = true;
            }
        }

        if (!isPlayerInRange) return;

        RefreshPrompt();

        if (!isWaitingForDrop && Input.GetKeyDown(placeKey))
        {
            StartCoroutine(AcceptPieceAfterDropRoutine());
        }
    }

    private IEnumerator AcceptPieceAfterDropRoutine()
    {
        isWaitingForDrop = true;

        // รอ 1 เฟรมให้สคริปต์ฝั่ง Player ปล่อยของออกจากมือให้เรียบร้อยก่อน
        yield return null;

        AssemblyPiece targetPiece = FindPieceToAccept();
        if (targetPiece != null)
        {
            ReceivePiece(targetPiece);
        }

        isWaitingForDrop = false;
    }

    private AssemblyPiece FindPieceToAccept()
    {
        // 1. กรณีชิ้นส่วนยังติดอยู่กับ Player
        if (playerTransform != null)
        {
            AssemblyPiece[] underPlayer = playerTransform.GetComponentsInChildren<AssemblyPiece>(false);
            for (int i = 0; i < underPlayer.Length; i++)
            {
                if (underPlayer[i] != null && !underPlayer[i].IsConsumed)
                {
                    return underPlayer[i];
                }
            }
        }

        // 2. กรณีผู้เล่นเพิ่งกด Q ทิ้งของลงมา -> หาชิ้นที่ยังไม่ถูกใช้และอยู่ใกล้ตัวเครื่องบินหรือผู้เล่น
        AssemblyPiece[] allPieces = FindObjectsByType<AssemblyPiece>(FindObjectsSortMode.None);
        AssemblyPiece bestPiece = null;
        float bestDistance = acceptRadius;

        for (int i = 0; i < allPieces.Length; i++)
        {
            AssemblyPiece piece = allPieces[i];
            if (piece == null || piece.IsConsumed || !piece.gameObject.activeInHierarchy) continue;

            float distToPlane = Vector3.Distance(transform.position, piece.transform.position);
            float distToPlayer = playerTransform != null
                ? Vector3.Distance(playerTransform.position, piece.transform.position)
                : distToPlane;

            float effectiveDist = Mathf.Min(distToPlane, distToPlayer);
            if (effectiveDist <= bestDistance)
            {
                bestDistance = effectiveDist;
                bestPiece = piece;
            }
        }

        return bestPiece;
    }

    public bool ReceivePiece(AssemblyPiece piece)
    {
        if (piece == null || piece.IsConsumed) return false;
        if (AssemblyQuestManager.Instance == null) return false;
        if (AssemblyQuestManager.Instance.IsPlaneAssembled) return false;

        bool added = AssemblyQuestManager.Instance.CollectPiece(piece.PieceId);
        if (!added) return false;

        piece.ConsumeByPlane();

        if (placeClip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(placeClip);
        }

        if (countPlaneAsFinalPiece &&
            AssemblyQuestManager.Instance.CollectedCount >= AssemblyQuestManager.Instance.RequiredPieces - 1)
        {
            AssemblyQuestManager.Instance.CollectPiece(planeFinalPieceId);
        }

        if (AssemblyQuestManager.Instance.IsReadyToAssemble)
        {
            CompleteQuestAtPlane();
        }

        RefreshPrompt();
        return true;
    }

    private void CompleteQuestAtPlane()
    {
        AssemblyQuestManager.Instance.MarkPlaneAssembled();

        if (incompletePlaneModel != null) incompletePlaneModel.SetActive(false);
        if (completedPlaneModel != null) completedPlaneModel.SetActive(true);

        if (completeClip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(completeClip);
        }
    }

    private void RefreshPrompt()
    {
        if (!isPlayerInRange)
        {
            HidePrompt();
            return;
        }

        if (AssemblyQuestManager.Instance != null && AssemblyQuestManager.Instance.IsPlaneAssembled)
        {
            if (promptText != null) promptText.text = completeMessage;
            if (promptPanel != null && !promptPanel.activeSelf) promptPanel.SetActive(true);
            return;
        }

        bool hasPiece = FindPieceToAccept() != null;
        if (promptText != null)
        {
            promptText.text = hasPiece ? placePartMessage : holdPartMessage;
        }

        if (promptPanel != null && !promptPanel.activeSelf) promptPanel.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptPanel != null && promptPanel.activeSelf) promptPanel.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, acceptRadius);
    }
}