using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Noise3D;
using static ProceduralPropsPlacement;
using static PropsGenSettings;
using Random = UnityEngine.Random;

[System.Serializable]
public class MatrixHolder
{
    public List<Matrix4x4> matrix = new List<Matrix4x4>();
}

[System.Serializable]
public class PointDataContainer
{
    public List<PointData> pointsData = new List<PointData>();
    public List<MatrixHolder> matricesISM = new List<MatrixHolder>();
}

[Serializable]
[ExecuteInEditMode]
public class ProceduralPropsPlacement : MonoBehaviour
{
    [SerializeField] private PlanetGenerator planet;
    [SerializeField] public GenType genType;
    [SerializeField] public List<PropsGenSettings> propsGenSettings = new List<PropsGenSettings>();

    [SerializeField] [HideInInspector] private List<PointDataContainer> pointsDataContainers = new List<PointDataContainer>();
    private PointDataContainer currentPointData;

    const string PLANET_LAYER_NAME = "Planet";

    private List<int> poissonClassIDs = new List<int>();

    public enum GenType { RandomGrid, PoissonDisc };


    public void Update()
    {
        DrawInstancedMeshes();
    }

    private void DrawInstancedMeshes()
    {
        if (!planet.IsVisible()) return;

        for (int i = 0; i < pointsDataContainers.Count; i++)
        {
            if (pointsDataContainers[i].matricesISM.Count == 0) return;

            for (int j = 0; j < propsGenSettings[i].GetNumberOfMeshes(); j++)
            {
                PropMesh propMesh = propsGenSettings[i].GetPropMesh(j);
                if(propMesh != null)
                {
                    Graphics.DrawMeshInstanced(propMesh.mesh, 0, propMesh.material, pointsDataContainers[i].matricesISM[j].matrix.ToArray(), pointsDataContainers[i].matricesISM[j].matrix.Count, null, propMesh.castShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off, true, 0);
                }
            }
        }
    }

#if UNITY_EDITOR
    public void ClearProps()
    {
        pointsDataContainers.Clear();
    }

    public void SamplePoints()
    {
        pointsDataContainers.Clear();
        poissonClassIDs = new List<int>();
        NoiseComputation.Init();
        List<PoissonSamplingClass> poissonSamplingClass = new List<PoissonSamplingClass>();

        foreach (var propGenSetting in propsGenSettings)
        {
            currentPointData = new PointDataContainer();

            if(genType == GenType.RandomGrid)
            {
                List<Vector3> pointsOnUnitSphere = RandomSphereGridSampling.RandomGridSampling(propGenSetting);
                ProjectAndValidatePoints(pointsOnUnitSphere, propGenSetting);
                pointsDataContainers.Add(currentPointData);
            }
            else
            {
                poissonSamplingClass.Add(propGenSetting.poissonSamplingClasses);
            }


        }

        if(genType == GenType.PoissonDisc)
        {
            List<Vector3> pointsOnUnitSphere = SphericalPoissonDiskSampling.MultiClassSphericalBridsonPoissonDiscSampling(poissonSamplingClass, planet.PlanetSettings.radius, poissonClassIDs);
            for(int i = 0; i < propsGenSettings.Count; i++)
            {
                currentPointData = new PointDataContainer();
                int IDEndPointsThisClass = poissonClassIDs[i];
                int IDEndPointsPreviousClass = i > 0 ? poissonClassIDs[i - 1] : 0;
                ProjectAndValidatePoints(pointsOnUnitSphere.GetRange(IDEndPointsPreviousClass, IDEndPointsThisClass - IDEndPointsPreviousClass), propsGenSettings[i], i);
                pointsDataContainers.Add(currentPointData);

            }
        }

        ComputeISMMatrices();
    }

    public void ProjectAndValidatePoints(List<Vector3> pointsOnUnitSphere, PropsGenSettings propsGenSetting, int poissonClassID = -1)
    {
        for(int i = 0; i < pointsOnUnitSphere.Count; i++)
        {
            Vector3 worldPoint = pointsOnUnitSphere[i] * (planet.PlanetSettings.radius + planet.MinMaxHeightScaled.y + 0.5f) + planet.transform.position;
            PointData pointData = ProjectOnPlanet(worldPoint, propsGenSetting);
            if (IsPointValid(pointData, pointsOnUnitSphere[i], propsGenSetting))
            {
                currentPointData.pointsData.Add(TransformPoint(pointData, propsGenSetting, poissonClassID));
            }
        }
    }

    public Vector3 SetPointOnUnitGrid(int x, int y, PropsGenSettings propsGenSetting)
    {
        // Uniform Grid
        Vector2 percent = new Vector2(x, y) / (propsGenSetting.density - 1);

        //Randomly offset point on grid
        percent.x += UnityEngine.Random.Range(propsGenSetting.XOffsetRangeUnitCube.x, propsGenSetting.XOffsetRangeUnitCube.y);
        percent.y += UnityEngine.Random.Range(propsGenSetting.YOffsetRangeUnitCube.x, propsGenSetting.YOffsetRangeUnitCube.y);

        return percent;
    }


    public PointData ProjectOnPlanet(Vector3 point, PropsGenSettings propsGenSetting)
    {
        if(Physics.Raycast(point, planet.transform.position - point, out RaycastHit hit, planet.PlanetSettings.radius + planet.MinMaxHeightScaled.y + 0.5f))
        {
            return new PointData(hit.point, Quaternion.FromToRotation(Vector3.up, propsGenSetting.AllignToGroundNormal ? hit.normal : (point - planet.transform.position).normalized), Vector3.one, hit.normal, hit.textureCoord.x);
        }

        return new PointData(point, Quaternion.identity, Vector3.one, Vector3.one, 0f);
    }

    public bool IsPointValid(PointData pointData, Vector3 unitPoint, PropsGenSettings propsGenSetting)
    {
        //Check tilt
        Vector3 worldUp = (pointData.position - planet.transform.position).normalized;
        float tilt = Vector3.Angle(worldUp, pointData.groundNormal);
        if(tilt < propsGenSetting.tiltRange.x || tilt > propsGenSetting.tiltRange.y)
        {
            return false;
        }

        //Check Height
        float height = (pointData.position - planet.transform.position).magnitude;
        float heightPercent = Mathf.Clamp01(Mathf.InverseLerp(planet.MinMaxHeightScaled.x, planet.MinMaxHeightScaled.y, height));
        if(heightPercent < propsGenSetting.minHeightPercent ||  heightPercent > propsGenSetting.maxHeightPercent)
        {
            return false;
        }

        //Check Noise
        if (propsGenSetting.useNoise && NoiseComputation.ComputeTotalNoise(unitPoint, propsGenSetting.propsNoise) < propsGenSetting.minNoiseValue)
        {
            return false;
        }

        return true;
    }

    PointData TransformPoint(PointData pointData, PropsGenSettings propsGenSetting, int poissonClassID)
    {
        pointData.rotation = Quaternion.AngleAxis(Random.Range(propsGenSetting.RotationOffsetMin.y, propsGenSetting.RotationOffsetMax.y), pointData.rotation * Vector3.up) * pointData.rotation;
        pointData.rotation = Quaternion.AngleAxis(Random.Range(propsGenSetting.RotationOffsetMin.x, propsGenSetting.RotationOffsetMax.x), pointData.rotation * Vector3.right) * pointData.rotation;
        pointData.rotation = Quaternion.AngleAxis(Random.Range(propsGenSetting.RotationOffsetMin.z, propsGenSetting.RotationOffsetMax.z), pointData.rotation * Vector3.forward) * pointData.rotation;

        if (propsGenSetting.UseUniformSize)
        {
            pointData.scale *= Random.Range(propsGenSetting.UniformScaleOffsetMultMin, propsGenSetting.UniformScaleOffsetMultMax);
        }
        else
        {
            pointData.scale = new Vector3(
                pointData.scale.x * Random.Range(propsGenSetting.ScaleOffsetMultMin.x, propsGenSetting.ScaleOffsetMultMax.x),
                pointData.scale.y * Random.Range(propsGenSetting.ScaleOffsetMultMin.y, propsGenSetting.ScaleOffsetMultMax.y),
                pointData.scale.z * Random.Range(propsGenSetting.ScaleOffsetMultMin.z, propsGenSetting.ScaleOffsetMultMax.z));
        }


        pointData.position += (pointData.rotation * Vector3.right * propsGenSetting.Offset.x) +
             (pointData.rotation * Vector3.up * propsGenSetting.Offset.y) +
             (pointData.rotation * Vector3.forward * propsGenSetting.Offset.z);

        pointData.poissonClassID = poissonClassID;

        pointData.meshIndex = propsGenSetting.GetRandomPropMeshIndex(pointData.biomePercent);

        return pointData;
    }


    private void ComputeISMMatrices()
    {
        for (int i = 0; i < pointsDataContainers.Count; i++)
        {
            List<PointData> pointData = pointsDataContainers[i].pointsData;
            for (int j = 0; j < propsGenSettings[i].GetNumberOfMeshes(); j++)
            {
                pointsDataContainers[i].matricesISM.Add(new MatrixHolder());
            }

            for (int j = 0; j < pointData.Count; j++)
            {
                if (pointData[j].meshIndex == -1) continue;
                pointsDataContainers[i].matricesISM[pointData[j].meshIndex].matrix.Add(Matrix4x4.TRS(pointData[j].position, pointData[j].rotation, pointData[j].scale));
            }
        }
    }
#endif

    [Serializable]
    public struct PointData
    {
        public PointData(Vector3 position, Quaternion rotation, Vector3 scale, Vector3 groundNormal, float biomePercent)
        {
            this.position = position;
            this.rotation = rotation;
            this.scale = scale;
            this.meshIndex = 0;
            this.biomePercent = biomePercent;
            this.groundNormal = groundNormal;
            this.poissonClassID = -1;
        }

        
        [SerializeField] public Vector3 position;
        [SerializeField] public Quaternion rotation;
        [SerializeField] public Vector3 scale;
        [SerializeField] public int meshIndex;
        [SerializeField] public float biomePercent;
        [SerializeField] public Vector3 groundNormal;
        [SerializeField] public int poissonClassID;
    }

}

#if UNITY_EDITOR

[CustomEditor(typeof(ProceduralPropsPlacement)), CanEditMultipleObjects]
class ProceduralPropsPlacementEditor : Editor
{
    ProceduralPropsPlacement propsPlacement;

    private void Awake()
    {
        if(propsPlacement == null)
        {
            propsPlacement = (ProceduralPropsPlacement)target;
        }
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        if (GUILayout.Button("Generate Props"))
        {
            propsPlacement.SamplePoints();
            EditorUtility.SetDirty(propsPlacement);
        }

        if (GUILayout.Button("Remove Props"))
        {
            propsPlacement.ClearProps();
        }

        foreach (PropsGenSettings settings in propsPlacement.propsGenSettings)
        {
            DisplayScriptableObject(settings);
        }
    }

    public void DisplayScriptableObject(UnityEngine.Object scriptable)
    {
        using (var check = new EditorGUI.ChangeCheckScope())
        {
            EditorGUILayout.InspectorTitlebar(true, scriptable);
            Editor editor = CreateEditor(scriptable);
            editor.OnInspectorGUI();
        }
    }
};
#endif