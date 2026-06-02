using UnityEngine;

public class MarbleReset : MonoBehaviour
{
    [SerializeField] private float fallYLevel = -5f;
    [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 1f, 0f);

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (transform.position.y < fallYLevel)
        {
            ResetMarble();
        }
    }

    private void ResetMarble()
    {
        transform.position = respawnPosition;
        transform.rotation = Quaternion.identity;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }
}