using System.Collections.Generic;
using UnityEngine;
using static Noise3D;

public class NoiseComputation
{
    static PerlinNoise3D perlinNoise3D;
    static SimplexNoise3D simplexNoise3D;
    static VoronoiNoise3D voronoiNoise3D;

    static public void Init()
    {
        perlinNoise3D = new PerlinNoise3D();
        simplexNoise3D = new SimplexNoise3D();
        voronoiNoise3D = new VoronoiNoise3D();
    }

    public static Noise3D GetNoise3D(Noise3D.NoiseType noiseType)
    {
        switch (noiseType)
        {
            case Noise3D.NoiseType.Perlin:
                return perlinNoise3D;
            case Noise3D.NoiseType.Voronoi:
                return voronoiNoise3D;
            case NoiseType.Simplex:
                return simplexNoise3D;
            default:
                return null;
        }
    }

    public static float ComputeTotalNoise(Vector3 unitPoint, List<NoiseLayerSettings> noisesSettings)
    {
        float noiseValue = 0f;
        float firstLayerValue = -1f;

        for (int i = 0; i < noisesSettings.Count; i++)
        {
            float noise = NoiseComputation.Compute3DNoise(unitPoint, noisesSettings[i]);
            float mask = 1f;

            if (firstLayerValue < 0)
            {
                firstLayerValue = Mathf.Max(noise, 0);
            }
            else if (noisesSettings[i].useFirstActiveLayerAsFilter)
            {
                mask = firstLayerValue;
            }

            noiseValue += noise * mask;
        }

        return noiseValue;
    }

    public static float Compute3DNoise(Vector3 unitPoint, NoiseLayerSettings noiseLayerSettings)
    {
        if (!noiseLayerSettings.isActive)
        {
            return 0f;
        }

        switch (noiseLayerSettings.noiseFilterType)
        {
            case Noise3D.NoiseFilterType.Simple:
                return ComputeNoiseSimple(unitPoint, noiseLayerSettings);
            case Noise3D.NoiseFilterType.Rigid:
                return ComputeNoiseRigid(unitPoint, noiseLayerSettings);
            default:
                return 0f;
        }
    }

    public static float ComputeNoiseSimple(Vector3 unitPoint, NoiseLayerSettings noiseLayerSettings)
    {
        float totalNoise = 0;
        float roughness = noiseLayerSettings.noiseRoughness;
        float amplitude = noiseLayerSettings.noiseAmplitude;
        Noise3D noise3D = GetNoise3D(noiseLayerSettings.noiseType);
        if (noise3D == null) return 1f;

        for (int i = 0; i < noiseLayerSettings.nbOctave; i++)
        {
            float noiseValue = noise3D.Evaluate(unitPoint * roughness + noiseLayerSettings.noiseOffset, noiseLayerSettings); //[-1;1]
            totalNoise += (noiseValue + 1) * 0.5F * amplitude; //[0;amplitude]
            roughness *= noiseLayerSettings.roughnessMultPerOctave;
            amplitude *= noiseLayerSettings.amplitudeMultPerOctave;
        }

        return (totalNoise - noiseLayerSettings.minNoiseValue) * noiseLayerSettings.noiseStrenght;
    }

    public static float ComputeNoiseRigid(Vector3 unitPoint, NoiseLayerSettings noiseLayerSettings)
    {
        float totalNoise = 0;
        float roughness = noiseLayerSettings.noiseRoughness;
        float amplitude = noiseLayerSettings.noiseAmplitude;
        float weight = 1f;
        Noise3D noise3D = GetNoise3D(noiseLayerSettings.noiseType);
        if (noise3D == null) return 1f;

        for (int i = 0; i < noiseLayerSettings.nbOctave; i++)
        {
            float noiseValue = noise3D.Evaluate(unitPoint * roughness + noiseLayerSettings.noiseOffset, noiseLayerSettings); //[-1;1]
            noiseValue = (1 - Mathf.Abs(noiseValue)) * weight;
            weight = Mathf.Clamp01(noiseValue * noiseLayerSettings.weightMultiplier);
            totalNoise += noiseValue * amplitude;
            roughness *= noiseLayerSettings.roughnessMultPerOctave;
            amplitude *= noiseLayerSettings.amplitudeMultPerOctave;
        }

        return (totalNoise - noiseLayerSettings.minNoiseValue) * noiseLayerSettings.noiseStrenght;
    }
}
