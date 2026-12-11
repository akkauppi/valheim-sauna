using UnityEngine;
using UnityEngine.Rendering;

namespace ValheimSauna
{
    internal static class LoylyVisual
    {
        private static Material material;
        private static Texture2D cloud;

        internal static void Spawn(Vector3 position, SaunaKind kind)
        {
            if (!TryLoadMaterial()) return;

            var plume = new GameObject("Löyly steam");
            plume.transform.position = position + Vector3.up * 0.06f;
            var particles = plume.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.duration = 1.1f;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.1f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.65f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            main.maxParticles = 68;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var color = kind == SaunaKind.Mist ? new Color(0.60f, 0.90f, 1f) :
                kind == SaunaKind.Smoke ? new Color(1f, 0.91f, 0.77f) : new Color(0.93f, 0.95f, 0.97f);
            main.startColor = color;

            var emission = particles.emission;
            emission.rateOverTime = 0f;
            int count = kind == SaunaKind.Rough ? 12 : kind == SaunaKind.Smoke ? 29 : 23;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)count),
                new ParticleSystem.Burst(0.28f, (short)(count / 2))
            });

            var cone = particles.shape;
            cone.shapeType = ParticleSystemShapeType.Cone;
            cone.rotation = new Vector3(-90f, 0f, 0f);
            cone.angle = 40f;
            cone.radius = kind == SaunaKind.Rough ? 0.22f : 0.40f;

            var colorOverLife = particles.colorOverLifetime;
            colorOverLife.enabled = true;
            colorOverLife.color = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.53f, 0.13f),
                    new GradientAlphaKey(0.29f, 0.52f),
                    new GradientAlphaKey(0f, 1f)
                }
            };

            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(3.1f,
                AnimationCurve.EaseInOut(0f, 0.65f / 3.1f, 1f, 1f));

            var collision = particles.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.quality = ParticleSystemCollisionQuality.Medium;
            collision.collidesWith = LayerMask.GetMask("piece", "piece_nonsolid", "static_solid");
            collision.radiusScale = 0.24f;
            collision.bounce = 0.05f;
            collision.dampen = 0.35f;
            collision.lifetimeLoss = 0.15f;

            var renderer = plume.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
        }

        private static bool TryLoadMaterial()
        {
            if (material) return true;
            var shader = Shader.Find("Sprites/Default");
            if (!shader || !shader.isSupported) return false;

            const int resolution = 64;
            cloud = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
            cloud.name = "Löyly cloud";
            cloud.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[resolution * resolution];
            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                var point = new Vector2(x, y) / (resolution - 1) * 2f - Vector2.one;
                float falloff = Mathf.Clamp01(1f - point.sqrMagnitude);
                float ripple = 0.55f + Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.45f;
                pixels[y * resolution + x] = new Color(1f, 1f, 1f, falloff * falloff * ripple);
            }
            cloud.SetPixels(pixels);
            cloud.Apply(false, true);
            material = new Material(shader) { name = "Löyly steam", mainTexture = cloud };
            return true;
        }

        internal static void Release()
        {
            if (material) Object.Destroy(material);
            if (cloud) Object.Destroy(cloud);
        }
    }
}
