using UnityEngine;

public class AssemblyPiece : MonoBehaviour
{
    [Header("Piece Info")]
    [SerializeField] private int pieceId = 1;

    public int PieceId => pieceId;
    public bool IsConsumed { get; private set; }

    public void ConsumeByPlane()
    {
        if (IsConsumed) return;
        IsConsumed = true;

        transform.SetParent(null);
        gameObject.SetActive(false);
    }
}