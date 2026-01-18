using UnityEngine;

public class VoronoiNoise3D : Noise3D
{

    public override float Evaluate(Vector3 point, NoiseLayerSettings settings)
    {
        Vector3 p = point * settings.voronoi_cellSize;
        Vector3 p_floor = new Vector3(Mathf.Floor(p.x), Mathf.Floor(p.y), Mathf.Floor(p.z));
        Vector3 p_fract = new Vector3(p.x - p_floor.x, p.y - p_floor.y, p.z - p_floor.z);

        float minDistance = float.MaxValue;

        for(int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    Vector3 offset = new Vector3(x, y, z);
                    minDistance = Mathf.Min(minDistance, Vector3.Distance(p_fract - offset, Rand(p_floor + offset)));
                }
            }
        }

        if (settings.voronoi_inverse)
        {
            minDistance = 1.0f - minDistance;
        }

        return Mathf.Clamp01(minDistance) * 2f - 1f;
    }

    Vector3 Rand(Vector3 p)
    {
        return Fract(Sin(new Vector3(Vector3.Dot(p, new Vector3(142.9f, 387.2f, 57.3f)),
                                     Vector3.Dot(p, new Vector3(212.9f, 59.3f, 142.5f)),
                                     Vector3.Dot(p, new Vector3(197.3f, 264.7f, 121.6f)))) * 47293.7359f);
    }

    Vector3 Sin(Vector3 p)
    {
        return new Vector3(Mathf.Sin(p.x), Mathf.Sin(p.y), Mathf.Sin(p.z));
    }

    Vector3 Fract(Vector3 p)
    {
        return new Vector3(p.x - Mathf.Floor(p.x), p.y - Mathf.Floor(p.y), p.z - Mathf.Floor(p.z));
    }
}
