using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Noise3D;
using Random = UnityEngine.Random;

public class PlanetGenerator : MonoBehaviour
{
    [SerializeField] private PlanetSettings planetSettings;
    public PlanetSettings PlanetSettings { get { return planetSettings; } }

    [SerializeField, Range(2, 512)]
    int res = 10;

    [SerializeField, HideInInspector] private MeshFilter[] meshFilters;
    [SerializeField, HideInInspector] private MeshRenderer[] meshRenderers;
    [SerializeField, HideInInspector] private MeshCollider[] meshColliders;

    [SerializeField] private FlatFace[] flatFaces;

    [SerializeField] private float minHeight;
    [SerializeField] private float maxHeight;

    [SerializeField] public Vector2 MinMaxHeight { get { return new Vector2(minHeight, maxHeight); } }
    [SerializeField] public Vector2 MinMaxHeightScaled;

    public bool IsVisible()
    {
        foreach (var mesh in meshRenderers)
        {
            if (mesh.isVisible)
            {
                return true;
            }
        }

        return false;
    }


#if UNITY_EDITOR

    public void GeneratePlanet()
    {
        Initialize();
        GenerateMesh();
        GenerateColors();
    }   

    void Initialize()
    {
        NoiseComputation.Init();

        if (meshFilters == null || meshFilters.Length == 0 || meshRenderers == null || meshRenderers.Length == 0 || meshColliders == null)
        {
            meshFilters = new MeshFilter[6];
            meshRenderers = new MeshRenderer[6];
            meshColliders = new MeshCollider[6];
        }

        flatFaces = new FlatFace[6];
        Vector3[] dir = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.back, Vector3.forward };

        for (int i = 0; i < 6; ++i)
        {
            if (meshFilters[i] == null)
            {
                GameObject meshGO = new GameObject("mesh");
                meshGO.transform.parent = transform;

                meshRenderers[i] = meshGO.AddComponent<MeshRenderer>();
                meshFilters[i] = meshGO.AddComponent<MeshFilter>();
                meshFilters[i].sharedMesh = new Mesh();
                meshColliders[i] = meshGO.AddComponent<MeshCollider>();
                meshGO.layer = LayerMask.NameToLayer("Planet");
            }

            meshRenderers[i].sharedMaterial = planetSettings.renderingSettings.planetMaterial;
            flatFaces[i] = new FlatFace(meshFilters[i].sharedMesh, res, dir[i], this);
        }

        minHeight = float.MaxValue;
        maxHeight = float.MinValue;
        MinMaxHeightScaled.x = float.MaxValue;
        MinMaxHeightScaled.y = float.MinValue;
    }

    void GenerateMesh()
    {
        foreach (FlatFace face in flatFaces)
        {
            face.GenerateMesh();
        }


        for (int i = 0;i < 6; ++i)
        {
            meshColliders[i].sharedMesh = meshFilters[i].sharedMesh;
        }
    }

    public float BiomePercentFromPoint(Vector3 point)
    {
        int n_biome = planetSettings.biomesSettings.Count;

        if (n_biome <= 1)
            return 0f;

        float heightPercent = (point.y + 1.0f) / 2.0f;
        heightPercent += (NoiseComputation.Compute3DNoise(point, planetSettings.biomeBlendSettings.biomeNoiseSettings) - planetSettings.biomeBlendSettings.NoiseOffset) * planetSettings.biomeBlendSettings.NoiseStrenght;
        
        float biomeID = 0;
        float blendRange = planetSettings.biomeBlendSettings.biomeBlend * 0.5f + 0.001f;

        for (int i = 0; i < n_biome; ++i)
        {
            float blend = Mathf.InverseLerp(-blendRange, blendRange, heightPercent - planetSettings.biomesSettings[i].startHeight);
            biomeID = (biomeID * (1-blend)) + (i * blend);
        }

        return (float)biomeID / (float)Mathf.Max(1, n_biome - 1);
    }

    public void GenerateColors()
    {
        RenderingSettings settings = planetSettings.renderingSettings;
        Texture2D texture = new Texture2D(settings.textureResolution * 2, planetSettings.biomesSettings.Count, TextureFormat.RGBA32, false, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] colors = new Color[settings.textureResolution * 2 * planetSettings.biomesSettings.Count];
        for (int i = 0; i < planetSettings.biomesSettings.Count; ++i)
        {
            BiomeSettings biome = planetSettings.biomesSettings[i];
            for (int j = 0; j < settings.textureResolution * 2; ++j)
            {
                Color gradientColor;
                if (j < settings.textureResolution)
                    gradientColor = biome.oceanGradient.Evaluate((float)j / ((float)settings.textureResolution - 1.0f));
                else
                    gradientColor = biome.gradient.Evaluate((float)(j - settings.textureResolution) / ((float)settings.textureResolution - 1.0f));

                colors[i * settings.textureResolution * 2 + j] = gradientColor * (1.0f - biome.tintPercent) + biome.tint * biome.tintPercent;
            }
        }
        texture.SetPixels(colors);
        texture.Apply();

        planetSettings.renderingSettings.texture = SaveAndGetTextureAsAsset(texture);

        //Set Materials Params
        planetSettings.renderingSettings.planetMaterial.SetFloat("_MinHeight", minHeight);
        planetSettings.renderingSettings.planetMaterial.SetFloat("_MaxHeight", maxHeight);
        planetSettings.renderingSettings.planetMaterial.SetTexture("_PlanetTexture", planetSettings.renderingSettings.texture);
    }

    private Texture2D SaveAndGetTextureAsAsset(Texture2D texture)
    {
        //Save the texture as an asset and load it to assign 
        string folderPath = "Assets/Resources/Textures/" + SceneManager.GetActiveScene().name;
        string assetName = gameObject.name + ".png";
        System.IO.Directory.CreateDirectory(folderPath);

        string path = folderPath + "/" + assetName;
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = (TextureImporter)TextureImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Default;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = false;
        ti.SaveAndReimport();
        return (Texture2D)AssetDatabase.LoadAssetAtPath(path, typeof(Texture2D));
    }

    #region Noise

    public float Compute3DUnscaledNoise(Vector3 unitPoint, out float biomePercent)
    {
        float biomeBlend = BiomePercentFromPoint(unitPoint);
        biomePercent = biomeBlend;
        biomeBlend *= (float)(Mathf.Max(1, planetSettings.biomesSettings.Count - 1));

        BiomeSettings biomeA = planetSettings.biomesSettings[Mathf.Clamp(Mathf.FloorToInt(biomeBlend), 0, planetSettings.biomesSettings.Count - 1)];
        BiomeSettings biomeB = planetSettings.biomesSettings[Mathf.Clamp(Mathf.FloorToInt(biomeBlend + 1), 0, planetSettings.biomesSettings.Count - 1)];

        float noiseValue;
        if (biomeA == biomeB)
        {
            noiseValue = NoiseComputation.ComputeTotalNoise(unitPoint, biomeA.noisesSettings);
        }
        else
        {
            float noiseBiomeA = NoiseComputation.ComputeTotalNoise(unitPoint, biomeA.noisesSettings);
            float noiseBiomeB = NoiseComputation.ComputeTotalNoise(unitPoint, biomeB.noisesSettings);
            noiseValue = Mathf.Lerp(noiseBiomeA, noiseBiomeB, biomeBlend - Mathf.Floor(biomeBlend));
        }

        minHeight = Mathf.Min(minHeight, noiseValue);
        maxHeight = Mathf.Max(maxHeight, noiseValue);
        return noiseValue;
    }

    public float Get3DScaledNoise(float unscaledNoise)
    {
        float noiseValue = Mathf.Max(0, unscaledNoise);
        float scaledNoise = planetSettings.radius * (1 + noiseValue);
        MinMaxHeightScaled.x = Mathf.Min(MinMaxHeightScaled.x, scaledNoise);
        MinMaxHeightScaled.y = Mathf.Max(MinMaxHeightScaled.y, scaledNoise);
        return scaledNoise;
    }
    #endregion

    #region RandomValues
    Gradient GenerateGradient()
    {
        Color start = new Color(Random.value, Random.value, Random.value);
        Color middle = new Color(Random.value, Random.value, Random.value);
        Color end = new Color(Random.value, Random.value, Random.value);

        GradientColorKey[] colorKeys = new GradientColorKey[3];
        colorKeys[0] = new GradientColorKey(start, 0f);
        colorKeys[1] = new GradientColorKey(middle, 0.5f);
        colorKeys[2] = new GradientColorKey(end, 1f);

        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
        alphaKeys[0] = new GradientAlphaKey(1f, 0f);
        alphaKeys[1] = new GradientAlphaKey(1f, 1f);

        Gradient gradient = new Gradient();
        gradient.SetKeys(colorKeys, alphaKeys);

        return gradient;
    }


    public void RandomizeColor()
    {
        for (int i = 0; i < planetSettings.biomesSettings.Count; ++i)
        {
            planetSettings.biomesSettings[i].gradient = GenerateGradient();
            planetSettings.biomesSettings[i].oceanGradient = GenerateGradient();
        }
    }

    public void RandomizePlanet()
    {
        planetSettings.radius = 20.0f; //Random.Range(10, 50);
        planetSettings.renderingSettings.textureResolution = 50; //Random.Range(10, 101);

        planetSettings.biomesSettings.Clear();
        int nb_biome = Random.Range(1, 4);

        for (int b = 0; b < nb_biome; ++b)
            planetSettings.biomesSettings.Add(new BiomeSettings());

        for (int i = 0; i < planetSettings.biomesSettings.Count; ++i)
        {
            planetSettings.biomesSettings[i].noisesSettings.Clear();
            int nb_noise = Random.Range(1, 4);

            for (int n = 0; n < nb_noise; ++n)
                planetSettings.biomesSettings[i].noisesSettings.Add(new NoiseLayerSettings());

            for (int j = 0; j < planetSettings.biomesSettings[i].noisesSettings.Count; ++j)
            {
                planetSettings.biomesSettings[i].noisesSettings[j].isActive = true; //Random.Range(0, 2) == 0;
                planetSettings.biomesSettings[i].noisesSettings[j].noiseType = (NoiseType)Random.Range(0, 3);
                planetSettings.biomesSettings[i].noisesSettings[j].noiseFilterType = (NoiseFilterType)Random.Range(0, 2);
                planetSettings.biomesSettings[i].noisesSettings[j].useFirstActiveLayerAsFilter = Random.Range(0, 2) == 0;

                planetSettings.biomesSettings[i].noisesSettings[j].nbOctave = Random.Range(2, 11);
                planetSettings.biomesSettings[i].noisesSettings[j].noiseOffset = new Vector3(Random.Range(-1000.0f, 1000.0f), Random.Range(-1000.0f, 1000.0f), Random.Range(-1000.0f, 1000.0f));
                planetSettings.biomesSettings[i].noisesSettings[j].noiseStrenght = Random.Range(0.1f, 0.5f) + ((float)j * 0.25f);
                planetSettings.biomesSettings[i].noisesSettings[j].noiseRoughness = Random.Range(0.5f, 1.25f);
                planetSettings.biomesSettings[i].noisesSettings[j].roughnessMultPerOctave = Random.Range(1.25f, 1.75f);
                planetSettings.biomesSettings[i].noisesSettings[j].noiseAmplitude = Random.Range(0.25f, 0.6f);
                planetSettings.biomesSettings[i].noisesSettings[j].amplitudeMultPerOctave = Random.Range(0.25f, 0.75f);
                planetSettings.biomesSettings[i].noisesSettings[j].minNoiseValue = Random.Range(0.25f, 0.5f);

                planetSettings.biomesSettings[i].noisesSettings[j].weightMultiplier = Random.Range(0.5f, 1.5f);
            }

            if(i == 0)
                planetSettings.biomesSettings[i].startHeight = 0f;
            else
                planetSettings.biomesSettings[i].startHeight = Random.Range(planetSettings.biomesSettings[i - 1].startHeight, 1.0f);

            planetSettings.biomesSettings[i].tintPercent = 0.0f;
        }

        planetSettings.biomeBlendSettings.biomeNoiseSettings.isActive = true; //Random.Range(0, 2) == 0;
        planetSettings.biomeBlendSettings.biomeNoiseSettings.noiseType = (NoiseType)Random.Range(0, 3);
        planetSettings.biomeBlendSettings.biomeNoiseSettings.noiseFilterType = (NoiseFilterType)Random.Range(0, 2);
        planetSettings.biomeBlendSettings.biomeNoiseSettings.useFirstActiveLayerAsFilter = Random.Range(0, 2) == 0;

        planetSettings.biomeBlendSettings.biomeNoiseSettings.nbOctave = Random.Range(2, 11);
        planetSettings.biomeBlendSettings.biomeNoiseSettings.noiseOffset = new Vector3(Random.Range(float.MinValue, float.MaxValue), Random.Range(float.MinValue, float.MaxValue), Random.Range(float.MinValue, float.MaxValue));
        planetSettings.biomeBlendSettings.biomeNoiseSettings.noiseStrenght = Random.Range(0.5f, 1.0f);
        planetSettings.biomeBlendSettings.biomeNoiseSettings.noiseRoughness = Random.Range(0.5f, 1.25f);
        planetSettings.biomeBlendSettings.biomeNoiseSettings.roughnessMultPerOctave = Random.Range(1.25f, 1.75f);
        planetSettings.biomeBlendSettings.biomeNoiseSettings.noiseAmplitude = Random.Range(0.25f, 0.6f);
        planetSettings.biomeBlendSettings.biomeNoiseSettings.amplitudeMultPerOctave = Random.Range(0.25f, 0.75f);
        planetSettings.biomeBlendSettings.biomeNoiseSettings.minNoiseValue = Random.Range(0.25f, 0.5f);

        planetSettings.biomeBlendSettings.biomeNoiseSettings.weightMultiplier = Random.Range(0.5f, 2.0f);

        planetSettings.biomeBlendSettings.NoiseOffset = 1.0f; //UnityEngine.Random.Range(0.0f, 1.0f);
        planetSettings.biomeBlendSettings.NoiseStrenght = 1.0f; //UnityEngine.Random.Range(0.0f, 1.0f);
        planetSettings.biomeBlendSettings.biomeBlend = 1.0f; //UnityEngine.Random.Range(0.0f, 1.0f);
    }
    #endregion
#endif

}


#if UNITY_EDITOR

[CustomEditor(typeof(PlanetGenerator)), CanEditMultipleObjects]
class PlanetGeneratorEditor : Editor
{
    PlanetGenerator planetGenerator;
    bool autoUpdate = false;

    private void Awake()
    {
        planetGenerator = (PlanetGenerator)target;
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        if(GUILayout.Button("GeneratePlanet"))
        {
            planetGenerator.GeneratePlanet();
        }
        if (GUILayout.Button("GenerateColors"))
        {
            planetGenerator.GenerateColors();
        }
        if (GUILayout.Button("RandomizePlanet"))
        {
            planetGenerator.RandomizePlanet();
            planetGenerator.GeneratePlanet();
        }
        if (GUILayout.Button("RandomizeColor"))
        {
            planetGenerator.RandomizeColor();
            planetGenerator.GenerateColors();
        }
        if (GUILayout.Button("RandomizeAll"))
        {
            planetGenerator.RandomizePlanet();
            planetGenerator.RandomizeColor();
            planetGenerator.GeneratePlanet();
        }

        autoUpdate = EditorGUILayout.Toggle("AutoUpdate ", autoUpdate);
        DisplayScriptableObject(planetGenerator.PlanetSettings);
    }

    public void DisplayScriptableObject(Object scriptable)
    {
        using (var check = new EditorGUI.ChangeCheckScope())
        {
            EditorGUILayout.InspectorTitlebar(true, scriptable);
            Editor editor = CreateEditor(scriptable);
            editor.OnInspectorGUI();

            if(check.changed && autoUpdate)
            {
                planetGenerator.GeneratePlanet();
            }
        }
    }
};
#endif
