using TMPro;
using UnityEngine;

public class AssemblyStation : MonoBehaviour, IInteractable
{
    [Header("Assembly Settings")]
    [SerializeField] private GameObject assembledPlaneModel;
    [SerializeField] private GameObject exitBlockerOrDoor;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private AudioClip assembleClip;

    [Header("Prompt UI ([E])")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string needMoreMessage = "[E] Need 10 Parts";
    [SerializeField] private string readyAssembleMessage = "[E] Assemble Plane";
    [SerializeField] private string assembledMessage = "Plane Ready - Go to Exit";

    private bool isAssembled = false;
    private bool isPlayerInRange = false;

    private void Start()
    {
        if (assembledPlaneModel != null)
        {
            assembledPlaneModel.SetActive(false);
        }
        HidePrompt();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        isPlayerInRange = true;
        ShowPrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        isPlayerInRange = false;
        HidePrompt();
    }

    public void Use(Player player)
    {
        TryAssemble();
    }

    public void TryAssemble()
    {
        if (isAssembled || AssemblyQuestManager.Instance == null) return;
        if (!AssemblyQuestManager.Instance.IsReadyToAssemble)
        {
            ShowPrompt();
            return;
        }

        isAssembled = true;
        AssemblyQuestManager.Instance.MarkPlaneAssembled();

        if (assembledPlaneModel != null)
        {
            assembledPlaneModel.SetActive(true);
        }

        // เปิดทางออกหรือเอาสิ่งกีดขวางออกเมื่อประกอบเครื่องบินเสร็จ
        if (exitBlockerOrDoor != null)
        {
            exitBlockerOrDoor.SetActive(false);
        }

        if (assembleClip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(assembleClip);
        }

        if (isPlayerInRange)
        {
            ShowPrompt();
        }
        else
        {
            HidePrompt();
        }
    }

    private void ShowPrompt()
    {
        if (promptText != null && AssemblyQuestManager.Instance != null)
        {
            if (isAssembled)
            {
                promptText.text = assembledMessage;
            }
            else
            {
                int current = AssemblyQuestManager.Instance.CollectedCount;
                int total = AssemblyQuestManager.Instance.RequiredPieces;
                promptText.text = AssemblyQuestManager.Instance.IsReadyToAssemble
                    ? readyAssembleMessage
                    : $"{needMoreMessage} ({current}/{total})";
            }
        }

        if (promptPanel != null && !promptPanel.activeSelf) promptPanel.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptPanel != null && promptPanel.activeSelf) promptPanel.SetActive(false);
    }
}