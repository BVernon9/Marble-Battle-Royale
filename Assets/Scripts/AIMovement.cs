using UnityEngine;
using Fusion;

public class AIMovement : NetworkBehaviour
{
    private Rigidbody rb;
    [SerializeField] private float moveForce = 8f;
    [SerializeField] private float maxSpeed = 6f;
    [SerializeField] private float stoppingDistance = 1.2f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }


    public override void FixedUpdateNetwork()
    {

        if (!Object.HasStateAuthority)
        {
            return;
        }

        if (GameManager.Instance == null || !GameManager.Instance.IsReady)
        {
            return;
        }

        if (GameManager.Instance.CurrentState != GameState.InProgress)
        {
            return;
        }

        MarbleRoundState roundState = GetComponent<MarbleRoundState>();

        if (roundState == null || roundState.State != MarbleRoundState.ParticipantState.Active)
        {
            return;
        }


        //find marbles
        MarbleRoundState[] marbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        //loop through and find nearest marble
        MarbleRoundState nearestMarble = null;
        float nearestDistance = Mathf.Infinity;

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble.gameObject == gameObject)
            {
                continue;
            }

            if (marble.State != MarbleRoundState.ParticipantState.Active)
            {
                continue;
            }

            float distance = Vector3.Distance(transform.position, marble.transform.position);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestMarble = marble;
            }
        }

        if (nearestMarble == null)
        {
            return;
        }

        if (nearestDistance < stoppingDistance)
        {
            return;
        }

        Vector3 direction = nearestMarble.transform.position - transform.position;
        direction.y = 0f;
        direction = direction.normalized;

        if (rb.linearVelocity.magnitude < maxSpeed)
        {
            rb.AddForce(direction * moveForce, ForceMode.Force);
        }
    }
}
