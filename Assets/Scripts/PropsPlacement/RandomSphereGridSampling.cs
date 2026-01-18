using UnityEngine;
using System.Collections.Generic;
using static ProceduralPropsPlacement;

public class RandomSphereGridSampling : MonoBehaviour
{
    static public List<Vector3> RandomGridSampling(PropsGenSettings propsGenSetting)
    {
        List<Vector3> points = new List<Vector3>();
        SampleFace(points, Vector3.up, 0, propsGenSetting);
        SampleFace(points, Vector3.down, 1, propsGenSetting);
        SampleFace(points, Vector3.left, 2, propsGenSetting);
        SampleFace(points, Vector3.right, 3, propsGenSetting);
        SampleFace(points, Vector3.forward, 4, propsGenSetting);
        SampleFace(points, Vector3.back, 5, propsGenSetting);
        return points; 
    }

    static public void SampleFace(List<Vector3> points, Vector3 dir, int faceId, PropsGenSettings propsGenSetting)
    {
        Vector3 axisA = new(dir.y, dir.z, dir.x);
        Vector3 axisB = Vector3.Cross(dir, axisA);
        int startId = propsGenSetting.density * propsGenSetting.density * faceId;

        for (int y = 0; y < propsGenSetting.density; ++y)
        {
            for (int x = 0; x < propsGenSetting.density; ++x)
            {
                int i = (x + y * propsGenSetting.density) + startId;

                Vector3 pointOnUnitGrid = SetPointOnUnitGrid(x, y, propsGenSetting);
                Vector3 pointOnUnitCube = dir + (pointOnUnitGrid.x - 0.5f) * 2.0f * axisA + (pointOnUnitGrid.y - 0.5f) * 2.0f * axisB;
                Vector3 pointOnPlanetSphere = pointOnUnitCube.normalized;
                points.Add(pointOnPlanetSphere);
            }
        }
    }

    static public Vector3 SetPointOnUnitGrid(int x, int y, PropsGenSettings propsGenSetting)
    {
        // Uniform Grid
        Vector2 percent = new Vector2(x, y) / (propsGenSetting.density - 1);

        //Randomly offset point on grid
        percent.x += UnityEngine.Random.Range(propsGenSetting.XOffsetRangeUnitCube.x, propsGenSetting.XOffsetRangeUnitCube.y);
        percent.y += UnityEngine.Random.Range(propsGenSetting.YOffsetRangeUnitCube.x, propsGenSetting.YOffsetRangeUnitCube.y);

        return percent;
    }
}
