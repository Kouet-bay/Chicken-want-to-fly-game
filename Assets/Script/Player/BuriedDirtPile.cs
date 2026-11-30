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

    private int currentHits = 0;
    private Collider[] pileColliders;
    private Renderer[] pileRenderers;

    private void Awake()
    {
        pileColliders = GetComponentsInChildren<Collider>(true);
        pileRenderers = GetComponentsInChildren<Renderer>(true);

        if (buriedObjectToReveal != null && !buriedObjectToReveal.activeSelf)
        {
            // กรณีซ่อนของไว้ตั้งแต่แรก ให้เปิดใช้งานเมื่อขุดเสร็จ
            buriedObjectToReveal.SetActive(false);
        }
    }

    public void Use(Player player)
    {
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
    }

    private void CompleteDig()
    {
        if (buriedObjectToReveal != null)
        {
            buriedObjectToReveal.SetActive(true);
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
}