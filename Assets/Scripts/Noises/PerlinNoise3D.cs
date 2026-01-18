using UnityEngine;

public class PerlinNoise3D : Noise3D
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
        for(int i = 0; a.Length > i; i++)
        {
            result += (float)a[i] * b[i];
        }
        return result;
    }

    private float Fade(float x)
    {
        return (6f * Mathf.Pow(x,5)) - (15f * Mathf.Pow(x,4)) + (10f * Mathf.Pow(x,3));
    }

    public override float Evaluate(Vector3 point, NoiseLayerSettings settings)
    {
        float floor_x = Mathf.Floor(point.x);
        float floor_y = Mathf.Floor(point.y);
        float floor_z = Mathf.Floor(point.z);

        float u = point.x - floor_x;
        float v = point.y - floor_y;
        float w = point.z - floor_z;

        int X = (int)floor_x & 255;
        int Y = (int)floor_y & 255;
        int Z = (int)floor_z & 255;

        // gradXYZ => if X = 0 then we use X, if X = 1 then we use X+1. Same for Y and Z. Example grad010 => X,Y+1,Z
        // It is used to index the gradients array
        int grad000 = permutation[X + permutation[Y + permutation[Z]]] % 12;  
        int grad001 = permutation[X + permutation[Y + permutation[Z + 1]]] % 12; 
        int grad010 = permutation[X + permutation[Y + 1 + permutation[Z]]] % 12; 
        int grad011 = permutation[X + permutation[Y + 1 + permutation[Z + 1]]] % 12; 
        int grad100 = permutation[X + 1 + permutation[Y + permutation[Z]]] % 12; 
        int grad101 = permutation[X + 1 + permutation[Y + permutation[Z + 1]]] % 12; 
        int grad110 = permutation[X + 1 + permutation[Y + 1 + permutation[Z]]] % 12; 
        int grad111 = permutation[X + 1 + permutation[Y + 1 + permutation[Z + 1]]] % 12;

        // noiseUVW => if U = 0 then we use u, if U = 1 then we use  u-1. Same for v and w. Example noise010 => u,v-1,w
        float noise000 = dot(new int[] { gradients[grad000, 0], gradients[grad000, 1], gradients[grad000, 2] }, new float[] { u, v, w});
        float noise001 = dot(new int[] { gradients[grad001, 0], gradients[grad001, 1], gradients[grad001, 2] }, new float[] { u, v, w - 1 });
        float noise010 = dot(new int[] { gradients[grad010, 0], gradients[grad010, 1], gradients[grad010, 2] }, new float[] { u, v - 1, w });
        float noise011 = dot(new int[] { gradients[grad011, 0], gradients[grad011, 1], gradients[grad011, 2] }, new float[] { u, v - 1, w - 1 });
        float noise100 = dot(new int[] { gradients[grad100, 0], gradients[grad100, 1], gradients[grad100, 2] }, new float[] { u - 1, v, w });
        float noise101 = dot(new int[] { gradients[grad101, 0], gradients[grad101, 1], gradients[grad101, 2] }, new float[] { u - 1, v, w - 1 });
        float noise110 = dot(new int[] { gradients[grad110, 0], gradients[grad110, 1], gradients[grad110, 2] }, new float[] { u - 1, v - 1, w });
        float noise111 = dot(new int[] { gradients[grad111, 0], gradients[grad111, 1], gradients[grad111, 2] }, new float[] { u - 1, v - 1, w - 1 });

        u = Fade(u);
        v = Fade(v);
        w = Fade(w);

        float lerp_x00 = Mathf.Lerp(noise000, noise100, u);
        float lerp_x01 = Mathf.Lerp(noise001, noise101, u); 
        float lerp_x10 = Mathf.Lerp(noise010, noise110, u); 
        float lerp_x11 = Mathf.Lerp(noise011, noise111, u);

        float lerp_xy0 = Mathf.Lerp(lerp_x00, lerp_x10, v);
        float lerp_xy1 = Mathf.Lerp(lerp_x01, lerp_x11, v);

        float lerp_xyz = Mathf.Lerp(lerp_xy0, lerp_xy1, w);

        return lerp_xyz;
    }
}
