using UnityEngine;

public class SpawnArea : MonoBehaviour
{
    // TODO: expose a way to get world-space half-extents from this
    // transform's scale (think about lossyScale vs localScale here,
    // and whether rotation matters for these platforms)

    public Vector3 GetRandomPointInArea()
    {
        // TODO: sample random X/Z within the area's bounds,
        // keep Y at this transform's own position.y

        //choose random x between min x and max x
        Vector3 randomPoint = Vector3.zero;
        float randomX = Random.Range(-0.5f, 0.5f);
        float randomZ = Random.Range(-0.5f, 0.5f);

        randomPoint = new Vector3(randomX, 0, randomZ);
        
        return transform.TransformPoint(randomPoint);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        //reset
        Gizmos.matrix = Matrix4x4.identity;
    }
#endif
}
