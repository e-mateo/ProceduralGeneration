using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class NoiseLayerSettings
{
    [SerializeField] public bool isActive = true;
    [SerializeField] public Noise3D.NoiseType noiseType = Noise3D.NoiseType.Perlin;
    [SerializeField] public Noise3D.NoiseFilterType noiseFilterType = Noise3D.NoiseFilterType.Simple;
    [SerializeField] public bool useFirstActiveLayerAsFilter;

    [SerializeField][Range(1, 10)] public int nbOctave = 1;
    [SerializeField] public Vector3 noiseOffset = Vector3.zero;
    [SerializeField] public float noiseStrenght = 1f;
    [SerializeField] public float noiseRoughness = 1f;
    [SerializeField] public float roughnessMultPerOctave = 1f;
    [SerializeField] public float noiseAmplitude = 1f;
    [SerializeField] public float amplitudeMultPerOctave = 0.5f;
    [SerializeField] public float minNoiseValue = 0f;

    [SerializeField] public float weightMultiplier = 1f;

    [Header("Voronoi Paramaters")]
    [SerializeField] public int voronoi_cellSize = 5;
    [SerializeField] public bool voronoi_inverse = false;
}

[Serializable]
public class RenderingSettings
{
    [SerializeField] public Material planetMaterial;
    [SerializeField] public int textureResolution = 100;
    [SerializeField] public Texture2D texture;
}

[Serializable]
public class BiomeSettings
{
    [SerializeField] public List<NoiseLayerSettings> noisesSettings = new List<NoiseLayerSettings>();

    [Range(0, 1)]
    [SerializeField] public float startHeight;
    [SerializeField] public Gradient gradient;
    [SerializeField] public Gradient oceanGradient;
    [SerializeField] public Color tint;
    [Range(0, 1)]
    [SerializeField] public float tintPercent;
}

[Serializable]
public class BiomeBlendSettings
{
    [SerializeField] public NoiseLayerSettings biomeNoiseSettings;
    [SerializeField] public float NoiseOffset;
    [SerializeField] public float NoiseStrenght;
    [SerializeField][Range(0, 1)] public float biomeBlend;
}

[CreateAssetMenu(menuName = "Planet/PlanetSettings")]
public class PlanetSettings : ScriptableObject
{
    [Header("Shape")]
    [SerializeField] public float radius;

    [Header("Rendering")]
    [SerializeField] public RenderingSettings renderingSettings = new RenderingSettings();

    [Header("Biomes")]
    [SerializeField] public List<BiomeSettings> biomesSettings = new List<BiomeSettings>();
    [SerializeField] public BiomeBlendSettings biomeBlendSettings = new BiomeBlendSettings();
}
