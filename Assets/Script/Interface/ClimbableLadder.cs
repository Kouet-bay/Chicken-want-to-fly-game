using UnityEngine;

public class ClimbableLadder : MonoBehaviour
{
    [SerializeField] private float climbSpeed = 4.5f;
    [SerializeField] private float topStepForwardPush = 1.0f;

    private void OnTriggerStay(Collider other)
    {
        Player player = other.GetComponentInParent<Player>();
        if (player == null) return;

        float verticalInput = Input.GetAxisRaw("Vertical");
        if (Mathf.Abs(verticalInput) > 0.05f)
        {
            float verticalMove = verticalInput * climbSpeed * Time.deltaTime;
            player.ClimbStep(verticalMove);

            if (verticalInput > 0f && topStepForwardPush > 0f)
            {
                CharacterController cc = player.GetComponent<CharacterController>();
                if (cc != null && cc.enabled)
                {
                    Vector3 pushDir = new Vector3(
                        player.transform.forward.x,
                        0f,
                        player.transform.forward.z
                    ).normalized;
                    cc.Move(pushDir * (topStepForwardPush * Time.deltaTime));
                }
            }
        }
    }
}