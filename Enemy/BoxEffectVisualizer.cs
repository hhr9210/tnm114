using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class BoxEffectVisualizer : MonoBehaviour
{
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Mesh mesh;

    void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        mesh = new Mesh();
        meshFilter.mesh = mesh;
    }

    public void SetupBox(Vector3 size)
    {
        mesh.Clear();

        // 创建立方体的顶点
        Vector3[] vertices = new Vector3[]
        {
            new Vector3(-size.x/2, -size.y/2, -size.z/2),
            new Vector3(size.x/2, -size.y/2, -size.z/2),
            new Vector3(size.x/2, size.y/2, -size.z/2),
            new Vector3(-size.x/2, size.y/2, -size.z/2),
            new Vector3(-size.x/2, -size.y/2, size.z/2),
            new Vector3(size.x/2, -size.y/2, size.z/2),
            new Vector3(size.x/2, size.y/2, size.z/2),
            new Vector3(-size.x/2, size.y/2, size.z/2)
        };

        // 创建立方体的三角形
        int[] triangles = new int[]
        {
            0, 2, 1, 0, 3, 2,  // Front
            2, 3, 6, 3, 7, 6,  // Top
            1, 2, 5, 2, 6, 5,  // Right
            0, 4, 3, 3, 4, 7,  // Left
            4, 5, 7, 5, 6, 7,  // Back
            0, 1, 4, 1, 5, 4   // Bottom
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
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