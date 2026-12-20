using UnityEngine;

// Cuộn dây bện theo kích thước BoxCollider sẵn có. Dùng chung cho đạo cụ trên sân thượng.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RopeCoil : MonoBehaviour
{
    Mesh coil;

    void Awake()
    {
        const int turns = 5, segments = 120 * turns, sides = 12;
        int rings = segments + 1;
        var vertices = new Vector3[rings * sides];
        var uv = new Vector2[vertices.Length];
        var faces = new int[segments * sides * 6];
        int index = 0;
        for (int i = 0; i < rings; i++)
        {
            float t = (float)i / segments;
            float angle = t * turns * Mathf.PI * 2;
            var radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            var center = new Vector3(-1.63f, -1.12f, 2.34f) + radial * Mathf.Lerp(4.5f, 13.7f, t);
            for (int j = 0; j < sides; j++)
            {
                float theta = j * 2 * Mathf.PI / sides;
                float braid = 1.07f + .085f * Mathf.Cos(3 * theta - angle * 24);
                int a = i * sides + j;
                vertices[a] = center + braid * (radial * Mathf.Cos(theta) + Vector3.forward * Mathf.Sin(theta));
                uv[a] = new Vector2((float)j / sides, t * 24);
                if (i == segments) continue;
                int b = i * sides + (j + 1) % sides;
                faces[index++] = a;
                faces[index++] = a + sides;
                faces[index++] = b;
                faces[index++] = b;
                faces[index++] = a + sides;
                faces[index++] = b + sides;
            }
        }
        coil = new Mesh { name = "Rope", vertices = vertices, uv = uv, triangles = faces };
        coil.RecalculateNormals();
        coil.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = coil;
    }

    void OnDestroy()
    {
        if (coil != null) Destroy(coil);
    }
}
