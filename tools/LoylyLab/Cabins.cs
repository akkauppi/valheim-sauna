using System;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class Cabins
{
    internal static readonly string[] Heaters = { "VSauna_SweatLodge", "VSauna_Kiuas", "VSauna_SmokeKiuas", "VSauna_MistKiuas" };
    internal static readonly string[] Names = { "Sweat lodge", "Wood sauna", "Savusauna", "Mistlands sauna" };
    private static readonly string[] FuelHints = { "Wood · 5 s", "Wood · 15 s", "3 wood · burn out · air", "Refined eitr · 12 s" };
    internal static readonly Vector3 HeaterOffset = new Vector3(2.42f, 0.10f, 1.12f);
    internal static readonly Vector3 BenchOffset = new Vector3(0.65f, 2.08f, 3.63f);
    internal const float StairsX = -1.35f;
    internal const float Spacing = 11f;

    internal static Vector3 FindSite(Vector3 spawn)
    {
        float best = float.MaxValue;
        Vector3 site = Vector3.zero;
        for (int dx = -16; dx <= 16; dx += 4)
        for (int dz = 23; dz <= 37; dz += 2)
        {
            var p = spawn + new Vector3(dx, 0, dz);
            float low = float.MaxValue, high = float.MinValue;
            for (int x = -21; x <= 21; x += 3)
            for (int z = -7; z <= 5; z += 2)
            {
                if (!ZoneSystem.instance.GetGroundHeight(p + new Vector3(x, 0, z), out float h))
                    h = 0;
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
            float score = high - low + Mathf.Sqrt(dx * dx + dz * dz) * 0.045f;
            if (low <= 30.5f || score >= best) continue;
            best = score;
            site = p;
        }
        if (best == float.MaxValue) throw new Exception("No dry site near spawn.");
        return site;
    }

    internal static Vector3 Build(int index, Vector3 site)
    {
        var c = site + Vector3.right * ((index - 1.5f) * Spacing);
        float highest = float.MinValue;
        for (int x = -4; x <= 4; x++)
        for (int z = -4; z <= 4; z++)
            highest = Mathf.Max(highest, Ground(c + new Vector3(x, 0, z)));
        c.y = highest + 0.10f;
        ClearSite(c);
        GameObject Put(string id, float x, float y, float z, float yaw = 0) =>
            Spawn(id, c + new Vector3(x, y, z), yaw);
        for (int x = -3; x <= 3; x += 2)
        for (int z = -3; z <= 3; z += 2)
        {
            float ground = Ground(c + new Vector3(x, 0, z));
            for (float y = -0.5f; y + c.y + 0.50f > ground - 0.65f; y -= 1f)
                Put("stone_floor_2x2", x, y, z);
            Put("wood_floor", x, 0.015f, z);
        }
        // Two ordinary stair widths bridge the exterior sill. Extend them to the terrain.
        for (int x = -1; x <= 1; x += 2)
        for (int step = 0; step < 6; step++)
        {
            float z = -5f - 2f * step, y = -1f - step;
            Put("wood_stair", x, y, z, 180);
            float ground = Ground(c + new Vector3(x, 0, z));
            for (float support = y - 0.55f; support + c.y > ground - 1.2f; support -= 1f)
                Put("stone_floor_2x2", x, support, z);
            if (Ground(c + new Vector3(x, 0, z - 1f)) >= c.y + y - 0.1f) break;
        }

        for (int x = -3; x <= 3; x += 2)
        {
            Put("woodwall", x, 1, 5);
            Put("woodwall", x, 3, 5);
            Put("wood_roof", x, 3.15f, 5);
            Put("wood_floor", x, 0.015f, 5);
            if (Mathf.Abs(x) == 3)
            {
                Put("woodwall", x, 1, -4, 180);
                Put("woodwall", x, 3, -4, 180);
            }
            else Put("wood_wall_half", x, 3.20f, -4, 180);
            Put("wood_floor", x, 2.015f, 3);
            // The higher pitched roof clears the landing. A one-metre strip over the seats
            // puts the underside of the timber at about 1.1 m above the native bench.
            for (int half = 0; half < 2; half++)
                Put("wood_floor_1x1", x - 0.5f + half, 3.69f, 3.99f);
            Put("wood_roof_45", x, 4.65f, 3);
            if (x != 3) Put("wood_roof", x, 6.15f, 1);
            Put("wood_roof", x, 6.15f, -1, 180);
            Put("wood_roof_45", x, 4.65f, -3, 180);
        }
        for (int z = -3; z <= 3; z += 2)
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 4;
            Put("woodwall", x, 1, z, side * -90);
            Put("woodwall", x, 3, z, side * -90);
            if (Mathf.Abs(z) == 1) Put("woodwall", x, 5, z, side * -90);
            else Put("wood_wall_half", x, 4.5f, z, side * -90);
        }
        // Uprights are against the back wall or out by the side walls, clear of the stairway.
        for (int x = -4; x <= 4; x += 2)
        {
            Put("stone_pillar", x, 0.94f, 4.65f);
            Put("stone_pillar", x, 2.93f, 4.65f);
            Put("wood_pole2", x, 1, 3.94f);
            Put("wood_pole2", x, 3, 3.94f);
            Put("wood_pole2", x, 1, 2.16f);
        }
        foreach (float x in new[] { -3.85f, 3.85f })
        {
            for (int level = 0; level < 3; level++) Put("stone_pillar", x, 1f + 2f * level, 0);
        }
        // A timber roof ridge spans the room from stone columns with no post in the aisle.
        for (int x = -3; x <= 3; x += 2) Put("wood_beam", x, 6.12f, 0, 90);
        Put("wood_stair", StairsX, 0.02f, -1, 180);
        Put("wood_stair", StairsX, 1.02f, 1, 180);
        Put("wood_pole2", StairsX, 0.01f, 0.22f);
        Put("wood_stepladder", -3.08f, 0.03f, 1, 180);
        Put("piece_bench01", BenchOffset.x, BenchOffset.y, BenchOffset.z, 180);
        // Keep the stove on stone and give it direct access to the side roof vent.
        var heater = Put(Heaters[index], HeaterOffset.x, HeaterOffset.y, HeaterOffset.z, 180);
        heater.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_fuel, 0f);
        var inventory = Put("piece_chest_wood", 2.95f, 0.12f, -2.80f, 180).GetComponent<Container>().GetInventory();
        inventory.AddItem("Wood", 30, 1, 0, 0, "", false);
        if (index == 3) inventory.AddItem("Eitr", 20, 1, 0, 0, "", false);
        Sign(c + new Vector3(-2.95f, 1.6f, -4.11f), 180, Names[index] + "\n" + FuelHints[index]);
        return c;
    }

    internal static void Sign(Vector3 at, float yaw, string text)
    {
        var zdo = Spawn("sign", at, yaw).GetComponent<ZNetView>().GetZDO();
        zdo.Set(ZDOVars.s_text, text);
    }

    internal static void ClearSite(Vector3 c)
    {
        foreach (var view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
        {
            if (!view.IsValid()) continue;
            Vector3 p = view.transform.position - c;
            float margin = view.GetComponent<TreeBase>() ? 8.5f : 5.5f;
            if (Mathf.Abs(p.x) > margin || p.z < -10 || p.z > margin) continue;
            string name = Utils.GetPrefabName(view.gameObject).ToLowerInvariant();
            if (view.GetComponent<TreeBase>() || view.GetComponent<TreeLog>() ||
                name.Contains("bush") || name.StartsWith("stubbe") || name.StartsWith("fir") ||
                name.StartsWith("sapling") || name.StartsWith("rock") || name.StartsWith("beech") ||
                name.StartsWith("pickable_") || name.StartsWith("branch"))
                ZNetScene.instance.Destroy(view.gameObject);
        }
    }

    internal static float Ground(Vector3 p) => ZoneSystem.instance.GetGroundHeight(p);

    internal static GameObject Spawn(string name, Vector3 p, float yaw)
    {
        var prefab = ZNetScene.instance.GetPrefab(name);
        if (!prefab) throw new Exception("Missing fixture prefab " + name);
        return Object.Instantiate(prefab, p, Quaternion.Euler(0, yaw, 0));
    }
}
