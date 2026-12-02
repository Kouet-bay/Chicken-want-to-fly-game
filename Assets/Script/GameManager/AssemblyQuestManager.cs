using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AssemblyQuestManager : MonoBehaviour
{
    public static AssemblyQuestManager Instance { get; private set; }

    [Header("Quest Settings")]
    [SerializeField] private int requiredPieces = 10;

    [Header("Optional Progress UI")]
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private string collectingFormat = "Parts: {0}/{1} - Find plane parts";
    [SerializeField] private string readyToAssembleText = "Parts: 10/10 - Assemble the plane";
    [SerializeField] private string findExitText = "Plane assembled - Find the exit";

    private readonly HashSet<int> collectedPieceIds = new HashSet<int>();

    public int CollectedCount => collectedPieceIds.Count;
    public int RequiredPieces => requiredPieces;
    public bool IsReadyToAssemble => collectedPieceIds.Count >= requiredPieces;
    public bool IsPlaneAssembled { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        IsPlaneAssembled = false;
        RefreshProgressUI();
    }

    public bool CollectPiece(int pieceId)
    {
        if (collectedPieceIds.Contains(pieceId))
        {
            return false;
        }

        collectedPieceIds.Add(pieceId);
        RefreshProgressUI();
        return true;
    }

    public void MarkPlaneAssembled()
    {
        IsPlaneAssembled = true;
        RefreshProgressUI();
    }

    private void RefreshProgressUI()
    {
        if (progressText == null) return;

        if (IsPlaneAssembled)
        {
            progressText.text = findExitText;
        }
        else if (IsReadyToAssemble)
        {
            progressText.text = readyToAssembleText;
        }
        else
        {
            progressText.text = string.Format(collectingFormat, CollectedCount, requiredPieces);
        }
    }
}