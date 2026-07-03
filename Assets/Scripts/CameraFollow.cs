using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(0f, 6f, -8f);

    private Rigidbody targetRigidbody;

    public void SetTarget(Transform newTarget)
    {
        targetRigidbody = newTarget.GetComponent<Rigidbody>();
    }

    private void LateUpdate()
    {
        if (targetRigidbody == null)
        {
            return;
        }

        transform.position = targetRigidbody.position + offset;
        transform.LookAt(targetRigidbody.position);
    }
}