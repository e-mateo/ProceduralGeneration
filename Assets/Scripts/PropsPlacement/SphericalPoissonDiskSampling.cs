using System.Collections.Generic;
using UnityEngine;

public class SphericalPoissonDiskSampling : MonoBehaviour
{
    const int MAX_SAMPLES_BEFORE_REJECTION = 30;

    public struct Grid
    {
        public int[,,][] grid;
        public float inv_minDistance;

        public Grid(int gridSize, float inv_minDistance)
        {
            this.inv_minDistance = inv_minDistance;
            this.grid = new int[gridSize, gridSize, gridSize][];
            for (int x = 0; x < grid.GetLength(0); x++)
            {
                for (int y = 0; y < grid.GetLength(1); y++)
                {
                    for (int z = 0; z < grid.GetLength(2); z++)
                    {
                        grid[x, y, z] = new int[MAX_POINT_PER_CELL];
                        grid[x, y, z][0] = 1;
                    }
                }
            }
        }

        public void SetNewPointInGrid(int pointCount, Vector3 gridCell)
        {
            int numberOfPointInCell = grid[(int)gridCell.x, (int)gridCell.y, (int)gridCell.z][0];
            grid[(int)gridCell.x, (int)gridCell.y, (int)gridCell.z][numberOfPointInCell] = pointCount;
            grid[(int)gridCell.x, (int)gridCell.y, (int)gridCell.z][0]++;
        }

        public bool CanSetPointInCell(Vector3 gridCell)
        {
            return grid[(int)gridCell.x, (int)gridCell.y, (int)gridCell.z][0] < MAX_POINT_PER_CELL;
        }
    }

    const float HALF_PI = Mathf.PI/2f;
    const int MAX_POINT_PER_CELL = 100;

    static public List<Vector3> MultiClassSphericalBridsonPoissonDiscSampling(List<PoissonSamplingClass> classes, float sphereRadius, List<int> classIDs = null)
    {
        List<Grid> grids = new List<Grid>();
        List<Vector3> points = new List<Vector3>();

        for (int i = 0; i < classes.Count; i++)
        {
            points = SphericalBridsonPoissonDiscSampling(classes, sphereRadius, points, grids);

            if(classIDs != null) 
            {
                classIDs.Add(points.Count);
            }
        }

        return points;
    }

    static float SelectGridSize(List<PoissonSamplingClass> classes, int classID)
    {
        float maxSize = 0f;
        for(int i = 0; i < classes.Count; i++)
        {
            if(classID == i)
            {
                maxSize = Mathf.Max(maxSize, classes[i].minDistSameClass);
            }
            else
            {
                maxSize = Mathf.Max(maxSize, classes[i].minDistOtherClass);
            }
        }

        return maxSize;
    }


    static public List<Vector3> SphericalBridsonPoissonDiscSampling(List<PoissonSamplingClass> classes, float sphereRadius, List<Vector3> setPoints, List<Grid> grids)
    {
        float inv_sphereRadius = 1.0f / sphereRadius;
        float minRadiusBetweenPoints = SelectGridSize(classes, grids.Count) * inv_sphereRadius;
        float inv_radius = 1.0f / minRadiusBetweenPoints;

        grids.Add(new Grid(Mathf.CeilToInt(2f * inv_radius), inv_radius));

        List<Vector3> points = setPoints;
        List<Vector3> spawnPoints = new List<Vector3>() { Random.onUnitSphere };
        while (spawnPoints.Count > 0)
        {
            int pointIndex = Random.Range(0, spawnPoints.Count);
            Vector3 spawnPoint = spawnPoints[pointIndex];

            bool foundValidSample = false;
            for (int i = 0; i < MAX_SAMPLES_BEFORE_REJECTION; i++)
            {
                //Find sample point around the spawned point
                Vector3 rotationAxis = Vector3.Cross(spawnPoint, Random.onUnitSphere);
                float rotationAngle = Random.Range(minRadiusBetweenPoints, 2f * minRadiusBetweenPoints);
                Vector3 samplePoint = Quaternion.AngleAxis(Mathf.Rad2Deg * rotationAngle, rotationAxis) * spawnPoint;

                if (IsPointValidOnSphereWithGrid(samplePoint, points, grids, classes, inv_sphereRadius))
                {
                    Vector3 gridCell = (samplePoint + Vector3.one) * inv_radius;
                    if (grids[grids.Count - 1].CanSetPointInCell(gridCell))
                    {
                        points.Add(samplePoint);
                        spawnPoints.Add(samplePoint);
                        grids[grids.Count - 1].SetNewPointInGrid(points.Count, gridCell);
                        foundValidSample = true;
                        break;
                    }
                }
            }

            if (!foundValidSample)
            {
                spawnPoints.RemoveAt(pointIndex);
            }
        }

        return points;
    }

    static private bool IsPointValidOnSphereWithGrid(Vector3 p, List<Vector3> points, List<Grid> grids, List<PoissonSamplingClass> classes, float inv_sphereRadius)
    {

        for(int gridId = 0; gridId < grids.Count; gridId++)
        {
            Vector3 gridCell = (p + Vector3.one) * grids[gridId].inv_minDistance;

            int startX = Mathf.Clamp((int)gridCell.x - 1, 0, grids[gridId].grid.GetLength(0) - 1);
            int endX = Mathf.Clamp((int)gridCell.x + 1, 0, grids[gridId].grid.GetLength(0) - 1);
            int startY = Mathf.Clamp((int)gridCell.y - 1, 0, grids[gridId].grid.GetLength(1) - 1);
            int endY = Mathf.Clamp((int)gridCell.y + 1, 0, grids[gridId].grid.GetLength(1) - 1);
            int startZ = Mathf.Clamp((int)gridCell.z - 1, 0, grids[gridId].grid.GetLength(2) - 1);
            int endZ = Mathf.Clamp((int)gridCell.z + 1, 0, grids[gridId].grid.GetLength(2) - 1);

            for (int x = startX; x <= endX; x++)
            {
                for (int y = startY; y <= endY; y++)
                {
                    for (int z = startZ; z <= endZ; z++)
                    {
                        int[] pointIndices = grids[gridId].grid[x, y, z];
                        for (int i = 1; i < pointIndices.Length; i++)
                        {
                            if (pointIndices[i] != 0)
                            {
                                float minRadius = gridId == grids.Count - 1 ? classes[gridId].minDistSameClass : Mathf.Max(classes[gridId].minDistOtherClass, classes[grids.Count - 1].minDistOtherClass);
                                minRadius *= inv_sphereRadius;

                                float distance = GeodesicDistance(p, points[pointIndices[i] - 1]);
                                if (distance < minRadius)
                                {
                                    return false;
                                }
                            }
                            else
                            {
                                break;
                            }
                        }
                    }
                }
            }
        }



        return true;
    }

    static float GeodesicDistance(Vector3 p0, Vector3 p1)
    {
        float cos = Vector3.Dot(p0,p1);
        return Mathf.Acos(Mathf.Clamp(cos, -1f, 1f));
    }


    #region VisualDebug
    public float sphereRadius = 1;
    public List<PoissonSamplingClass> samplingClasses;
    public float debugSphereRadius = 0.1f;
    public bool updateOnValide = true;

    private List<Vector3> points;
    private List<int> colorsId = new List<int>();
    private List<UnityEngine.Color> colors = new List<UnityEngine.Color>();

    void OnValidate()
    {
        if (updateOnValide)
        {
            colorsId.Clear();
            points = MultiClassSphericalBridsonPoissonDiscSampling(samplingClasses, sphereRadius, colorsId);

            colors.Clear();
            for (int i = 0; i < colorsId.Count; i++)
            {
                colors.Add(Random.ColorHSV());
            }
        }
    }

    void OnDrawGizmos()
    {
        int colorID = 0;
        Gizmos.DrawWireSphere(transform.position, sphereRadius);
        if (points != null && colors != null)
        {
            for(int i = 0; i < points.Count; i++)
            {
                if(colorID < colorsId.Count && i == colorsId[colorID])
                {
                    Gizmos.color = colors[colorID];
                    colorID++;
                }

                Gizmos.DrawSphere((points[i] * sphereRadius) + transform.position, Mathf.Min(samplingClasses[colorID].minDistOtherClass, samplingClasses[colorID].minDistSameClass) * 0.75f);
            }
        }
    }
    #endregion

}
