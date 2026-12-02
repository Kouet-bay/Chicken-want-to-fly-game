using TMPro;
using UnityEngine;

public class InteractPrompt : MonoBehaviour
{
    [Header("Prompt UI")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;

    [Header("Settings")]
    [SerializeField] private string promptMessage = "[E] Pick Up";
    [SerializeField] private string playerTag = "Player";

    private bool isPlayerInRange = false;
    private CarryableObject carryable;

    private void Awake()
    {
        carryable = GetComponent<CarryableObject>();
    }

    private void Start()
    {
        if (promptPanel != null)
        {
            promptPanel.SetActive(false);
        }
    }

    private void Update()
    {
        // ซ่อนข้อความทันทีถ้าของชิ้นนี้ถูกยกขึ้นไปแล้ว หรือถูกล็อกเข้าจุดวางแล้ว
        if (isPlayerInRange && carryable != null && carryable.IsCarried)
        {
            HidePrompt();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;
        if (carryable != null && carryable.IsCarried) return;

        isPlayerInRange = true;
        ShowPrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        isPlayerInRange = false;
        HidePrompt();
    }

    private void ShowPrompt()
    {
        if (promptText != null) promptText.text = promptMessage;
        if (promptPanel != null) promptPanel.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptPanel != null) promptPanel.SetActive(false);
    }
}