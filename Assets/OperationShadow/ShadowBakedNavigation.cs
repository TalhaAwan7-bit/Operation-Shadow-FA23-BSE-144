using UnityEngine;
using UnityEngine.AI;

// Stores editor-baked navigation when the optional NavMeshSurface package cannot resolve.
[DefaultExecutionOrder(-100)]
public sealed class ShadowBakedNavigation : MonoBehaviour
{
    public NavMeshData data;
    private NavMeshDataInstance instance;

    private void OnEnable()
    {
        if (data != null && !instance.valid) instance = NavMesh.AddNavMeshData(data);
    }

    private void OnDisable()
    {
        if (instance.valid) instance.Remove();
    }
}
