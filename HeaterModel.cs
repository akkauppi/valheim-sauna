using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ValheimSauna
{
    // Geometry is built once on each Jötunn prefab. Placed heaters share its mesh and materials.
    internal static class HeaterModel
    {
        private enum Finish { Iron, Edge, Soot, Basalt, Grey, Pale, Mortar, Copper, Eitr }
        private static Material[] materials;

        internal static float StoneHeight(SaunaKind kind)
        {
            switch (kind)
            {
                case SaunaKind.Rough: return 0.46f;
                case SaunaKind.Smoke: return 1.12f;
                case SaunaKind.Mist: return 1.24f;
                default: return 0.98f;
            }
        }

        internal static GameObject Build(GameObject prefab, Fireplace fire, SaunaKind kind)
        {
            // Keep the fire, sound, smoke and network logic. Replace the donor's solid model and hitbox.
            foreach (var group in prefab.GetComponentsInChildren<LODGroup>(true)) group.enabled = false;
            foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled = false;
            foreach (var collider in prefab.GetComponentsInChildren<Collider>(true))
                if (!collider.isTrigger) UnityEngine.Object.DestroyImmediate(collider);

            var model = new GameObject("Kiuas body and stones") { layer = LayerMask.NameToLayer("piece") };
            model.transform.SetParent(fire.transform, false);
            var shape = new Shape();
            float top = StoneHeight(kind);
            float width, depth;
            switch (kind)
            {
                case SaunaKind.Rough:
                    width = 1.30f;
                    depth = 1.15f;
                    shape.Drum(0, 0, 0.025f, 0.20f, 0.56f, 0.49f, 10, Finish.Soot);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * Mathf.PI / 5f;
                        shape.Rock(0.52f * Mathf.Cos(a), 0.43f * Mathf.Sin(a), 0.02f,
                            0.17f, 0.13f, 0.25f, i);
                    }
                    shape.StoneBed(0.30f, 0.26f, top);
                    break;
                case SaunaKind.Smoke:
                    width = 1.52f;
                    depth = 1.42f;
                    shape.Drum(0, 0, 0.015f, 0.76f, 0.69f, 0.63f, 12, Finish.Mortar);
                    for (int course = 0; course < 3; course++)
                    for (int i = 0; i < 11; i++)
                    {
                        float a = (i + course * 0.5f) * 2f * Mathf.PI / 11f;
                        // Leave the opening in the front two courses for the firing chamber.
                        if (course < 2 && Mathf.Cos(a) > 0.87f) continue;
                        shape.Rock(0.58f * Mathf.Sin(a), 0.53f * Mathf.Cos(a),
                            0.015f + course * 0.24f, 0.20f, 0.18f, 0.31f, i + 13 * course);
                    }
                    shape.Box(0, 0.245f, 0.635f, 0.48f, 0.37f, 0.045f, Finish.Soot);
                    shape.Box(0, 0.47f, 0.64f, 0.64f, 0.12f, 0.15f, Finish.Grey);
                    shape.StoneBed(0.52f, 0.46f, top);
                    break;
                case SaunaKind.Mist:
                    width = 1.20f;
                    depth = 1.15f;
                    shape.Drum(0, 0, 0.01f, 0.15f, 0.62f, 0.57f, 8, Finish.Basalt);
                    shape.Drum(0, 0, 0.13f, 0.92f, 0.46f, 0.43f, 8, Finish.Soot);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        float x = Mathf.Sin(a) * 0.50f, z = Mathf.Cos(a) * 0.47f;
                        shape.Drum(x, z, 0.13f, 0.94f, 0.09f, 0.09f, 5, Finish.Edge);
                        shape.Drum(x * 1.20f, z * 1.20f, 0.24f, 0.87f, 0.043f, 0.043f, 6, Finish.Eitr);
                    }
                    shape.Drum(0, 0, 0.16f, 0.23f, 0.58f, 0.54f, 8, Finish.Copper);
                    shape.Drum(0, 0, 0.87f, 0.97f, 0.59f, 0.55f, 8, Finish.Edge);
                    shape.Drum(0, 0, 0.90f, 0.925f, 0.602f, 0.562f, 8, Finish.Eitr);
                    shape.StoneBed(0.42f, 0.38f, top);
                    break;
                default:
                    width = 1.02f;
                    depth = 0.93f;
                    shape.Box(0, 0.12f, 0, 0.97f, 0.20f, 0.87f, Finish.Edge);
                    shape.Box(0, 0.46f, 0, 0.91f, 0.62f, 0.81f, Finish.Iron);
                    shape.Box(0, 0.35f, 0.422f, 0.63f, 0.40f, 0.065f, Finish.Edge);
                    shape.Box(0, 0.35f, 0.465f, 0.51f, 0.29f, 0.034f, Finish.Soot);
                    for (int i = -1; i <= 1; i++)
                        shape.Box(0, 0.34f + i * 0.071f, 0.489f, 0.39f, 0.018f, 0.02f, Finish.Iron);
                    shape.Box(0.31f, 0.37f, 0.47f, 0.08f, 0.045f, 0.10f, Finish.Copper);
                    shape.Box(0, 0.73f, 0, 1.01f, 0.065f, 0.91f, Finish.Edge);
                    shape.StoneBed(0.36f, 0.31f, top);
                    break;
            }

            var mesh = shape.ToMesh(kind + " kiuas");
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = model.AddComponent<MeshRenderer>();
            surface.sharedMaterials = Palette(prefab);
            surface.shadowCastingMode = ShadowCastingMode.On;
            // Keep the visible stone line reachable by the normal Use ray, including when cold.
            var body = model.AddComponent<BoxCollider>();
            body.center = new Vector3(0, top * 0.5f, 0);
            body.size = new Vector3(width, top, depth);
            FitFire(fire, kind, top, width, depth);
            return model;
        }

        private static void FitFire(Fireplace fire, SaunaKind kind, float top, float width, float depth)
        {
            // Vanilla hearths have a 2.9 m burn trigger. Keep contact damage inside the new body.
            foreach (var collider in fire.GetComponentsInChildren<Collider>(true))
            {
                if (collider.name != "FireBurn") continue;
                collider.transform.position = fire.transform.TransformPoint(0f, top * 0.60f, 0f);
                collider.transform.localScale = Vector3.one;
                if (collider is BoxCollider box) box.size = new Vector3(width * 0.72f, top * 0.60f, depth * 0.72f);
                if (collider is SphereCollider sphere) sphere.radius = Mathf.Min(width, depth) * 0.30f;
            }
            if (fire.m_smokeSpawner)
                fire.m_smokeSpawner.transform.position = fire.transform.TransformPoint(0f, top + 0.15f, 0f);

            float scale = kind == SaunaKind.Rough ? 0.65f : kind == SaunaKind.Mist ? 0.36f : 0.19f;
            Vector3 opening = kind == SaunaKind.Rough ? new Vector3(0, 0.10f, 0) :
                kind == SaunaKind.Mist ? new Vector3(0, top - 0.12f, 0) : new Vector3(0, 0.22f, depth * 0.51f);
            foreach (var fx in fire.GetComponentsInChildren<ParticleSystem>(true))
            {
                var t = fx.transform;
                Vector3 p = fire.transform.InverseTransformPoint(t.position);
                bool smoke = fx.name.IndexOf("smok", StringComparison.OrdinalIgnoreCase) >= 0;
                t.position = fire.transform.TransformPoint(smoke ? new Vector3(0, top + 0.10f, 0) : opening + p * scale);
                t.localScale *= smoke ? 0.5f : scale;
                var main = fx.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                if (kind == SaunaKind.Mist) main.startColor = new Color(0.35f, 0.80f, 1f);
            }
            foreach (var light in fire.GetComponentsInChildren<Light>(true))
            {
                light.transform.position = fire.transform.TransformPoint(0, top + 0.22f, 0);
                if (kind == SaunaKind.Mist) light.color = new Color(0.30f, 0.75f, 1f);
            }
            foreach (Transform snap in fire.transform)
            {
                if (!snap.CompareTag("snappoint")) continue;
                var p = snap.localPosition;
                snap.localPosition = new Vector3(Mathf.Sign(p.x) * width * 0.5f, p.y > 0.1f ? top : 0f,
                    Mathf.Sign(p.z) * depth * 0.5f);
            }
        }

        private static Material[] Palette(GameObject prefab)
        {
            if (materials != null) return materials;
            Color32[] colors =
            {
                new Color32(66, 75, 79, 255), new Color32(123, 134, 133, 255),
                new Color32(38, 34, 36, 255), new Color32(72, 66, 81, 255),
                new Color32(127, 125, 118, 255), new Color32(170, 166, 152, 255),
                new Color32(72, 64, 56, 255), new Color32(177, 115, 64, 255),
                new Color32(87, 220, 245, 255)
            };
            // Valheim strips Unity's stock Standard shader. Reuse an opaque building material
            // from the loaded prefab so the mesh follows the game's actual graphics pipeline.
            Material source = null;
            foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                foreach (var candidate in renderer.sharedMaterials)
                    if (candidate && candidate.shader && candidate.renderQueue <= 2500 && candidate.HasProperty("_Color"))
                    { source = candidate; break; }
                if (source) break;
            }
            if (!source) throw new InvalidOperationException("The heater donor has no opaque building material.");
            materials = new Material[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                var finish = (Finish)i;
                var mat = new Material(source) { name = "Kiuas " + finish, color = colors[i] };
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", Texture2D.whiteTexture);
                if (finish == Finish.Eitr && Shader.Find("Sprites/Default") is Shader glow)
                {
                    // The standing runes are readable even in an unlit cabin with an empty stove.
                    mat.shader = glow;
                    mat.color = colors[i];
                    mat.renderQueue = (int)RenderQueue.Geometry + 1;
                    materials[i] = mat;
                    continue;
                }
                bool metal = finish == Finish.Iron || finish == Finish.Edge || finish == Finish.Copper;
                mat.SetFloat("_Metallic", metal ? 0.40f : 0f);
                mat.SetFloat("_Glossiness", metal ? 0.36f : 0.12f);
                if (finish == Finish.Eitr)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(0.06f, 1.25f, 1.72f));
                }
                materials[i] = mat;
            }
            return materials;
        }

        private sealed class Shape
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int>[] triangles = new List<int>[Enum.GetValues(typeof(Finish)).Length];

            internal Shape()
            {
                for (int i = 0; i < triangles.Length; i++) triangles[i] = new List<int>();
            }

            private void Face(Vector3 a, Vector3 b, Vector3 c, Finish finish)
            {
                var indices = triangles[(int)finish];
                for (int i = 0; i < 3; i++) indices.Add(vertices.Count + i);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
            }

            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Finish finish)
            {
                Face(a, b, c, finish);
                Face(a, c, d, finish);
            }

            internal void Box(float x, float y, float z, float w, float h, float d, Finish finish)
            {
                var center = new Vector3(x, y, z);
                Vector3 corner(int i, int j, int k) => center + new Vector3(i * w, j * h, k * d) * 0.5f;
                var lower = new[] { corner(-1,-1,1), corner(1,-1,1), corner(1,-1,-1), corner(-1,-1,-1) };
                var upper = new[] { corner(-1,1,1), corner(1,1,1), corner(1,1,-1), corner(-1,1,-1) };
                Sides(lower, upper, finish);
                Quad(upper[0], upper[1], upper[2], upper[3], finish);
                Quad(lower[3], lower[2], lower[1], lower[0], finish);
            }

            private void Sides(Vector3[] lower, Vector3[] upper, Finish finish)
            {
                for (int i = 0; i < lower.Length; i++)
                {
                    int j = (i + 1) % lower.Length;
                    Quad(lower[i], lower[j], upper[j], upper[i], finish);
                }
            }

            internal void Drum(float x, float z, float bottom, float top, float rx, float rz, int n, Finish finish)
            {
                var lower = new Vector3[n];
                var upper = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float angle = 2f * Mathf.PI * i / n;
                    lower[i] = new Vector3(x + rx * Mathf.Sin(angle), bottom, z + rz * Mathf.Cos(angle));
                    upper[i] = lower[i] + Vector3.up * (top - bottom);
                }
                Sides(lower, upper, finish);
                var center = new Vector3(x, top, z);
                for (int i = 0; i < n; i++) Face(center, upper[i], upper[(i + 1) % n], finish);
            }

            internal void Rock(float x, float z, float floor, float rx, float rz, float height, int seed)
            {
                var random = new System.Random(313 + seed);
                const int n = 7;
                float rotation = (float)random.NextDouble() * 2f * Mathf.PI;
                var lower = new Vector3[n];
                var mid = new Vector3[n];
                var upper = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float angle = rotation + i * (2f * Mathf.PI / n);
                    float radius = 0.83f + 0.20f * (float)random.NextDouble();
                    float dx = Mathf.Sin(angle) * rx * radius, dz = Mathf.Cos(angle) * rz * radius;
                    lower[i] = new Vector3(x + dx * 0.76f, floor, z + dz * 0.76f);
                    mid[i] = new Vector3(x + dx, floor + height * (0.33f + 0.2f * (float)random.NextDouble()), z + dz);
                    upper[i] = new Vector3(x + dx * 0.72f, floor + height * (0.73f + 0.13f * (float)random.NextDouble()), z + dz * 0.72f);
                }
                var finish = seed % 4 == 0 ? Finish.Pale : seed % 4 == 2 ? Finish.Basalt : Finish.Grey;
                Sides(lower, mid, finish);
                Sides(mid, upper, finish);
                var peak = new Vector3(x + rx * 0.12f, floor + height, z - rz * 0.16f);
                for (int i = 0; i < n; i++) Face(peak, upper[i], upper[(i + 1) % n], finish);
            }

            internal void StoneBed(float rx, float rz, float top)
            {
                for (int i = 0; i < 9; i++)
                {
                    float phi = i * 2f * Mathf.PI / 9f;
                    Rock(rx * Mathf.Sin(phi), rz * Mathf.Cos(phi), top - 0.28f,
                        0.18f, 0.16f, 0.20f + (i % 3) * 0.025f, i + 55);
                }
                Rock(-rx * 0.41f, -rz * 0.14f, top - 0.25f, 0.22f, 0.19f, 0.25f, 91);
                Rock(rx * 0.40f, rz * 0.15f, top - 0.24f, 0.19f, 0.20f, 0.23f, 92);
            }

            internal Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                var white = new Color32[vertices.Count];
                var uv = new Vector2[vertices.Count];
                for (int i = 0; i < vertices.Count; i++)
                {
                    white[i] = new Color32(255, 255, 255, 255);
                    uv[i] = new Vector2(vertices[i].x + vertices[i].z, vertices[i].y);
                }
                mesh.colors32 = white;
                mesh.uv = uv;
                mesh.subMeshCount = triangles.Length;
                for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
