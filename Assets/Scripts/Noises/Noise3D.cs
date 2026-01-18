using UnityEngine;

public abstract class Noise3D 
{
    public enum NoiseType { Perlin, Voronoi, Simplex }
    public enum NoiseFilterType { Simple, Rigid }

    public abstract float Evaluate(Vector3 point, NoiseLayerSettings settings);
}
