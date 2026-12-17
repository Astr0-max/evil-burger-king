using UnityEngine;

public class FaceCamera : MonoBehaviour
{
    private void LateUpdate()
    {
        //face the same way the camera looks so the text is always readable
        transform.forward = Camera.main.transform.forward;
    }
}