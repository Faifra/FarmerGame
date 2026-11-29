using UnityEngine;

public class BillBoardScript : MonoBehaviour
{

    [SerializeField] private Vector3 offset;
    
    void Update()
    {
	    gameObject.transform.LookAt(Camera.allCameras[0].transform);
        gameObject.transform.Rotate(offset);
    }
}
