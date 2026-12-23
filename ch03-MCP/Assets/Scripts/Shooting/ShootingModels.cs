using System.Collections.Generic;
using UnityEngine;

public static class ShootingModels
{
    private static readonly Dictionary<string, Mesh> meshes = new();
    private static readonly Dictionary<(Color32, float), Material> materials = new();

    private static readonly Color titanium = RGB(0xE0E9EA);
    private static readonly Color navy = RGB(0x263B56);
    private static readonly Color blue = RGB(0x317AC4);
    private static readonly Color ice = RGB(0x78EBFF);
    private static readonly Color amber = RGB(0xFFA638);
    private static readonly Color steel = RGB(0x576779);
    private static readonly Color chitin = RGB(0x455366);
    private static readonly Color deepChitin = RGB(0x243445);
    private static readonly Color violet = RGB(0xA44FA8);
    private static readonly Color acid = RGB(0xBCF95E);
    private static readonly Color hotPink = RGB(0xFF517D);

    public static GameObject CreatePlayer()
    {
        GameObject root = new GameObject("Vanguard Interceptor");

        for (int side = -1; side <= 1; side += 2)
        {
            string suffix = side < 0 ? " Lower" : " Upper";
            Shape(root, "Interceptor Wing" + suffix, Surface(titanium), .075f, 0f,
                Mirror(side, new(.37f, .1f), new(-.12f, .40f), new(-.57f, .56f), new(-.70f, .46f),
                    new(-.45f, .13f)));
            Shape(root, "Wing Shield" + suffix, Surface(blue), .018f, -.083f,
                Mirror(side, new(.01f, .25f), new(-.30f, .43f), new(-.56f, .51f), new(-.62f, .44f),
                    new(-.27f, .26f)));
            Shape(root, "Wing Tip" + suffix, Surface(amber, .7f), .026f, -.10f,
                Mirror(side, new(-.43f, .48f), new(-.56f, .53f), new(-.65f, .47f), new(-.52f, .43f)));
            Shape(root, "Thruster Housing" + suffix, Surface(navy), .125f, -.03f,
                Mirror(side, new(.06f, .15f), new(-.29f, .26f), new(-.66f, .24f), new(-.72f, .10f),
                    new(-.40f, .08f)));
            Shape(root, "Ion Vent" + suffix, Surface(ice, 1.6f), .055f, -.11f,
                Mirror(side, new(-.38f, .14f), new(-.66f, .18f), new(-.78f, .16f), new(-.66f, .1f)));
            Shape(root, "Ion Exhaust" + suffix, Surface(blue, 1.1f), .035f, -.10f,
                Mirror(side, new(-.70f, .115f), new(-.96f, .145f), new(-.70f, .19f)));
        }

        Shape(root, "Interceptor Fuselage", Surface(titanium), .175f, -.015f,
            new(.83f, 0f), new(.35f, .115f), new(-.10f, .18f), new(-.49f, .14f),
            new(-.73f, .085f), new(-.73f, -.085f), new(-.49f, -.14f), new(-.10f, -.18f), new(.35f, -.115f));
        Shape(root, "Blue Spine", Surface(blue), .04f, -.18f,
            new(.58f, 0f), new(.14f, .075f), new(-.38f, .045f), new(-.51f, 0f),
            new(-.38f, -.045f), new(.14f, -.075f));
        Shape(root, "Canopy", Surface(navy, .14f), .045f, -.21f,
            new(.40f, 0f), new(.20f, .095f), new(-.07f, .085f), new(-.20f, 0f),
            new(-.07f, -.085f), new(.20f, -.095f));
        Shape(root, "Canopy Glint", Surface(ice, .8f), .016f, -.252f,
            new(.36f, 0f), new(.19f, .042f), new(-.04f, .052f), new(.10f, .016f));

        return root;
    }

    public static GameObject CreateEnemy(int kind)
    {
        switch (kind)
        {
            case 0: return CreateScout();
            case 1: return CreateRaider();
            case 2: return CreateDestroyer();
            case 3: return CreateTank();
            case 4: return CreateMothership();
            default: return CreateScout();
        }
    }

    private static GameObject CreateScout()
    {
        GameObject root = new GameObject("Alien Wasp Scout");
        Shape(root, "Scout Carapace", Surface(chitin), .11f, 0f,
            new(-.52f, 0f), new(-.20f, .2f), new(.34f, .39f), new(.26f, .15f), new(.43f, 0f),
            new(.26f, -.15f), new(.34f, -.39f), new(-.20f, -.20f));

        for (int side = -1; side <= 1; side += 2)
        {
            Shape(root, "Scout Vein " + side, Surface(acid, 1.25f), .02f, -.09f,
                Mirror(side, new(-.28f, .08f), new(.28f, .32f), new(.11f, .16f), new(-.14f, .08f)));
        }

        Shape(root, "Scout Eye Socket", Surface(deepChitin), .045f, -.115f,
            new(-.30f, 0f), new(-.05f, .12f), new(.20f, 0f), new(-.05f, -.12f));
        Shape(root, "Scout Eye", Surface(hotPink, 1.8f), .03f, -.15f,
            new(-.24f, 0f), new(-.045f, .075f), new(.085f, 0f), new(-.045f, -.075f));
        return root;
    }

    private static GameObject CreateRaider()
    {
        GameObject root = new GameObject("Alien Cerberus Raider");

        for (int side = -1; side <= 1; side += 2)
        {
            Shape(root, "Raider Blade " + side, Surface(chitin), .115f, 0f,
                Mirror(side, new(-.60f, .42f), new(-.24f, .56f), new(.34f, .55f), new(.54f, .28f),
                    new(.24f, .09f), new(-.12f, .13f), new(.09f, .32f)));
            Shape(root, "Raider Blade Trim " + side, Surface(violet, .45f), .04f, -.11f,
                Mirror(side, new(-.54f, .42f), new(-.22f, .49f), new(.25f, .50f), new(.41f, .36f),
                    new(.18f, .40f), new(-.25f, .41f)));
            Shape(root, "Raider Plasma Tip " + side, Surface(hotPink, 1.5f), .037f, -.13f,
                Mirror(side, new(-.56f, .42f), new(-.28f, .47f), new(-.37f, .37f)));
        }

        Shape(root, "Raider Body", Surface(deepChitin), .20f, -.02f,
            new(-.61f, 0f), new(-.18f, .22f), new(.43f, .2f), new(.59f, 0f), new(.43f, -.2f), new(-.18f, -.22f));
        Shape(root, "Raider Core", Surface(acid, 1.0f), .065f, -.22f,
            new(-.37f, 0f), new(-.09f, .12f), new(.25f, .10f), new(.34f, 0f), new(.25f, -.10f), new(-.09f, -.12f));
        Shape(root, "Raider Eye", Surface(titanium, 1.5f), .03f, -.27f, Ellipse(6, -.16f, 0f, .10f, .055f));
        return root;
    }

    private static GameObject CreateDestroyer()
    {
        GameObject root = new GameObject("Alien Bastion Gunship");

        for (int side = -1; side <= 1; side += 2)
        {
            Shape(root, "Bastion Arm " + side, Surface(deepChitin), .14f, 0f,
                Mirror(side, new(-.29f, .11f), new(-.52f, .50f), new(.34f, .68f), new(.57f, .47f),
                    new(.40f, .12f)));
            Shape(root, "Bastion Cannon " + side, Surface(chitin), .20f, -.06f,
                Mirror(side, new(-.78f, .35f), new(-.53f, .63f), new(.14f, .63f), new(.43f, .45f),
                    new(.17f, .27f), new(-.53f, .27f)));
            Shape(root, "Bastion Cannon Slit " + side, Surface(hotPink, 1.5f), .025f, -.26f,
                Mirror(side, new(-.68f, .42f), new(-.34f, .52f), new(.11f, .47f), new(-.32f, .40f)));
            Shape(root, "Bastion Armour " + side, Surface(violet), .045f, -.25f,
                Mirror(side, new(-.34f, .57f), new(.12f, .57f), new(.31f, .47f), new(-.09f, .49f)));
        }

        Shape(root, "Bastion Body", Surface(chitin), .24f, -.01f,
            new(-.55f, 0f), new(-.18f, .34f), new(.42f, .37f), new(.70f, .18f), new(.65f, -.2f),
            new(.42f, -.37f), new(-.18f, -.34f));
        Shape(root, "Bastion Reactor Socket", Surface(deepChitin), .05f, -.25f, Ellipse(8, -.06f, 0f, .30f, .23f));
        Shape(root, "Bastion Reactor", Surface(acid, 1.3f), .06f, -.30f, Ellipse(6, -.06f, 0f, .21f, .14f));
        Shape(root, "Bastion Reactor Heart", Surface(titanium, 1.7f), .03f, -.36f, Ellipse(6, -.11f, 0f, .09f, .075f));
        return root;
    }

    private static GameObject CreateTank()
    {
        GameObject root = new GameObject("Alien Occupation Tank");
        Shape(root, "Tank Tracks", Surface(deepChitin), .235f, 0f,
            new(-.57f, -.42f), new(-.67f, -.30f), new(-.60f, -.15f), new(.54f, -.15f),
            new(.65f, -.27f), new(.57f, -.42f));
        Shape(root, "Tank Track Side", Surface(steel), .025f, -.235f,
            new(-.53f, -.37f), new(-.58f, -.28f), new(-.51f, -.21f), new(.51f, -.21f),
            new(.56f, -.28f), new(.49f, -.37f));
        for (int i = 0; i < 5; i++)
        {
            float x = -.43f + i * .215f;
            Shape(root, "Tank Wheel " + i, Surface(deepChitin), .023f, -.263f, Ellipse(8, x, -.29f, .09f, .065f));
            Shape(root, "Tank Hub " + i, Surface(chitin), .015f, -.284f, Ellipse(6, x, -.29f, .045f, .035f));
        }

        Shape(root, "Tank Chassis", Surface(chitin), .255f, -.005f,
            new(-.69f, -.14f), new(-.43f, .08f), new(.48f, .10f), new(.65f, -.04f), new(.51f, -.21f), new(-.51f, -.21f));
        Shape(root, "Tank Armour Strip", Surface(violet), .025f, -.26f,
            new(-.42f, -.07f), new(.46f, -.07f), new(.40f, -.12f), new(-.52f, -.12f));
        Shape(root, "Tank Cannon", Surface(steel), .10f, -.10f,
            new(-.92f, .25f), new(-.13f, .24f), new(-.13f, .12f), new(-.92f, .13f));
        Shape(root, "Tank Barrel Emitter", Surface(hotPink, 1.6f), .038f, -.18f,
            new(-.91f, .25f), new(-.77f, .24f), new(-.77f, .12f), new(-.91f, .13f));
        Shape(root, "Tank Turret", Surface(chitin), .19f, -.09f,
            new(-.37f, .08f), new(-.24f, .29f), new(.26f, .34f), new(.47f, .18f), new(.38f, .05f));
        Shape(root, "Tank Targeting Eye", Surface(acid, 1.5f), .027f, -.28f,
            new(-.25f, .18f), new(.11f, .25f), new(.20f, .17f), new(-.23f, .13f));
        return root;
    }

    private static GameObject CreateMothership()
    {
        GameObject root = new GameObject("Alien Sovereign Mothership");

        for (int side = -1; side <= 1; side += 2)
        {
            Shape(root, "Sovereign Outer Hull " + side, Surface(deepChitin), .30f, .06f,
                Mirror(side, new(-1.66f, .32f), new(-1.17f, .83f), new(-.42f, 1.38f),
                    new(.91f, 1.56f), new(1.46f, 1.18f), new(1.43f, .35f), new(.12f, .15f)));
            Shape(root, "Sovereign Wing Armour " + side, Surface(chitin), .22f, -.12f,
                Mirror(side, new(-1.37f, .53f), new(-.41f, 1.27f), new(.84f, 1.41f), new(1.20f, 1.09f),
                    new(.85f, .64f), new(.19f, .41f)));
            Shape(root, "Sovereign Wing Inlay " + side, Surface(violet, .4f), .045f, -.33f,
                Mirror(side, new(-1.15f, .65f), new(-.44f, 1.15f), new(.78f, 1.29f), new(.96f, 1.13f),
                    new(-.30f, .96f)));
            Shape(root, "Sovereign Wing Cannon " + side, Surface(deepChitin), .17f, -.33f,
                Mirror(side, new(-1.48f, .81f), new(-1.14f, 1.04f), new(-.39f, .94f), new(-.07f, .74f),
                    new(-.38f, .56f), new(-1.17f, .62f)));
            Shape(root, "Sovereign Cannon Charge " + side, Surface(hotPink, 1.8f), .05f, -.49f,
                Mirror(side, new(-1.35f, .81f), new(-1.10f, .89f), new(-.38f, .81f), new(-.65f, .72f), new(-1.09f, .72f)));
            Shape(root, "Sovereign Drive " + side, Surface(acid, 1.4f), .07f, -.28f,
                Mirror(side, new(.65f, .72f), new(1.25f, .89f), new(1.54f, .74f), new(1.17f, .55f)));
        }

        Shape(root, "Sovereign Central Hull", Surface(chitin), .42f, -.08f,
            new(-1.66f, 0f), new(-.87f, .57f), new(-.03f, .76f), new(1.05f, .63f), new(1.52f, 0f),
            new(1.05f, -.63f), new(-.03f, -.76f), new(-.87f, -.57f));
        Shape(root, "Sovereign Reactor Ring", Surface(violet, .5f), .13f, -.48f, Ellipse(10, -.20f, 0f, .75f, .56f));
        Shape(root, "Sovereign Reactor Socket", Surface(deepChitin), .10f, -.58f, Ellipse(8, -.20f, 0f, .58f, .42f));
        Shape(root, "Sovereign Reactor", Surface(acid, 1.6f), .14f, -.65f, Ellipse(8, -.20f, 0f, .42f, .30f));
        Shape(root, "Sovereign Heart", Surface(titanium, 2.2f), .065f, -.77f, Ellipse(6, -.26f, 0f, .18f, .15f));
        return root;
    }

    public static GameObject CreatePickup(bool missile)
    {
        GameObject root = new GameObject(missile ? "Missile Upgrade" : "Cannon Upgrade");
        Color charge = missile ? amber : ice;
        string item = missile ? "Missile" : "Cannon";
        Shape(root, item + " Token", Surface(charge, 1.5f), .09f, 0f,
            Ellipse(missile ? 6 : 8, 0f, 0f, .32f, .32f, Mathf.PI * .5f));
        Shape(root, item + " Token Face", Surface(navy), .045f, -.09f,
            Ellipse(missile ? 6 : 8, 0f, 0f, .245f, .245f, Mathf.PI * .5f));
        Shape(root, item + " Token Back", Surface(navy), .045f, .09f,
            Ellipse(missile ? 6 : 8, 0f, 0f, .245f, .245f, Mathf.PI * .5f));

        for (int face = -1; face <= 1; face += 2)
        {
            if (missile)
            {
                Shape(root, "Missile Symbol", Surface(charge, 2f), .018f, face * .138f,
                    new(0f, .185f), new(.085f, .04f), new(.065f, -.075f), new(.105f, -.15f),
                    new(.035f, -.13f), new(0f, -.08f), new(-.035f, -.13f), new(-.105f, -.15f), new(-.065f, -.075f), new(-.085f, .04f));
            }
            else
            {
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * .105f;
                    Shape(root, "Cannon Symbol " + i, Surface(charge, 2f), .018f, face * .138f,
                        new(x, .16f - Mathf.Abs(i) * .055f), new(x + .037f, .085f - Mathf.Abs(i) * .055f),
                        new(x + .037f, -.105f), new(x - .037f, -.105f), new(x - .037f, .085f - Mathf.Abs(i) * .055f));
                }
            }
        }

        return root;
    }

    public static GameObject CreateProjectile(bool enemy, bool missile)
    {
        if (enemy)
        {
            GameObject shot = new GameObject("Alien Plasma");
            Shape(shot, "Plasma Body", Surface(hotPink, 2.4f), .08f, 0f, Ellipse(6, 0f, 0f, .14f, .085f));
            Shape(shot, "Plasma Core", Surface(RGB(0xFFC4D1), 2.5f), .04f, -.065f, Ellipse(6, 0f, 0f, .08f, .045f));
            return shot;
        }

        if (missile)
        {
            GameObject rocket = new GameObject("Homing Missile");
            Shape(rocket, "Missile Fuselage", Surface(titanium, .25f), .05f, 0f,
                new(.22f, 0f), new(.08f, .06f), new(-.15f, .06f), new(-.19f, .10f), new(-.19f, -.10f),
                new(-.15f, -.06f), new(.08f, -.06f));
            Shape(rocket, "Missile Warhead", Surface(amber, 1.6f), .035f, -.04f,
                new(.22f, 0f), new(.085f, .046f), new(.085f, -.046f));
            Shape(rocket, "Missile Exhaust", Surface(amber, 2.5f), .04f, 0f,
                new(-.17f, .05f), new(-.46f, 0f), new(-.17f, -.05f));
            return rocket;
        }

        GameObject bolt = new GameObject("Ion Cannon Bolt");
        Shape(bolt, "Bolt Halo", Surface(ice, 1.7f), .045f, 0f,
            new(.28f, 0f), new(.11f, .065f), new(-.30f, .045f), new(-.41f, 0f), new(-.30f, -.045f), new(.11f, -.065f));
        Shape(bolt, "Bolt Core", Surface(titanium, 2.2f), .025f, -.042f,
            new(.25f, 0f), new(.09f, .036f), new(-.24f, .022f), new(-.34f, 0f), new(-.24f, -.022f), new(.09f, -.036f));
        return bolt;
    }

    public static GameObject CreateExplosion(Color color, float scale)
    {
        GameObject root = new GameObject("Plasma Burst");
        Shape(root, "Explosion Flash", Surface(color, 1.75f), .11f, 0f, Star(9, 1f, .43f));
        Shape(root, "Explosion Heart", Surface(RGB(0xFFF4BB), 2.3f), .12f, -.08f, Star(7, .57f, .36f));
        root.transform.localScale = Vector3.one * scale;
        return root;
    }

    private static void Shape(GameObject root, string name, Material material, float depth, float z, params Vector2[] border)
    {
        if (!meshes.TryGetValue(name, out Mesh mesh) || !mesh)
        {
            mesh = BevelMesh(name, border, depth);
            meshes[name] = mesh;
        }

        GameObject piece = new GameObject(name);
        piece.transform.SetParent(root.transform, false);
        piece.transform.localPosition = new Vector3(0f, 0f, z);
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = piece.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static Mesh BevelMesh(string name, Vector2[] border, float depth)
    {
        Vector2 center = Vector2.zero;
        float area = 0f;
        for (int i = 0; i < border.Length; i++)
        {
            center += border[i];
            Vector2 next = border[(i + 1) % border.Length];
            area += border[i].x * next.y - next.x * border[i].y;
        }

        center /= border.Length;
        if (area < 0f)
            System.Array.Reverse(border);

        // A small bevel around the silhouette catches light and makes each part read as solid geometry.
        List<Vector3> vertices = new();
        List<int> triangles = new();
        Vector3 nearCenter = new(center.x, center.y, -depth);
        Vector3 farCenter = new(center.x, center.y, depth);
        for (int i = 0; i < border.Length; i++)
        {
            Vector2 a = border[i];
            Vector2 b = border[(i + 1) % border.Length];
            Vector2 insetA = Vector2.Lerp(a, center, .16f);
            Vector2 insetB = Vector2.Lerp(b, center, .16f);
            Vector3 nearA = new(insetA.x, insetA.y, -depth);
            Vector3 nearB = new(insetB.x, insetB.y, -depth);
            Vector3 middleA = new(a.x, a.y, 0f);
            Vector3 middleB = new(b.x, b.y, 0f);
            Vector3 farA = new(insetA.x, insetA.y, depth);
            Vector3 farB = new(insetB.x, insetB.y, depth);
            Triangle(vertices, triangles, nearCenter, nearB, nearA);
            Triangle(vertices, triangles, nearA, nearB, middleB);
            Triangle(vertices, triangles, nearA, middleB, middleA);
            Triangle(vertices, triangles, middleA, middleB, farB);
            Triangle(vertices, triangles, middleA, farB, farA);
            Triangle(vertices, triangles, farCenter, farA, farB);
        }

        Mesh mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void Triangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
    {
        triangles.Add(vertices.Count);
        vertices.Add(a);
        triangles.Add(vertices.Count);
        vertices.Add(b);
        triangles.Add(vertices.Count);
        vertices.Add(c);
    }

    private static Vector2[] Mirror(int side, params Vector2[] points)
    {
        for (int i = 0; i < points.Length; i++)
            points[i].y *= side;
        return points;
    }

    private static Vector2[] Ellipse(int count, float x, float y, float rx, float ry, float phase = 0f)
    {
        Vector2[] border = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float angle = phase + Mathf.PI * 2f * i / count;
            border[i] = new Vector2(x + Mathf.Cos(angle) * rx, y + Mathf.Sin(angle) * ry);
        }
        return border;
    }

    private static Vector2[] Star(int points, float outerRadius, float innerRadius)
    {
        Vector2[] border = new Vector2[points * 2];
        for (int i = 0; i < border.Length; i++)
        {
            float angle = Mathf.PI * 2f * i / border.Length;
            float radius = i % 2 == 0 ? outerRadius : innerRadius;
            border[i] = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
        }
        return border;
    }

    private static Material Surface(Color color, float emission = 0f)
    {
        var key = ((Color32)color, emission);
        if (materials.TryGetValue(key, out Material material) && material)
            return material;

        bool builtIn = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null;
        Shader shader = Shader.Find(builtIn ? "Standard" : "Universal Render Pipeline/Lit");
        if (!shader)
            shader = Shader.Find(builtIn ? "Unlit/Color" : "Universal Render Pipeline/Unlit");
        material = new Material(shader) { name = "Ship Surface " + ColorUtility.ToHtmlStringRGB(color) };
        material.color = color;
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", .28f);
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", .28f);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", .1f);
        // Even the duller panels have a trace of ambient self-lighting for readability against the city.
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * Mathf.Max(emission, .12f));
        }
        materials[key] = material;
        return material;
    }

    private static Color RGB(uint hex)
    {
        return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f);
    }
}
