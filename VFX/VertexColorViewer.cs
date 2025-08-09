using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
public class VertexColorViewer : MonoBehaviour
{
    public float gizmoSize = 0.01f;
    public bool drawWhenNotSelected = false;

    private void OnDrawGizmos()
    {
        if (!drawWhenNotSelected) return;
        DrawVertexColors();
    }

    private void OnDrawGizmosSelected()
    {
        DrawVertexColors();
    }

    private void DrawVertexColors()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null)
            return;

        Mesh mesh = mf.sharedMesh;
        if (!mesh.isReadable)
        {
            Debug.LogWarning($"{name}: Mesh is not readable.");
            return;
        }

        var vertices = mesh.vertices;
        var colors = mesh.colors;

        if (colors == null || colors.Length != vertices.Length)
        {
            Debug.LogWarning($"{name}: Mesh has no vertex colors.");
            return;
        }

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 worldPos = transform.TransformPoint(vertices[i]);
            Gizmos.color = colors[i];
            Gizmos.DrawSphere(worldPos, gizmoSize);
        }
    }
}
