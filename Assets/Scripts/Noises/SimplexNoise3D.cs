using UnityEngine;

public class SimplexNoise3D : Noise3D
{
    int[] permutation = { 151, 160, 137,  91,  90,  15, 131,  13, 201,  95,  96,  53, 194, 233,   7, 225,
                      140,  36, 103,  30,  69, 142,   8,  99,  37, 240,  21,  10,  23, 190,   6, 148,
                      247, 120, 234,  75,   0,  26, 197,  62,  94, 252, 219, 203, 117,  35,  11,  32,
                       57, 177,  33,  88, 237, 149,  56,  87, 174,  20, 125, 136, 171, 168,  68, 175,
                       74, 165,  71, 134, 139,  48,  27, 166,  77, 146, 158, 231,  83, 111, 229, 122,
                       60, 211, 133, 230, 220, 105,  92,  41,  55,  46, 245,  40, 244, 102, 143,  54,
                       65,  25,  63, 161,   1, 216,  80,  73, 209,  76, 132, 187, 208,  89,  18, 169,
                      200, 196, 135, 130, 116, 188, 159,  86, 164, 100, 109, 198, 173, 186,   3,  64,
                       52, 217, 226, 250, 124, 123,   5, 202,  38, 147, 118, 126, 255,  82,  85, 212,
                      207, 206,  59, 227,  47,  16,  58,  17, 182, 189,  28,  42, 223, 183, 170, 213,
                      119, 248, 152,   2,  44, 154, 163,  70, 221, 153, 101, 155, 167,  43, 172,   9,
                      129,  22,  39, 253,  19,  98, 108, 110,  79, 113, 224, 232, 178, 185, 112, 104,
                      218, 246,  97, 228, 251,  34, 242, 193, 238, 210, 144,  12, 191, 179, 162, 241,
                       81,  51, 145, 235, 249,  14, 239, 107,  49, 192, 214,  31, 181, 199, 106, 157,
                      184,  84, 204, 176, 115, 121,  50,  45, 127,   4, 150, 254, 138, 236, 205,  93,
                      222, 114,  67,  29,  24,  72, 243, 141, 128, 195,  78,  66, 215,  61, 156, 180,


                        151, 160, 137,  91,  90,  15, 131,  13, 201,  95,  96,  53, 194, 233,   7, 225,
                      140,  36, 103,  30,  69, 142,   8,  99,  37, 240,  21,  10,  23, 190,   6, 148,
                      247, 120, 234,  75,   0,  26, 197,  62,  94, 252, 219, 203, 117,  35,  11,  32,
                       57, 177,  33,  88, 237, 149,  56,  87, 174,  20, 125, 136, 171, 168,  68, 175,
                       74, 165,  71, 134, 139,  48,  27, 166,  77, 146, 158, 231,  83, 111, 229, 122,
                       60, 211, 133, 230, 220, 105,  92,  41,  55,  46, 245,  40, 244, 102, 143,  54,
                       65,  25,  63, 161,   1, 216,  80,  73, 209,  76, 132, 187, 208,  89,  18, 169,
                      200, 196, 135, 130, 116, 188, 159,  86, 164, 100, 109, 198, 173, 186,   3,  64,
                       52, 217, 226, 250, 124, 123,   5, 202,  38, 147, 118, 126, 255,  82,  85, 212,
                      207, 206,  59, 227,  47,  16,  58,  17, 182, 189,  28,  42, 223, 183, 170, 213,
                      119, 248, 152,   2,  44, 154, 163,  70, 221, 153, 101, 155, 167,  43, 172,   9,
                      129,  22,  39, 253,  19,  98, 108, 110,  79, 113, 224, 232, 178, 185, 112, 104,
                      218, 246,  97, 228, 251,  34, 242, 193, 238, 210, 144,  12, 191, 179, 162, 241,
                       81,  51, 145, 235, 249,  14, 239, 107,  49, 192, 214,  31, 181, 199, 106, 157,
                      184,  84, 204, 176, 115, 121,  50,  45, 127,   4, 150, 254, 138, 236, 205,  93,
                      222, 114,  67,  29,  24,  72, 243, 141, 128, 195,  78,  66, 215,  61, 156, 180};


    int[,] gradients = {{1,1,0},{-1,1,0},{1,-1,0},{-1,-1,0},
                        {1,0,1},{-1,0,1},{1,0,-1},{-1,0,-1},
                        {0,1,1},{0,-1,1},{0,1,-1},{0,-1,-1}};

    private float dot(int[] a, float[] b)
    {
        float result = 0;
        for (int i = 0; a.Length > i; i++)
        {
            result += (float)a[i] * b[i];
        }
        return result;
    }

    public override float Evaluate(Vector3 point, NoiseLayerSettings settings)
    {
        // Simplex noise works with a tetrahedron (3D Triangle)
        // n0,n1... represents noise contributions for each corner of this tetrahedron (4 corners)
        float n0, n1, n2, n3;

        float skewFactor = 1.0f / 3.0f;
        float unskewFactor = 1.0f / 6.0f;

        float pointSkew = (point.x + point.y + point.z) * skewFactor;
        int floor_x = Mathf.FloorToInt(point.x + pointSkew);
        int floor_y = Mathf.FloorToInt(point.y + pointSkew);
        int floor_z = Mathf.FloorToInt(point.z + pointSkew);

        // Compute coordinates of the first corner of the tetrahedron
        float unskewPoint = (floor_x + floor_y + floor_z) * unskewFactor;
        float x0 = point.x - (floor_x - unskewPoint);
        float y0 = point.y - (floor_y - unskewPoint);
        float z0 = point.z - (floor_z - unskewPoint);

        // Compute corner offsets
        // Firstly find offset order for second, third and fourth corners of the tetrahedron
        // Example: the order is X-Z-Y than secondCornerOffset = {X,0,0}, third = {X,0,Z}, forth = {X,Y,Z} with X,Y,Z = 1
        // The order is found by ordering x0,y0,z0
        int[] secondCornerOffset;
        int[] thirdCornerOffset;
        int[] fourthCornerOffset = new int[3] { 1, 1, 1 }; //fourthCornerOffset is always { 1, 1, 1}
        if (x0 >= y0)
        {
            if(y0 >= z0)
            {
                secondCornerOffset = new int[3] { 1, 0, 0}; // X-Y-Z
                thirdCornerOffset = new int[3] { 1, 1, 0 };
                
            }
            else if(z0 >= x0)
            {
                secondCornerOffset = new int[3] { 0, 0, 1 }; // Z-X-Y
                thirdCornerOffset = new int[3] { 1, 0, 1 };
            }
            else
            {
                secondCornerOffset = new int[3] { 1, 0, 0 }; // X-Z-Y
                thirdCornerOffset = new int[3] { 1, 0, 1 };
            }
        }
        else
        {
            if (x0 >= z0)
            {
                secondCornerOffset = new int[3] { 0, 1, 0 }; // Y-X-Z
                thirdCornerOffset = new int[3] { 1, 1, 0 };
            }
            else if (z0 >= y0)
            {
                secondCornerOffset = new int[3] { 0, 0, 1 }; // Z-Y-X
                thirdCornerOffset = new int[3] { 0, 1, 1 };
            }
            else
            {
                secondCornerOffset = new int[3] { 0, 1, 0 }; // Y-Z-X
                thirdCornerOffset = new int[3] { 0, 1, 1 };
            }
        }

        // Compute coordinates of second, third and fourth corners
        float x1 = x0 - secondCornerOffset[0] + unskewFactor;
        float y1 = y0 - secondCornerOffset[1] + unskewFactor;
        float z1 = z0 - secondCornerOffset[2] + unskewFactor;

        float x2 = x0 - thirdCornerOffset[0] + 2.0f * unskewFactor;
        float y2 = y0 - thirdCornerOffset[1] + 2.0f * unskewFactor;
        float z2 = z0 - thirdCornerOffset[2] + 2.0f * unskewFactor;

        float x3 = x0 - fourthCornerOffset[0] + 3.0f * unskewFactor;
        float y3 = y0 - fourthCornerOffset[1] + 3.0f * unskewFactor;
        float z3 = z0 - fourthCornerOffset[2] + 3.0f * unskewFactor;

        //Find gradient for each corner
        floor_x = floor_x & 255;
        floor_y = floor_y & 255;
        floor_z = floor_z & 255;
        int grad0 = permutation[floor_x + permutation[floor_y + permutation[floor_z]]] % 12; 
        int grad1 = permutation[floor_x + secondCornerOffset[0] + permutation[floor_y + secondCornerOffset[1] + permutation[floor_z + secondCornerOffset[2]]]] % 12;
        int grad2 = permutation[floor_x + thirdCornerOffset[0] + permutation[floor_y + thirdCornerOffset[1] + permutation[floor_z + thirdCornerOffset[2]]]] % 12;
        int grad3 = permutation[floor_x + fourthCornerOffset[0] + permutation[floor_y + fourthCornerOffset[1] + permutation[floor_z + fourthCornerOffset[2]]]] % 12;

        //Compute noise contribution for each corner and compute the final noise
        n0 = ComputeNoiseContributions(grad0, x0, y0, z0);
        n1 = ComputeNoiseContributions(grad1, x1, y1, z1);
        n2 = ComputeNoiseContributions(grad2, x2, y2, z2);
        n3 = ComputeNoiseContributions(grad3, x3, y3, z3);

        return 32.0f * (n0 + n1 + n2 + n3); //[-1,1]
    }

    private float ComputeNoiseContributions(int grad, float x, float y, float z)
    {
        float noise = 0.5f - x*x - y*y - z*z;
        if(noise < 0f)
        {
            return 0f;
        }

        noise *= noise;
        return noise * noise * dot(new int[3] { gradients[grad, 0], gradients[grad, 1], gradients[grad, 2] }, new float[3] { x, y, z });
    }
}
