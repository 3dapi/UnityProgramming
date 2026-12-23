using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// A texture-free city made from small, repeating pieces of combined 3D geometry.
/// The meshes can also be generated and saved by the scene authoring tool.
/// </summary>
public sealed class ShootingCity : MonoBehaviour
{
    private const float TileWidth = 32f;
    private static readonly float[] ScrollFactors = { 0.12f, 0.28f, 0.52f, 1f };

    [SerializeField] private Transform generatedRoot;
    [SerializeField] private Transform[] scrollingLayers;

    private readonly List<Mesh> runtimeMeshes = new List<Mesh>();
    private Material runtimeMaterial;

    public void Build()
    {
        if (generatedRoot != null && scrollingLayers != null && scrollingLayers.Length == ScrollFactors.Length)
        {
            bool complete = true;
            foreach (Transform layer in scrollingLayers)
                complete &= layer != null && layer.childCount == 3;
            MeshFilter[] filters = generatedRoot.GetComponentsInChildren<MeshFilter>(true);
            complete &= filters.Length == 1 + ScrollFactors.Length * 3;
            foreach (MeshFilter filter in filters)
                complete &= filter.sharedMesh != null && filter.GetComponent<MeshRenderer>().sharedMaterial != null;
            if (complete)
                return;
        }

        if (generatedRoot != null)
        {
            generatedRoot.gameObject.SetActive(false);
            if (Application.isPlaying)
                Destroy(generatedRoot.gameObject);
            else
                DestroyImmediate(generatedRoot.gameObject);
        }

        generatedRoot = NewRoot("Coastal Metropolis", transform, 0f);
        scrollingLayers = new Transform[ScrollFactors.Length];
        Material material = new Material(Shader.Find("Shooting/City Colors"));
        material.name = "City · Vertex Palette";
        if (Application.isPlaying)
            runtimeMaterial = material;

        AddMesh(NewRoot("Atmospheric Sky", generatedRoot, 27f), BuildSky(), material);
        scrollingLayers[0] = CreateLayer("Distant Financial District", 19f, BuildDistantCity(), material);
        scrollingLayers[1] = CreateLayer("Damaged Downtown", 11f, BuildMiddleCity(), material);
        scrollingLayers[2] = CreateLayer("Industrial Waterfront", 5.2f, BuildNearCity(), material);
        scrollingLayers[3] = CreateLayer("Elevated Expressway", 1f, BuildRoad(), material);
    }

    public void Tick(float dt, float speed)
    {
        if (scrollingLayers == null || scrollingLayers.Length != ScrollFactors.Length)
            Build();

        for (int i = 0; i < scrollingLayers.Length; i++)
        {
            Transform layer = scrollingLayers[i];
            Vector3 position = layer.localPosition;
            position.x = -Mathf.Repeat(-position.x + speed * ScrollFactors[i] * dt, TileWidth);
            layer.localPosition = position;
        }
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in runtimeMeshes)
            Destroy(mesh);
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }

    private static Transform NewRoot(string name, Transform parent, float z)
    {
        Transform root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.localPosition = new Vector3(0f, 0f, z);
        return root;
    }

    private Transform CreateLayer(string name, float z, Mesh mesh, Material material)
    {
        Transform layer = NewRoot(name, generatedRoot, z);
        for (int i = -1; i <= 1; i++)
        {
            Transform tile = NewRoot(name + " Tile " + (i + 2), layer, 0f);
            tile.localPosition = new Vector3(i * TileWidth, 0f, 0f);
            AddMesh(tile, mesh, material);
        }
        return layer;
    }

    private void AddMesh(Transform target, Mesh mesh, Material material)
    {
        target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = target.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        if (Application.isPlaying && !runtimeMeshes.Contains(mesh))
            runtimeMeshes.Add(mesh);
    }

    private static Mesh BuildSky()
    {
        Geometry g = new Geometry();
        Color horizon = C(0x737480);
        Color upper = C(0x182B44);
        Color lower = C(0x515D70);
        g.GradientRect(-42f, -10f, 42f, -1f, 0f, lower, horizon);
        g.GradientRect(-42f, -1f, 42f, 10f, 0f, horizon, upper);

        // The hazy red sun and long strips of cloud keep the sky readable behind bullets.
        g.Ellipse(7.9f, 3.25f, 1.60f, 1.60f, -0.08f, C(0x6D6779), 64);
        g.Ellipse(7.9f, 3.25f, 1.45f, 1.45f, -0.1f, C(0xA08A8A), 64);
        g.Ellipse(8.05f, 3.41f, 1.40f, 1.40f, -0.12f, C(0x615E71), 64);

        Cloud(g, -8.4f, 3.6f, 9f, 0.18f, C(0x4A5369));
        Cloud(g, -1.8f, 4.9f, 6.8f, 0.11f, C(0x3B475E));
        Cloud(g, 7.2f, 2.5f, 8.2f, 0.16f, C(0x666879));
        Cloud(g, -7f, 0.2f, 7.9f, 0.21f, C(0x777885));
        Cloud(g, 3.5f, 0.95f, 4.6f, 0.10f, C(0x727582));

        // Distant invaders are atmospheric silhouettes, well behind the playable plane.
        DistantCraft(g, -7.6f, 4.32f, 1.25f);
        DistantCraft(g, -5.65f, 4.62f, 0.76f);
        return g.ToMesh("Dusk Sky");
    }

    private static void Cloud(Geometry g, float x, float y, float width, float height, Color color)
    {
        g.Polygon(color,
            new Vector3(x - width * 0.5f, y, -0.2f),
            new Vector3(x - width * 0.24f, y + height, -0.2f),
            new Vector3(x + width * 0.17f, y + height * 0.72f, -0.2f),
            new Vector3(x + width * 0.5f, y, -0.2f),
            new Vector3(x + width * 0.07f, y - height * 0.28f, -0.2f));
    }

    private static void DistantCraft(Geometry g, float x, float y, float scale)
    {
        Color hull = C(0x465267);
        g.Ellipse(x, y, scale * 0.9f, scale * 0.18f, -0.5f, hull, 32);
        g.Ellipse(x, y + scale * 0.14f, scale * 0.37f, scale * 0.17f, -0.55f, hull, 18);
        g.Rect(x - 0.22f * scale, y - 0.06f, x + 0.22f * scale, y - 0.025f,
            -0.6f, C(0x8B6B79));
    }

    private static Mesh BuildDistantCity()
    {
        Geometry g = new Geometry();
        Random random = new Random(619);
        Color[] palette = { C(0x48566B), C(0x4F5D70), C(0x455367), C(0x526074) };

        for (int i = 0; i < 15; i++)
        {
            float x = -14.9f + i * 2.12f + Range(random, -0.17f, 0.17f);
            float width = Range(random, 1.20f, 1.98f);
            float height = Range(random, 4.3f, 7.6f);
            if (i % 6 == 2)
                height += 1.15f;
            const float baseY = -6.3f;
            float roof = baseY + height;
            Color body = palette[random.Next(palette.Length)];

            g.Block(x, baseY, width, height, 0.45f, 1.1f, body);
            g.Rect(x - width * 0.43f, roof - 0.16f, x + width * 0.43f, roof - 0.04f,
                0.4f, Tint(body, 0.12f));
            if (i % 3 == 0)
                g.Block(x + 0.08f, roof, width * 0.56f, Range(random, 0.4f, 0.8f),
                    0.6f, 0.8f, body);
            if (i % 6 == 2)
                Antenna(g, x, roof, 0.3f, 0.76f, C(0x505C6E), C(0x836F77));

            Windows(g, random, x, baseY + 0.7f, roof - 0.3f, width, 0.34f,
                C(0x455165), C(0x78808A), 0.20f, 0.48f);
        }

        return g.ToMesh("Distant Skyline Tile");
    }

    private static Mesh BuildMiddleCity()
    {
        Geometry g = new Geometry();
        Random random = new Random(1527);
        Color[] palette = { C(0x34495B), C(0x394C5A), C(0x3F4C5C), C(0x354458) };

        for (int i = 0; i < 9; i++)
        {
            float x = -14.35f + i * 3.55f + Range(random, -0.22f, 0.20f);
            float width = Range(random, 2.1f, 3f);
            float height = Range(random, 3.5f, 5.6f);
            const float baseY = -5.95f;
            float roof = baseY + height;
            Color body = palette[i % palette.Length];
            bool damaged = i % 4 == 1;

            g.Block(x, baseY, width, height, 0f, 1.3f, body);
            float left = x - width * 0.5f;
            float right = x + width * 0.5f;
            Color ledge = Tint(body, 0.17f);
            g.Block(x, roof - 0.2f, width + 0.09f, 0.16f, -0.08f, 1.34f, ledge);

            Windows(g, random, x, baseY + 0.5f, roof - 0.4f, width, -0.045f,
                C(0x283B4C), C(0x8A8279), 0.23f, 0.55f);
            g.Rect(left + 0.10f, baseY, left + 0.21f, roof - 0.25f, -0.06f, ledge);
            g.Rect(right - 0.20f, baseY, right - 0.09f, roof - 0.25f, -0.06f, ledge);

            if (damaged)
            {
                RuinedRoof(g, random, x, roof, width, body);
                Smoke(g, random, x - 0.25f, roof + 0.4f);
            }
            else if (i % 3 == 0)
            {
                g.Block(x - width * 0.15f, roof, width * 0.42f, 0.42f, 0.10f, 0.82f, body);
                Antenna(g, x - width * 0.15f, roof + 0.42f, 0.08f, 0.55f,
                    C(0x75818A), C(0xBC756B));
            }
            else
            {
                g.Block(x + width * 0.18f, roof, width * 0.31f, 0.22f, 0.35f, 0.5f, ledge);
                g.Rect(left + 0.25f, roof - 0.48f, right - 0.25f, roof - 0.36f,
                    -0.07f, Tint(body, -0.15f));
            }
        }
        return g.ToMesh("Damaged Downtown Tile");
    }

    private static void RuinedRoof(Geometry g, Random random, float x, float roof, float width, Color body)
    {
        float columnWidth = width / 5f;
        for (int column = 0; column < 5; column++)
        {
            float columnX = x - width * 0.4f + column * columnWidth;
            float height = Range(random, 0.12f, 0.75f);
            g.Block(columnX, roof, columnWidth * 0.87f, height, 0f, 0.7f, Tint(body, -0.05f));
            if (column % 2 == 0)
                g.Rect(columnX - 0.03f, roof + height, columnX + 0.03f,
                    roof + height + 0.22f, 0.02f, C(0x525D66));
        }

        g.Polygon(C(0x263745),
            new Vector3(x - width * 0.24f, roof - 0.82f, -0.09f),
            new Vector3(x - width * 0.34f, roof - 0.21f, -0.09f),
            new Vector3(x + width * 0.20f, roof + 0.18f, -0.09f),
            new Vector3(x + width * 0.32f, roof - 0.55f, -0.09f),
            new Vector3(x + width * 0.11f, roof - 1.06f, -0.09f));
        g.Rect(x - 0.19f, roof - 0.57f, x + 0.12f, roof - 0.49f, -0.10f, C(0xA06956));
        g.Polygon(C(0x72707A), new Vector3(x - 0.43f, roof - 0.33f, -0.12f),
            new Vector3(x - 0.36f, roof - 0.26f, -0.12f),
            new Vector3(x + 0.39f, roof - 0.96f, -0.12f),
            new Vector3(x + 0.32f, roof - 1.03f, -0.12f));
    }

    private static void Smoke(Geometry g, Random random, float x, float y)
    {
        for (int i = 6; i >= 0; i--)
        {
            float radius = 0.20f + i * 0.075f;
            g.Ellipse(x - i * 0.21f + Range(random, -0.08f, 0.08f), y + i * 0.37f,
                radius, radius * 0.8f, 1.5f - i * 0.04f,
                Color.Lerp(C(0x404B5D), C(0x646577), i / 6f), 13);
        }
    }

    private static Mesh BuildNearCity()
    {
        Geometry g = new Geometry();
        Random random = new Random(715);
        Color concrete = C(0x293D4A);
        Color edge = C(0x465866);
        Color dark = C(0x1D303F);
        Color glass = C(0x354C5A);

        for (int i = 0; i < 8; i++)
        {
            float x = -14f + i * 4.0f;
            float width = Range(random, 2.3f, 3.1f);
            float height = Range(random, 1.55f, 2.65f);
            const float baseY = -5.48f;
            float roof = baseY + height;
            float left = x - width * 0.5f;
            float right = x + width * 0.5f;

            g.Block(x, baseY, width, height, 0f, 1.4f, i % 2 == 0 ? concrete : dark);
            g.Block(x, roof - 0.09f, width + 0.12f, 0.15f, -0.06f, 1.47f, edge);
            g.Rect(left + 0.17f, roof - 0.56f, right - 0.17f, roof - 0.23f, -0.04f, glass);
            for (int pane = 1; pane <= 4; pane++)
            {
                float paneX = Mathf.Lerp(left + 0.16f, right - 0.16f, pane / 5f);
                g.Rect(paneX - 0.025f, roof - 0.58f, paneX + 0.025f, roof - 0.21f,
                    -0.06f, concrete);
            }
            g.Rect(left + 0.30f, baseY + 0.22f, left + 1.25f, baseY + 0.96f,
                -0.04f, C(0x1A2C39));
            for (int strip = 0; strip < 5; strip++)
            {
                float stripY = baseY + 0.27f + strip * 0.13f;
                g.Rect(left + 0.32f, stripY, left + 1.23f, stripY + 0.025f,
                    -0.05f, C(0x354652));
            }
            g.Rect(right - 1.0f, baseY + 0.45f, right - 0.45f, baseY + 0.5f,
                -0.045f, C(0x748080));

            g.Block(x + 0.3f, roof + 0.06f, 0.62f, 0.22f, 0.25f, 0.56f, concrete);
            if (i % 3 == 0)
            {
                g.Block(right - 0.30f, roof + 0.06f, 0.20f, 0.68f, 0.16f, 0.25f, dark);
                g.Block(right - 0.30f, roof + 0.72f, 0.27f, 0.07f, 0.10f, 0.32f, edge);
            }
            else if (i % 3 == 1)
            {
                Antenna(g, x - 0.54f, roof + 0.06f, 0.15f, 0.48f,
                    C(0x65727E), C(0xAD786D));
            }

            // Streetlight silhouettes and a broken railing between adjacent structures.
            float streetX = x + 1.95f;
            g.Block(streetX, baseY, 0.07f, 1.75f, -0.13f, 0.09f, edge);
            g.Block(streetX - 0.14f, baseY + 1.72f, 0.34f, 0.06f, -0.19f, 0.16f, edge);
            g.Rect(streetX - 0.30f, baseY + 1.67f, streetX - 0.12f, baseY + 1.72f,
                -0.2f, C(0xA9A28C));
        }
        return g.ToMesh("Industrial Waterfront Tile");
    }

    private static Mesh BuildRoad()
    {
        Geometry g = new Geometry();
        const float left = -TileWidth / 2f;
        const float right = TileWidth / 2f;
        Color asphalt = C(0x293541);
        Color curb = C(0x5B686E);
        Color fascia = C(0x1C2935);
        Color seam = C(0x23313D);

        // Sloped lane surface reveals the roadway's width from the side-view camera.
        g.Quad(new Vector3(left, -5.20f, -2.1f), new Vector3(left, -4.78f, 4.25f),
            new Vector3(right, -4.78f, 4.25f), new Vector3(right, -5.20f, -2.1f), asphalt);
        g.Rect(left, -6.65f, right, -5.20f, -2.1f, fascia);
        g.Rect(left, -5.31f, right, -5.21f, -2.13f, curb);
        g.Rect(left, -5.58f, right, -5.36f, -2.14f, C(0x344654));
        g.Rect(left, -5.69f, right, -5.64f, -2.14f, C(0x44545E));
        g.Rect(left, -4.83f, right, -4.76f, 4.14f, C(0x6A7276));
        RoadStripe(g, left, right, 1.2f, 1.65f, C(0x81827D));

        for (int i = 0; i < 16; i++)
        {
            float x = left + i * 2f;
            RoadStripe(g, x + 0.12f, x + 1.13f, -1.1f, -0.38f, C(0x9D8C72));
            g.Rect(x + 0.04f, -5.58f, x + 0.075f, -5.31f, -2.15f, seam);
            if (i % 2 == 0)
            {
                g.Rect(x + 0.22f, -5.93f, x + 1.76f, -5.78f, -2.15f, C(0x141F2B));
                g.Rect(x + 0.22f, -5.80f, x + 1.76f, -5.78f, -2.16f, C(0x475461));
                g.Rect(x + 0.54f, -5.91f, x + 0.59f, -5.80f, -2.16f, C(0x2B3B48));
                g.Rect(x + 1.36f, -5.91f, x + 1.41f, -5.80f, -2.16f, C(0x2B3B48));
            }
        }
        return g.ToMesh("Expressway Tile");
    }

    private static void RoadStripe(Geometry g, float left, float right, float near, float far, Color color)
    {
        float nearY = Mathf.Lerp(-5.20f, -4.78f, Mathf.InverseLerp(-2.1f, 4.25f, near)) + 0.009f;
        float farY = Mathf.Lerp(-5.20f, -4.78f, Mathf.InverseLerp(-2.1f, 4.25f, far)) + 0.009f;
        g.Quad(new Vector3(left, nearY, near), new Vector3(left, farY, far),
            new Vector3(right, farY, far), new Vector3(right, nearY, near), color);
    }

    private static void Windows(Geometry g, Random random, float x, float bottom, float top, float width,
        float z, Color dark, Color lit, float lightProbability, float rowHeight)
    {
        int columns = Mathf.Max(2, Mathf.FloorToInt(width / 0.43f));
        float gap = width / (columns + 1f);
        float windowWidth = Mathf.Min(0.22f, gap * 0.6f);
        for (float y = bottom; y < top; y += rowHeight)
        {
            for (int column = 0; column < columns; column++)
            {
                float px = x - width * 0.5f + gap * (column + 1);
                Color window = random.NextDouble() < lightProbability ? lit : dark;
                g.Rect(px - windowWidth * 0.5f, y, px + windowWidth * 0.5f, y + rowHeight * 0.36f, z, window);
            }
        }
    }

    private static void Antenna(Geometry g, float x, float y, float z, float height, Color steel, Color light)
    {
        g.Block(x, y, 0.055f, height, z, 0.06f, steel);
        g.Rect(x - 0.19f, y + height * 0.72f, x + 0.19f, y + height * 0.79f, z - 0.015f, steel);
        g.Rect(x - 0.05f, y + height, x + 0.05f, y + height + 0.07f, z - 0.02f, light);
    }

    private static float Range(Random random, float min, float max)
    {
        return Mathf.Lerp(min, max, (float)random.NextDouble());
    }

    private static Color C(int rgb)
    {
        Color srgb = new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        return QualitySettings.activeColorSpace == ColorSpace.Linear ? srgb.linear : srgb;
    }

    private static Color Tint(Color color, float amount)
    {
        return Color.Lerp(color, amount > 0f ? C(0x92A3B0) : C(0x111E2B), Mathf.Abs(amount));
    }

    private sealed class Geometry
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> indices = new List<int>();

        public void Polygon(Color color, params Vector3[] points)
        {
            int start = vertices.Count;
            foreach (Vector3 point in points)
            {
                vertices.Add(point);
                colors.Add(color);
            }
            for (int i = 1; i < points.Length - 1; i++)
            {
                indices.Add(start);
                indices.Add(start + i);
                indices.Add(start + i + 1);
            }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Polygon(color, a, b, c, d);
        }

        public void Rect(float left, float bottom, float right, float top, float z, Color color)
        {
            Quad(new Vector3(left, bottom, z), new Vector3(left, top, z),
                new Vector3(right, top, z), new Vector3(right, bottom, z), color);
        }

        public void GradientRect(float left, float bottom, float right, float top, float z, Color low, Color high)
        {
            int start = vertices.Count;
            vertices.Add(new Vector3(left, bottom, z));
            vertices.Add(new Vector3(left, top, z));
            vertices.Add(new Vector3(right, top, z));
            vertices.Add(new Vector3(right, bottom, z));
            colors.Add(low);
            colors.Add(high);
            colors.Add(high);
            colors.Add(low);
            indices.Add(start);
            indices.Add(start + 1);
            indices.Add(start + 2);
            indices.Add(start);
            indices.Add(start + 2);
            indices.Add(start + 3);
        }

        public void Ellipse(float x, float y, float radiusX, float radiusY, float z, Color color, int segments)
        {
            Vector3[] points = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                points[i] = new Vector3(x + radiusX * Mathf.Cos(angle), y + radiusY * Mathf.Sin(angle), z);
            }
            Polygon(color, points);
        }

        public void Block(float x, float y, float width, float height, float z, float depth, Color body)
        {
            Vector3 frontLeft = new Vector3(x - width * 0.5f, y, z);
            Vector3 frontRight = new Vector3(x + width * 0.5f, y, z);
            Vector3 topLeft = frontLeft + Vector3.up * height;
            Vector3 topRight = frontRight + Vector3.up * height;
            Vector3 extrusion = new Vector3(depth * 0.22f, depth * 0.18f, depth);

            Quad(frontLeft, topLeft, topRight, frontRight, body);
            Quad(frontRight, topRight, topRight + extrusion, frontRight + extrusion, Tint(body, -0.34f));
            Quad(topLeft, topLeft + extrusion, topRight + extrusion, topRight, Tint(body, 0.24f));
            Quad(frontLeft + extrusion, topLeft + extrusion, topRight + extrusion, frontRight + extrusion, Tint(body, -0.20f));
            Quad(frontLeft, frontLeft + extrusion, topLeft + extrusion, topLeft, Tint(body, -0.11f));
            Quad(frontLeft, frontRight, frontRight + extrusion, frontLeft + extrusion, Tint(body, -0.40f));
        }

        public Mesh ToMesh(string name)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
