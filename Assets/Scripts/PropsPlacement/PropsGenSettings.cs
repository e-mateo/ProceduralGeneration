using System;
using Unity.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;
using Random = UnityEngine.Random;
using UnityEngine.Serialization;

[Serializable]
public class PropMesh
{
    [SerializeField] public GameObject gameObject;
    [SerializeField][HideInInspector] public Mesh mesh;
    [SerializeField][HideInInspector] public Material material;
    [SerializeField] public int biomeID;
    [SerializeField] public bool castShadow;
    [SerializeField][Range(0f, 1f)][FormerlySerializedAs("probabilityOnThisBiome")] public float probabiltyIfMultiplePropsAvailable;
}

[Serializable]
public class PoissonSamplingClass
{
    [SerializeField] public float minDistSameClass;
    [SerializeField] public float minDistOtherClass;
}

[CreateAssetMenu(menuName = "Planet/PropsGenSettings")]
public class PropsGenSettings : ScriptableObject
{

    [Header("Random Grid Sampling")]
    [SerializeField][DefaultValue("30")] public int density = 30;
    [SerializeField] public Vector2 XOffsetRangeUnitCube = Vector2.zero;
    [SerializeField] public Vector2 YOffsetRangeUnitCube = Vector2.zero;

    [Header("PoissonDisc Sampling")]
    [SerializeField] public PoissonSamplingClass poissonSamplingClasses = new PoissonSamplingClass();

    [Header("Selection")]
    [SerializeField] public Vector2 tiltRange = new Vector2(0, 180);
    [SerializeField][Range(0, 1)] public float minHeightPercent = 0f;
    [SerializeField][Range(0, 1)] public float maxHeightPercent = 1f;

    [Header("Prop Transform")]
    [SerializeField] public bool AllignToGroundNormal;
    [SerializeField] public Vector3 RotationOffsetMin = new Vector3(0f, -180f, 0f);
    [SerializeField] public Vector3 RotationOffsetMax = new Vector3(0f, 180f, 0f);
    [SerializeField] public bool UseUniformSize = true;
    [SerializeField] public float UniformScaleOffsetMultMin = 1f;
    [SerializeField] public float UniformScaleOffsetMultMax = 1f;
    [SerializeField] public Vector3 ScaleOffsetMultMin = Vector3.one;
    [SerializeField] public Vector3 ScaleOffsetMultMax = Vector3.one;
    [SerializeField] public Vector3 Offset = Vector3.zero;

    [Header("Prop Meshes")]
    [SerializeField] public List<PropMesh> propMeshes = new List<PropMesh>();

    [Header("Noise")]
    [SerializeField] public bool useNoise;
    [SerializeField] public List<NoiseLayerSettings> propsNoise;
    [SerializeField] public float minNoiseValue;




    private void OnValidate()
    {
        for(int i = 0; i < propMeshes.Count; i++)
        {
            PropMesh propMesh = propMeshes[i];
            if (propMesh.gameObject != null)
            {
                propMesh.mesh = propMesh.gameObject.GetComponent<MeshFilter>().sharedMesh;
                propMesh.material = propMesh.gameObject.GetComponent<MeshRenderer>().sharedMaterial;
            }
            else
            {
                propMesh.mesh = null;
                propMesh.material = null;
            }
            propMeshes[i] = propMesh;
        }
    }

    public int GetRandomPropMeshIndex(float biomePercent)
    {
        int biomeIndex = Mathf.RoundToInt(biomePercent);

        if (propMeshes.Count == 0) return -1;
        if (propMeshes.Count == 1) return biomeIndex == propMeshes[0].biomeID ? 0 : -1;

        float totalProbability = 0f;
        List<int> possibleMesh = new List<int>();

        for (int i = 0; i < propMeshes.Count; i++)
        {
            if (propMeshes[i].biomeID != biomeIndex) continue;

            possibleMesh.Add(i);
            totalProbability += propMeshes[i].probabiltyIfMultiplePropsAvailable;
        }

        if(possibleMesh.Count > 1)
        {
            float random = Random.Range(0f, totalProbability);
            totalProbability = 0f;
            for(int i = 0; i < possibleMesh.Count; i++)
            {
                totalProbability += propMeshes[possibleMesh[i]].probabiltyIfMultiplePropsAvailable;
                if(totalProbability >= random)
                {
                    return possibleMesh[i];
                }
            }
        }
        else if(possibleMesh.Count == 1)
        {
            return possibleMesh[0];
        }

        return -1;
    }

    public PropMesh GetPropMesh(int index)
    {
        if(index >= propMeshes.Count) return null;

        return propMeshes[index];
    }

    public int GetNumberOfMeshes()
    {
        return propMeshes.Count;
    }
}
