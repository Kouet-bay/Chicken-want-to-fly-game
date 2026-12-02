using TMPro;
using UnityEngine;

public class BuriedDirtPile : MonoBehaviour, IInteractable
{
    [Header("Dig Settings")]
    [SerializeField] private int hitsToDig = 1;
    [SerializeField] private bool destroyOnDig = true;
    [SerializeField] private GameObject buriedObjectToReveal;

    [Header("Feedback (Optional)")]
    [SerializeField] private ParticleSystem digEffectPrefab;
    [SerializeField] private AudioClip digClip;

    [Header("Interact Prompt UI ([E])")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string digPromptMessage = "[E] Dig";
    [SerializeField] private string playerTag = "Player";

    private int currentHits = 0;
    private bool isCompleted = false;
    private bool isPlayerInRange = false;
    private Collider[] pileColliders;
    private Renderer[] pileRenderers;
    private CarryableObject buriedCarryable;

    private void Awake()
    {
        pileColliders = GetComponentsInChildren<Collider>(true);
        pileRenderers = GetComponentsInChildren<Renderer>(true);

        if (buriedObjectToReveal != null)
        {
            buriedCarryable = buriedObjectToReveal.GetComponentInChildren<CarryableObject>(true);
            if (buriedCarryable != null)
            {
                buriedCarryable.SetBuried(true);
            }

            if (!buriedObjectToReveal.activeSelf)
            {
                // กรณีซ่อนของไว้ตั้งแต่แรก ให้เปิดใช้งานเมื่อขุดเสร็จ
                buriedObjectToReveal.SetActive(false);
            }
        }

        HidePrompt();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isCompleted || !other.CompareTag(playerTag)) return;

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
        if (isCompleted) return;

        currentHits++;

        if (digEffectPrefab != null)
        {
            Instantiate(digEffectPrefab, transform.position, Quaternion.identity);
        }

        if (digClip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(digClip);
        }

        if (currentHits >= hitsToDig)
        {
            CompleteDig();
        }
        else if (isPlayerInRange)
        {
            ShowPrompt();
        }
    }

    private void CompleteDig()
    {
        isCompleted = true;
        isPlayerInRange = false;
        HidePrompt();

        if (buriedObjectToReveal != null)
        {
            buriedObjectToReveal.SetActive(true);
        }

        if (buriedCarryable != null)
        {
            buriedCarryable.SetBuried(false);
        }

        if (destroyOnDig)
        {
            Destroy(gameObject);
        }
        else
        {
            foreach (Renderer r in pileRenderers)
            {
                if (r != null) r.enabled = false;
            }
            foreach (Collider c in pileColliders)
            {
                if (c != null) c.enabled = false;
            }
        }
    }

    private void OnDisable()
    {
        HidePrompt();
    }

    private void ShowPrompt()
    {
        if (isCompleted) return;
        if (promptText != null) promptText.text = digPromptMessage;
        if (promptPanel != null && !promptPanel.activeSelf) promptPanel.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptPanel != null && promptPanel.activeSelf) promptPanel.SetActive(false);
    }
}