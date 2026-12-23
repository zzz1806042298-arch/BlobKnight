using System.Collections.Generic;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Procedurally generates the sculpted 3D meshes and crisp SDF textures for our cute butter-yellow hero
    /// (smooth C2 Catmull-Rom pear body with cream oval belly + smile, seamless yellow-to-brown gradient arms and 3-toed feet).
    /// </summary>
    public static class BlobHeroMeshBuilder
    {
        // Control points (v, rx, rz, zOffset) traced from the uploaded front/side turnaround reference
        private static readonly Vector4[] BodyProfilePoints =
        {
            new Vector4(0.00f, 0.002f, 0.002f, 0.02f),
            new Vector4(0.05f, 0.210f, 0.195f, 0.03f),
            new Vector4(0.14f, 0.355f, 0.335f, 0.055f),
            new Vector4(0.26f, 0.435f, 0.405f, 0.095f),
            new Vector4(0.39f, 0.425f, 0.395f, 0.105f),
            new Vector4(0.53f, 0.355f, 0.325f, 0.068f),
            new Vector4(0.67f, 0.270f, 0.245f, 0.032f),
            new Vector4(0.79f, 0.222f, 0.205f, 0.015f),
            new Vector4(0.89f, 0.198f, 0.188f, 0.012f),
            new Vector4(0.96f, 0.128f, 0.122f, 0.006f),
            new Vector4(1.00f, 0.002f, 0.002f, 0.002f)
        };

        /// <summary>
        /// Builds the continuous pear-shaped torso + head mesh with outward normals and forward belly bulge.
        /// Local origin sits at the bottom center of the torso (y = 0 .. 1.18).
        /// </summary>
        public static Mesh BuildPearBodyMesh(int radialSegments = 48, int heightSegments = 36)
        {
            const float totalHeight = 1.18f;
            var verts = new List<Vector3>((radialSegments + 1) * (heightSegments + 1));
            var uvs = new List<Vector2>((radialSegments + 1) * (heightSegments + 1));
            var tris = new List<int>(radialSegments * heightSegments * 6);

            for (int yIdx = 0; yIdx <= heightSegments; yIdx++)
            {
                float v = (float)yIdx / heightSegments;
                float y = totalHeight * v;
                EvaluateSmoothProfile(v, out float rx, out float rz, out float zOffset);

                for (int rIdx = 0; rIdx <= radialSegments; rIdx++)
                {
                    float u = (float)rIdx / radialSegments;
                    // u = 0.5 faces +Z (front face); UV seam hidden cleanly at -Z (back)
                    float angle = (u - 0.5f) * Mathf.PI * 2f;
                    float px = Mathf.Sin(angle) * rx;
                    float pz = Mathf.Cos(angle) * rz + zOffset;
                    verts.Add(new Vector3(px, y, pz));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = radialSegments + 1;
            for (int yIdx = 0; yIdx < heightSegments; yIdx++)
            {
                for (int rIdx = 0; rIdx < radialSegments; rIdx++)
                {
                    int i0 = yIdx * stride + rIdx;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;

                    // Clockwise when viewed from outside -> outward normals in Unity left-handed space
                    tris.Add(i0);
                    tris.Add(i1);
                    tris.Add(i2);

                    tris.Add(i1);
                    tris.Add(i3);
                    tris.Add(i2);
                }
            }

            var mesh = new Mesh { name = "BlobHero_PearBody" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            EnsureOutwardWinding(mesh, new Vector3(0f, totalHeight * 0.45f, 0.04f));
            SmoothSeamNormals(mesh, radialSegments, heightSegments);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void EvaluateSmoothProfile(float v, out float rx, out float rz, out float zOffset)
        {
            v = Mathf.Clamp01(v);
            int count = BodyProfilePoints.Length;
            int seg = 0;
            for (int i = 0; i < count - 1; i++)
            {
                if (v >= BodyProfilePoints[i].x && v <= BodyProfilePoints[i + 1].x)
                {
                    seg = i;
                    break;
                }
            }

            Vector4 p0 = BodyProfilePoints[Mathf.Max(0, seg - 1)];
            Vector4 p1 = BodyProfilePoints[seg];
            Vector4 p2 = BodyProfilePoints[Mathf.Min(count - 1, seg + 1)];
            Vector4 p3 = BodyProfilePoints[Mathf.Min(count - 1, seg + 2)];

            float span = Mathf.Max(0.0001f, p2.x - p1.x);
            float t = Mathf.Clamp01((v - p1.x) / span);

            rx = Mathf.Max(0.002f, CatmullRom(p0.y, p1.y, p2.y, p3.y, t));
            rz = Mathf.Max(0.002f, CatmullRom(p0.z, p1.z, p2.z, p3.z, t));
            zOffset = CatmullRom(p0.w, p1.w, p2.w, p3.w, t);
        }

        private static float CatmullRom(float p0, float p1, float p2, float p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>
        /// Builds a smooth tapered plush arm hanging downward from a rounded shoulder cap (y = +0.05 down to -0.45).
        /// UV.y runs 0 (dark brown hand tip) to 1 (yellow upper arm).
        /// </summary>
        public static Mesh BuildTaperedArmMesh(int radialSegments = 22, int heightSegments = 18)
        {
            const float topY = 0.06f;
            const float bottomY = -0.50f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int yIdx = 0; yIdx <= heightSegments; yIdx++)
            {
                float t = (float)yIdx / heightSegments; // 0 = shoulder dome top, 1 = hand tip
                float y = Mathf.Lerp(topY, bottomY, t);
                float r;
                if (t < 0.16f)
                {
                    float s = t / 0.16f;
                    r = Mathf.Max(0.003f, 0.098f * Mathf.Sin(s * Mathf.PI * 0.5f));
                }
                else if (t < 0.78f)
                {
                    r = Mathf.Lerp(0.098f, 0.058f, (t - 0.16f) / 0.62f);
                }
                else if (t < 0.90f)
                {
                    r = Mathf.Lerp(0.058f, 0.066f, (t - 0.78f) / 0.12f); // soft mitten palm
                }
                else
                {
                    float s = (t - 0.90f) / 0.10f;
                    r = Mathf.Max(0.003f, 0.066f * Mathf.Cos(s * Mathf.PI * 0.5f));
                }

                // Gentle organic forward bend near wrist & paw
                float zBend = 0.036f * Mathf.Sin(t * Mathf.PI * 0.9f);
                float xFlatten = t > 0.75f ? 0.76f : 1.0f;

                for (int rIdx = 0; rIdx <= radialSegments; rIdx++)
                {
                    float u = (float)rIdx / radialSegments;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Sin(a) * r * xFlatten, y, Mathf.Cos(a) * r + zBend));
                    uvs.Add(new Vector2(u, 1f - t));
                }
            }

            int stride = radialSegments + 1;
            for (int yIdx = 0; yIdx < heightSegments; yIdx++)
            {
                for (int rIdx = 0; rIdx < radialSegments; rIdx++)
                {
                    int i0 = yIdx * stride + rIdx;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;

                    // Outward winding when y decreases with yIdx
                    tris.Add(i0);
                    tris.Add(i2);
                    tris.Add(i1);

                    tris.Add(i1);
                    tris.Add(i2);
                    tris.Add(i3);
                }
            }

            var mesh = new Mesh { name = "BlobHero_Arm" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            EnsureOutwardWinding(mesh, new Vector3(0f, -0.20f, 0.02f));
            SmoothSeamNormals(mesh, radialSegments, heightSegments);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds a smooth tapered leg growing organically out of the lower torso (y = +0.16 inside pelvis down to y = -0.34)
        /// with a cute flat-bottomed splayed 3-toed webbed foot.
        /// </summary>
        public static Mesh BuildLegWithWebbedFootMesh()
        {
            var combines = new List<CombineInstance>();

            // 1. Tapered leg shaft embedded up into lower torso so ZERO gap can ever appear while walking
            Mesh shaft = BuildLegShaftMesh(20, 14);
            combines.Add(new CombineInstance { mesh = shaft, transform = Matrix4x4.identity });

            // 2. Three cute splayed toes pointing forward along +Z at y = -0.325
            float[] toeAngles = { -30f, 0f, 30f };
            float[] toeLengths = { 0.165f, 0.215f, 0.165f };
            for (int i = 0; i < 3; i++)
            {
                Mesh toe = BuildToeMesh(toeLengths[i], 0.045f, 0.024f);
                Quaternion rot = Quaternion.Euler(0f, toeAngles[i], 0f);
                Matrix4x4 mtx = Matrix4x4.TRS(new Vector3(0f, -0.322f, 0.02f), rot, Vector3.one);
                combines.Add(new CombineInstance { mesh = toe, transform = mtx });
            }

            // 3. Cute rounded heel pad at back of ankle
            Mesh heel = BuildToeMesh(0.09f, 0.048f, 0.032f);
            combines.Add(new CombineInstance
            {
                mesh = heel,
                transform = Matrix4x4.TRS(new Vector3(0f, -0.322f, 0.0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one)
            });

            var finalMesh = new Mesh { name = "BlobHero_LegFoot" };
            finalMesh.CombineMeshes(combines.ToArray(), true, true);
            finalMesh.RecalculateNormals();
            finalMesh.RecalculateBounds();
            return finalMesh;
        }

        private static Mesh BuildLegShaftMesh(int radialSegments, int heightSegments)
        {
            const float topY = 0.16f;
            const float bottomY = -0.33f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int yIdx = 0; yIdx <= heightSegments; yIdx++)
            {
                float t = (float)yIdx / heightSegments;
                float y = Mathf.Lerp(topY, bottomY, t);
                float r;
                if (t < 0.12f)
                    r = Mathf.Max(0.003f, 0.132f * Mathf.Sin((t / 0.12f) * Mathf.PI * 0.5f));
                else
                    r = Mathf.Lerp(0.132f, 0.056f, Mathf.Pow((t - 0.12f) / 0.88f, 0.85f));

                for (int rIdx = 0; rIdx <= radialSegments; rIdx++)
                {
                    float u = (float)rIdx / radialSegments;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r));
                    uvs.Add(new Vector2(u, 1f - t));
                }
            }

            int stride = radialSegments + 1;
            for (int yIdx = 0; yIdx < heightSegments; yIdx++)
            {
                for (int rIdx = 0; rIdx < radialSegments; rIdx++)
                {
                    int i0 = yIdx * stride + rIdx;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;

                    tris.Add(i0);
                    tris.Add(i2);
                    tris.Add(i1);

                    tris.Add(i1);
                    tris.Add(i2);
                    tris.Add(i3);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            EnsureOutwardWinding(mesh, new Vector3(0f, -0.08f, 0f));
            return mesh;
        }

        private static Mesh BuildToeMesh(float length, float baseRadius, float tipRadius)
        {
            const int radial = 12;
            const int segs = 6;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int s = 0; s <= segs; s++)
            {
                float t = (float)s / segs;
                float z = t * length;
                float r = t >= 0.99f ? 0.004f : Mathf.Lerp(baseRadius, tipRadius, t);
                for (int ri = 0; ri <= radial; ri++)
                {
                    float u = (float)ri / radial;
                    float a = u * Mathf.PI * 2f;
                    float vy = Mathf.Sin(a) * r * 0.62f;
                    float vx = Mathf.Cos(a) * r;
                    verts.Add(new Vector3(vx, vy, z));
                    uvs.Add(new Vector2(u, 0.04f));
                }
            }

            int stride = radial + 1;
            for (int s = 0; s < segs; s++)
            {
                for (int ri = 0; ri < radial; ri++)
                {
                    int i0 = s * stride + ri;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            EnsureOutwardWinding(mesh, new Vector3(0f, 0f, length * 0.45f));
            return mesh;
        }

        private static void EnsureOutwardWinding(Mesh mesh, Vector3 interiorPoint)
        {
            Vector3[] verts = mesh.vertices;
            Vector3[] norms = mesh.normals;
            float dotSum = 0f;
            for (int i = 0; i < verts.Length; i++)
                dotSum += Vector3.Dot(norms[i], verts[i] - interiorPoint);

            if (dotSum < 0f)
            {
                int[] tris = mesh.triangles;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int tmp = tris[i + 1];
                    tris[i + 1] = tris[i + 2];
                    tris[i + 2] = tmp;
                }
                mesh.triangles = tris;
                mesh.RecalculateNormals();
            }
        }

        private static void SmoothSeamNormals(Mesh mesh, int radialSegments, int heightSegments)
        {
            Vector3[] normals = mesh.normals;
            int stride = radialSegments + 1;
            for (int yIdx = 0; yIdx <= heightSegments; yIdx++)
            {
                int first = yIdx * stride;
                int last = first + radialSegments;
                Vector3 avg = (normals[first] + normals[last]).normalized;
                normals[first] = avg;
                normals[last] = avg;
            }
            mesh.normals = normals;
        }

        /// <summary>
        /// Generates the crisp 512x512 body albedo texture: sunny yellow base, seamless cream-white oval belly
        /// on the front torso, and friendly curved smile below the eyes.
        /// </summary>
        public static Texture2D CreateHeroBodyTexture(int size = 512)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Tex_BlobHero_Body",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    Color c = Palette.HeroBody;

                    // 1. Plump cream-white oval belly centered on front (u=0.50, v=0.38)
                    float duBelly = (u - 0.50f) / 0.148f;
                    float dvBelly = (v - 0.38f) / 0.215f;
                    duBelly *= Mathf.Lerp(0.92f, 1.07f, Mathf.Clamp01((v - 0.17f) / 0.42f));
                    float bellyDist = Mathf.Sqrt(duBelly * duBelly + dvBelly * dvBelly);
                    float bellyMask = 1f - SmoothStep(0.960f, 1.020f, bellyDist);
                    c = Color.Lerp(c, Palette.HeroBelly, bellyMask);

                    // 2. Cute gentle curved smile right under the eyes (u=0.50, v=0.775)
                    float smileU = u - 0.50f;
                    if (Mathf.Abs(smileU) <= 0.072f)
                    {
                        float normX = smileU / 0.058f;
                        float curveV = 0.770f + 0.013f * (normX * normX);
                        float distToArc = Mathf.Abs(v - curveV);
                        float endCap = Mathf.Max(0f, Mathf.Abs(smileU) - 0.054f);
                        float totalDist = Mathf.Sqrt(distToArc * distToArc + endCap * endCap);
                        float smileMask = 1f - SmoothStep(0.0046f, 0.0080f, totalDist);
                        c = Color.Lerp(c, Palette.HeroSmile, smileMask);
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>
        /// Generates the smooth vertical yellow-to-espresso-taupe gradient texture for hands and feet.
        /// </summary>
        public static Texture2D CreateLimbGradientTexture(int width = 32, int height = 256)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = "Tex_BlobHero_LimbGrad",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height; // 0 = paw tip (brown), 1 = upper limb (yellow)
                float t = SmoothStep(0.14f, 0.40f, v);
                Color col = Color.Lerp(Palette.HeroPawDark, Palette.HeroBody, t);
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = col;
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
