using UnityEngine;

public class BillBoardScript : MonoBehaviour
{
    [SerializeField] private Vector3 offset;

    private void LateUpdate()
    {
        Camera playerCamera = Camera.main;

        if (playerCamera == null)
            return;

        transform.rotation = Quaternion.LookRotation(
            playerCamera.transform.position - transform.position,
            playerCamera.transform.up
        );

        transform.Rotate(offset);
    }
}