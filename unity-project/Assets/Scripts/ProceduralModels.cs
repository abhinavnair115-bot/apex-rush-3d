using System.Collections.Generic;
using UnityEngine;

namespace ApexRush
{
    public struct TrackFrame
    {
        public Vector3 pos, fwd, right, up;
        public float s, turn, bank;
    }

    /// <summary>
    /// Procedural 3D mesh builders for the closed Catmull-Rom circuit, curbs, guardrails,
    /// start gantry truss, tiered grandstand, alpine mountains, pine trees, beacons & GT sports cars.
    /// </summary>
    public static class ProceduralModels
    {
        public const float RoadHalfW = 8.4f;
        public const float ShoulderW = 3.2f;
        public const int TrackSamples = 480;

        static readonly Vector3[] ControlPoints = {
            new Vector3(0, 0f, 0), new Vector3(0, 0f, -90), new Vector3(26, 2.2f, -172), new Vector3(102, 5.6f, -210),
            new Vector3(182, 3.2f, -172), new Vector3(206, 0.4f, -92), new Vector3(152, 1.2f, -26), new Vector3(108, 3.8f, 26),
            new Vector3(138, 4.8f, 104), new Vector3(82, 2.6f, 166), new Vector3(4, 0.4f, 156), new Vector3(-36, 0f, 94)
        };

        public static List<TrackFrame> BuildSpline(out float totalLen)
        {
            int n = ControlPoints.Length;
            var raw = new Vector3[TrackSamples];
            for (int i = 0; i < TrackSamples; i++)
            {
                float u = (i / (float)TrackSamples) * n;
                int seg = Mathf.FloorToInt(u) % n;
                float t = u - Mathf.Floor(u);
                raw[i] = CatmullRom(ControlPoints[(seg - 1 + n) % n], ControlPoints[seg], ControlPoints[(seg + 1) % n], ControlPoints[(seg + 2) % n], t);
            }
            var cum = new float[TrackSamples + 1];
            totalLen = 0f;
            for (int i = 1; i <= TrackSamples; i++)
            {
                totalLen += Vector3.Distance(raw[i - 1], raw[i % TrackSamples]);
                cum[i] = totalLen;
            }
            var frames = new List<TrackFrame>(TrackSamples);
            for (int i = 0; i < TrackSamples; i++)
            {
                Vector3 prev = raw[(i - 1 + TrackSamples) % TrackSamples];
                Vector3 curr = raw[i];
                Vector3 next = raw[(i + 1) % TrackSamples];
                Vector3 fwd = (next - prev).normalized;
                Vector3 flatR = Vector3.Cross(Vector3.up, fwd).normalized;
                Vector3 f0 = (curr - prev).normalized, f1 = (next - curr).normalized;
                float turn = f0.z * f1.x - f0.x * f1.z;
                float bank = Mathf.Clamp(turn * 2.2f, -0.14f, 0.14f);
                Vector3 up = (Vector3.up * Mathf.Cos(bank) + flatR * Mathf.Sin(bank)).normalized;
                Vector3 right = Vector3.Cross(up, fwd).normalized;
                frames.Add(new TrackFrame { pos = curr, fwd = fwd, right = right, up = up, s = cum[i], turn = turn, bank = bank });
            }
            return frames;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public static Mesh BuildRoadMesh(List<TrackFrame> frames, float totalLen, float d0, float d1, float yOff, float vScale)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int n = frames.Count;
            for (int i = 0; i < n; i++)
            {
                var f0 = frames[i];
                var f1 = frames[(i + 1) % n];
                int b = verts.Count;
                float v0 = f0.s * vScale;
                float v1 = (i + 1 == n ? totalLen : f1.s) * vScale;
                verts.Add(f0.pos + f0.right * d0 + f0.up * yOff); uvs.Add(new Vector2(0, v0));
                verts.Add(f0.pos + f0.right * d1 + f0.up * yOff); uvs.Add(new Vector2(1, v0));
                verts.Add(f1.pos + f1.right * d1 + f1.up * yOff); uvs.Add(new Vector2(1, v1));
                verts.Add(f1.pos + f1.right * d0 + f1.up * yOff); uvs.Add(new Vector2(0, v1));
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
            }
            var mesh = new Mesh { name = "ProceduralRibbon" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildPineTreeMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float[] ys = { 2.6f, 4.3f, 5.9f, 7.3f };
            float[] rs = { 2.8f, 2.2f, 1.6f, 1.0f };
            float[] hs = { 2.9f, 2.6f, 2.3f, 1.9f };
            for (int t = 0; t < ys.Length; t++)
            {
                Vector3 top = new Vector3(0, ys[t] + hs[t], 0);
                for (int k = 0; k < 7; k++)
                {
                    float a0 = (k / 7f) * Mathf.PI * 2f;
                    float a1 = ((k + 1) / 7f) * Mathf.PI * 2f;
                    int idx = verts.Count;
                    verts.Add(top); uvs.Add(new Vector2(0.5f, 1f));
                    verts.Add(new Vector3(Mathf.Cos(a1) * rs[t], ys[t], Mathf.Sin(a1) * rs[t])); uvs.Add(new Vector2(1, 0));
                    verts.Add(new Vector3(Mathf.Cos(a0) * rs[t], ys[t], Mathf.Sin(a0) * rs[t])); uvs.Add(new Vector2(0, 0));
                    tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                }
            }
            var m = new Mesh { name = "ProceduralPine" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        public static GameObject BuildGTCar(string name, Color bodyColor, Material emissiveHead, Material emissiveTail, out Transform tailLightObj)
        {
            var root = new GameObject(name);
            var bodyMat = ProceduralMaterials.CreateCarPaint(bodyColor);
            var darkMat = ProceduralMaterials.CreatePBR(new Color(0.10f, 0.12f, 0.16f), null, null, 0.25f, 0.45f);
            var glassMat = ProceduralMaterials.CreatePBR(new Color(0.12f, 0.24f, 0.36f), null, null, 0.55f, 0.92f);
            var rimMat = ProceduralMaterials.CreatePBR(new Color(0.82f, 0.85f, 0.90f), null, null, 0.90f, 0.86f);

            AddPart(root, "Chassis", new Vector3(0, 0.42f, 0), new Vector3(2.04f, 0.44f, 4.38f), bodyMat);
            AddPart(root, "Hood", new Vector3(0, 0.68f, 0.84f), new Vector3(1.92f, 0.22f, 2.35f), bodyMat);
            AddPart(root, "HoodScoop", new Vector3(0, 0.79f, 1.02f), new Vector3(0.68f, 0.08f, 0.56f), darkMat);
            AddPart(root, "RearDeck", new Vector3(0, 0.73f, -1.34f), new Vector3(1.96f, 0.26f, 1.56f), bodyMat);
            AddPart(root, "Cabin", new Vector3(0, 1.02f, -0.28f), new Vector3(1.48f, 0.48f, 1.88f), glassMat);
            AddPart(root, "Roof", new Vector3(0, 1.29f, -0.32f), new Vector3(1.32f, 0.10f, 1.42f), bodyMat);
            AddPart(root, "WingL", new Vector3(-0.72f, 1.04f, -1.92f), new Vector3(0.12f, 0.44f, 0.26f), darkMat);
            AddPart(root, "WingR", new Vector3(0.72f, 1.04f, -1.92f), new Vector3(0.12f, 0.44f, 0.26f), darkMat);
            AddPart(root, "WingBlade", new Vector3(0, 1.26f, -1.96f), new Vector3(2.08f, 0.09f, 0.44f), darkMat);
            AddPart(root, "WingEndL", new Vector3(-1.05f, 1.25f, -1.96f), new Vector3(0.06f, 0.28f, 0.50f), bodyMat);
            AddPart(root, "WingEndR", new Vector3(1.05f, 1.25f, -1.96f), new Vector3(0.06f, 0.28f, 0.50f), bodyMat);
            AddPart(root, "Splitter", new Vector3(0, 0.22f, 2.24f), new Vector3(2.10f, 0.08f, 0.30f), darkMat);
            AddPart(root, "HeadL", new Vector3(-0.68f, 0.62f, 2.20f), new Vector3(0.46f, 0.14f, 0.08f), emissiveHead);
            AddPart(root, "HeadR", new Vector3(0.68f, 0.62f, 2.20f), new Vector3(0.46f, 0.14f, 0.08f), emissiveHead);
            tailLightObj = AddPart(root, "TailLED", new Vector3(0, 0.68f, -2.22f), new Vector3(1.78f, 0.15f, 0.09f), emissiveTail).transform;

            foreach (float fx in new[] { -0.55f, -0.18f, 0.18f, 0.55f })
                AddPart(root, "DiffuserFin", new Vector3(fx, 0.24f, -2.28f), new Vector3(0.05f, 0.22f, 0.22f), darkMat);

            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { 1.28f, -1.24f })
            {
                AddPart(root, "Arch", new Vector3(sx * 1.02f, 0.48f, sz), new Vector3(0.14f, 0.38f, 0.92f), bodyMat);
                AddPart(root, "Tire", new Vector3(sx * 1.02f, 0.36f, sz), new Vector3(0.38f, 0.72f, 0.72f), darkMat);
                AddPart(root, "Rim", new Vector3(sx * 1.22f, 0.36f, sz), new Vector3(0.06f, 0.42f, 0.42f), rimMat);
            }
            return root;
        }

        static GameObject AddPart(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
    }
}
