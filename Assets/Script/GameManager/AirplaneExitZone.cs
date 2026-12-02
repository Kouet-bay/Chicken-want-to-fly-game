using UnityEngine;

public class AirplaneExitZone : MonoBehaviour
{
    [Header("Exit Settings")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool triggerOnEnterWhenReady = true;

    private bool hasTriggeredWin = false;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggeredWin || !other.CompareTag(playerTag)) return;

        bool isReady = AssemblyQuestManager.Instance != null && AssemblyQuestManager.Instance.IsPlaneAssembled;
        if (isReady && triggerOnEnterWhenReady)
        {
            CompleteExit();
        }
    }

    public void CompleteExit()
    {
        if (hasTriggeredWin) return;
        if (AssemblyQuestManager.Instance != null && !AssemblyQuestManager.Instance.IsPlaneAssembled) return;

        hasTriggeredWin = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowWinScreen();
        }
    }
}