using UnityEngine;
using UnityEngine.UI;

public class HexMaker : Graphic
{
    Mesh mesh;
    [SerializeField] float Rad = 240f * 0.01f;
    [SerializeField] Shader shad;
    Material mat;
    Vector3[] dp = new Vector3[7];
    Vector3[] verts = new Vector3[7];
    Vector3 center;

    protected override void Awake()
    {
        base.Awake();
        center = rectTransform.rect.center;
        verts[0] = center;
        Vector2[] uv = new Vector2[7]; uv[0] = new Vector2(1, 0);
        for (int i = 1; i < 7; i++)
        {
            uv[i] = Vector2.zero;
            float deg = (30 + i * 60f) * Mathf.Deg2Rad; dp[i] = new Vector3(Mathf.Cos(deg) * Rad, Mathf.Sin(deg) * Rad, 0);
        }
        mesh = new Mesh { name = "HexRadar" }; mesh.MarkDynamic();
        mesh.SetVertices(verts);
        int[] trg = new int[18];
        for(int i = 0; i < 6; i++)
        {
            trg[i * 3] = 0; trg[i * 3 + 1] = i + 1; trg[i * 3 + 2] = (i + 1) % 6 + 1;
        }
        mesh.SetTriangles(trg, 0);
        mesh.uv = uv;
        mat = new Material(shad);
        var col1 = color; col1.a = 0.3f;
        var col2 = color; col2.a = 1f;
        mat.SetColor("_FillColor", col1); mat.SetColor("_OutlineColor", col2);
        material = mat;
    }

    public Vector3 UpdateVert(int id, float var)
    {
        verts[id + 1] = center + dp[id + 1] * var;
        return verts[id + 1];
    }
    public void BuildMesh()
    {
        SetVerticesDirty();
    }

    protected override void UpdateGeometry()
    {
        mesh.SetVertices(verts); mesh.RecalculateBounds();
        canvasRenderer.SetMesh(mesh);
    }

    protected override void OnDestroy()
    {
        if (mesh != null)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
        if(mat != null)
        {
            if (Application.isPlaying) Destroy(mat);
            else DestroyImmediate(mat);
        }
        base.OnDestroy();
    }
    
}
