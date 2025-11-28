using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ConeEffectVisualizer : MonoBehaviour
{
    private MeshFilter meshFilter;
    private Mesh mesh;
    private MeshRenderer meshRenderer;

    void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        mesh = new Mesh();
        meshFilter.mesh = mesh;
    }

    public void SetupCone(float radius, float angleDegrees, int segments = 20)
    {
        float yOffset = 0.05f;
        mesh.Clear();

        segments = Mathf.Max(segments, 3);
        int vertexCount = segments + 2;
        Vector3[] vertices = new Vector3[vertexCount];
        int[] triangles = new int[segments * 3];
        Vector2[] uv = new Vector2[vertexCount];

        vertices[0] = new Vector3(0, yOffset, 0);
        uv[0] = new Vector2(0.5f, 0.5f);

        float startAngle = -angleDegrees / 2;
        float angleStep = angleDegrees / segments;
        for (int i = 0; i <= segments; i++)
        {
            float currentAngle = startAngle + i * angleStep;
            float angleRad = currentAngle * Mathf.Deg2Rad;
            Vector3 point = new Vector3(Mathf.Sin(angleRad) * radius, yOffset, Mathf.Cos(angleRad) * radius);

            vertices[i + 1] = point;
            uv[i + 1] = new Vector2(point.x / (radius * 2) + 0.5f, point.z / (radius * 2) + 0.5f);
        }

        for (int i = 0; i < segments; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;

        mesh.RecalculateNormals();

#if UNITY_EDITOR
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 worldPos = transform.TransformPoint(vertices[i]);
            Debug.DrawRay(worldPos, transform.TransformDirection(mesh.normals[i]) * 0.5f, Color.blue, 10f);
            Debug.DrawRay(worldPos, Vector3.up * 0.1f, Color.green, 10f);
        }
#endif
    }

    public void SetupCircle(float radius, int segments = 30)
    {
        // 直接调用SetupCone并传入 360 度，实现代码复用。
        SetupCone(radius, 360f, segments);
    }

    public void SetColor(Color color)
    {
        if (meshRenderer != null && meshRenderer.material != null)
        {
            meshRenderer.material.color = color;
        }
    }

    public void SetActive(bool active)
    {
        if (meshRenderer != null)
        {
            meshRenderer.enabled = active;
        }
    }
}