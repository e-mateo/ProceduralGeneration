using UnityEngine;

public class FlatFace
{
    private int res;

    private Vector3 up;
    private Vector3 axisA;
    private Vector3 axisB;

    private Mesh mesh;
    private PlanetGenerator planetGenerator;

#if UNITY_EDITOR
    public FlatFace(Mesh mesh, int res, Vector3 up, PlanetGenerator planetGenerator)
    {
        this.mesh = mesh;
        this.res  = res;
        this.up   = up;

        this.axisA = new(up.y, up.z, up.x);
        this.axisB = Vector3.Cross(up, axisA);

        this.planetGenerator = planetGenerator;
    }

    public void GenerateMesh()
    {
        int[] triangles = new int[(res - 1) * (res - 1) * 6];
        int triangleID = 0;
        Vector3[] vertices = new Vector3[res * res];
        Vector2[] uv = (mesh.uv.Length == vertices.Length) ? mesh.uv : new Vector2[vertices.Length];

        for (int y = 0; y < res; ++y)
        {
            for (int x = 0; x < res; ++x)
            {
                int i = x + y * res;
                Vector2 percent = new Vector2(x, y) / (res - 1);
                Vector3 pointOnUnitCube = up + (percent.x - 0.5f) * 2.0f * axisA + (percent.y - 0.5f) * 2.0f * axisB;
                Vector3 pointOnUnitSphere = pointOnUnitCube.normalized;
                float unscaledNoise = planetGenerator.Compute3DUnscaledNoise(pointOnUnitSphere, out float biomePercent);
                vertices[i] = pointOnUnitSphere * planetGenerator.Get3DScaledNoise(unscaledNoise);
                uv[i].x = biomePercent;
                uv[i].y = unscaledNoise;

                if (x != res - 1 && y != res - 1)
                {
                    triangles[triangleID]     = i;
                    triangles[triangleID + 1] = i + res + 1;
                    triangles[triangleID + 2] = i + res;
                    triangles[triangleID + 3] = i;
                    triangles[triangleID + 4] = i + 1;
                    triangles[triangleID + 5] = i + res + 1;
                    triangleID += 6;
                }
            }
        }

        //FlatShading(ref triangles, ref vertices, ref uv);

        mesh.Clear();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.uv = uv;
    }

    public void UpdateUV(PlanetGenerator planetGenerator)
    {
        Vector2[] uv = mesh.uv;

        for (int y = 0; y < res; ++y)
        {
            for (int x = 0; x < res; ++x)
            {
                int i = x + y * res;
                Vector2 percent = new Vector2(x, y) / (res - 1);
                Vector3 pointOnUnitCube = up + (percent.x - 0.5f) * 2.0f * axisA + (percent.y - 0.5f) * 2.0f * axisB;
                Vector3 pointOnUnitSphere = pointOnUnitCube.normalized;

            }

            mesh.uv = uv;
        }
    }
#endif
}
