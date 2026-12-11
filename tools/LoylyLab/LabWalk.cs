using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class LabWalk
{
    private static Vector3? goal;
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly MethodInfo Hover = typeof(Player).GetMethod("FindHoverObject", Private);
    private static readonly MethodInfo Use = typeof(Player).GetMethod("Interact", Private);
    private static readonly int[] MaxMinutes = { 12, 18, 22, 20 };
    private const float StepTolerance = 0.19f;

    // Supply only a walk direction. Player, Rigidbody, capsule, steps, gravity and seating are native.
    internal static void SupplyInput(Player __instance, ref Vector3 movedir)
    {
        if (__instance != Player.m_localPlayer || !goal.HasValue) return;
        Vector3 flat = goal.Value - __instance.transform.position;
        flat.y = 0;
        Vector3 forward = __instance.GetLookDir();
        forward.y = 0;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 desired = flat.magnitude > StepTolerance ? flat.normalized : Vector3.zero;
        movedir = new Vector3(Vector3.Dot(desired, right), 0, Vector3.Dot(desired, forward));
    }

    private static IEnumerator Walk(Player p, Vector3 target, string label)
    {
        goal = target;
        float deadline = Time.time + 11;
        Vector3 pos;
        int ticks = 0;
        do
        {
            p.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false);
            yield return new WaitForFixedUpdate();
            pos = p.transform.position;
            ticks++;
            if (p.IsDead() || p.GetSEMan().HaveStatusEffect(SEMan.s_statusEffectBurning))
                throw new Exception("Unsafe path at " + label);
        } while (Horizontal(pos, target) > StepTolerance + 0.025f && Time.time < deadline);
        goal = null;
        p.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false);
        if (Horizontal(pos, target) > 0.25f)
        {
            var nearby = Physics.OverlapSphere(pos + Vector3.up * 0.7f, 0.9f, LayerMask.GetMask("piece", "Default", "static_solid"));
            string blockers = string.Join(", ", nearby.Select(hit => Utils.GetPrefabName(hit.transform.root.gameObject) + "/" + hit.name));
            throw new Exception($"Walk blocked at {label}: actual {pos:F2}, goal {target:F2}, ticks {ticks}, nearby {blockers}");
        }
        if (p.IsDebugFlying() || p.IsTeleporting() || !p.GetCollider().enabled)
            throw new Exception("Invalid walking state at " + label);
        Lab.Record($"Walk {label} {pos:F2} ({ticks} physics ticks)");
    }

    private static float Horizontal(Vector3 a, Vector3 b) =>
        new Vector2(a.x - b.x, a.z - b.z).magnitude;

    internal static GameObject FindPlaced(string id)
    {
        return Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None)
            .FirstOrDefault(v => v.IsValid() && v.GetZDO().GetPrefab() == id.GetStableHashCode())?.gameObject;
    }

    // Aim the game's hover ray from the character's eyes. Then call the same interaction used by E.
    private static GameObject Aim<T>(Player p, T component) where T : Component
    {
        var camera = GameCamera.instance.transform;
        Vector3 position = camera.position;
        Quaternion rotation = camera.rotation;
        try
        {
            var colliders = component.GetComponentsInChildren<Collider>()
                .Where(c => c.enabled && c.GetComponentInParent<T>() == component)
                .OrderBy(c => c.isTrigger).ThenBy(c => (c.bounds.center - p.GetEyePoint()).sqrMagnitude);
            foreach (var collider in colliders)
            {
                camera.position = p.GetEyePoint();
                camera.LookAt(collider.bounds.center);
                object[] args = { null, null };
                Hover.Invoke(p, args);
                var hit = args[0] as GameObject;
                if (hit && hit.GetComponentInParent<T>() == component) return hit;
            }
        }
        finally { camera.SetPositionAndRotation(position, rotation); }
        return null;
    }

    private static void PressUse(Player p, GameObject hit, bool alt = false)
    {
        if (!hit) throw new Exception("Nothing under native Use ray.");
        Use.Invoke(p, new object[] { hit, false, alt });
    }

    private static IEnumerator Until(Func<bool> ok, float seconds, string what, Func<string> detail)
    {
        float deadline = Time.time + seconds;
        while (!ok() && Time.time < deadline) yield return new WaitForSeconds(0.18f);
        if (!ok()) throw new Exception(what + " timed out: " + detail());
    }

    internal static IEnumerator Verify(Player p)
    {
        // Photograph the cold Mistlands stove before lighting the neighbouring cabins.
        foreach (int i in new[] { 3, 2, 0, 1 })
        {
            var root = FindPlaced(Cabins.Heaters[i]);
            if (!root) throw new Exception("Missing loaded heater " + Cabins.Heaters[i]);
            var c = root.transform.position - Cabins.HeaterOffset;
            var fire = root.GetComponentInChildren<Fireplace>();
            var model = fire.transform.Find("Kiuas body and stones");
            if (!model || !model.gameObject.activeInHierarchy || !model.GetComponent<MeshRenderer>().enabled ||
                model.GetComponent<MeshFilter>().sharedMesh.vertexCount < 100 || !model.GetComponent<BoxCollider>().enabled)
                throw new Exception("Missing solid, visible stone heater in " + Cabins.Names[i]);
            var chest = Object.FindObjectsByType<Container>(FindObjectsSortMode.None)
                .OrderBy(box => (box.transform.position - (c + new Vector3(2.95f, 0.12f, -2.80f))).sqrMagnitude).First();
            string fuel = i == 3 ? "$item_eitr" : "$item_wood";
            var stock = chest.GetInventory();
            if (stock.CountItems(fuel) < 3) throw new Exception("Supplies missing: " + fuel);
            if (i == 3 && fire.IsBurning()) throw new Exception("Mistlands heater must start cold.");

            // This is the only teleport in a trial. Both endpoints of the measured walk are outdoors.
            var outside = c + new Vector3(Cabins.StairsX, 0, -17.5f);
            outside.y = Cabins.Ground(outside) + 0.12f;
            if (!p.TeleportTo(outside, Quaternion.identity, false)) throw new Exception("Could not start exterior trial.");
            yield return new WaitForSeconds(0.3f);
            yield return Until(() => !p.IsTeleporting(), 15, "Outdoor start", () => p.transform.position.ToString());
            Lab.Record($"{Cabins.Names[i]} START outdoors {p.transform.position:F2}, cold model {model.GetComponent<MeshFilter>().sharedMesh.vertexCount} vertices");
            p.GetSEMan().RemoveStatusEffect(SEMan.s_statusEffectRested, true);
            yield return Walk(p, c + new Vector3(Cabins.StairsX, 0, -3.30f), "front entrance");
            yield return Walk(p, c + new Vector3(1.05f, 0, -1.60f), "lower aisle");
            GameObject chestHit = Aim(p, chest);
            if (!chestHit) throw new Exception("Supply chest cannot be targeted from the lower aisle.");
            PressUse(p, chestHit);
            yield return Until(() => chest.IsInUse() && InventoryGui.IsVisible(), 4, "Open supply chest", () => chest.name);
            var supplies = stock.GetItem(fuel);
            p.GetInventory().MoveItemToThis(stock, supplies);
            if (p.GetInventory().CountItems(fuel) < 3) throw new Exception("Could not take fuel from chest.");
            Lab.Record("Opened supply chest with Use and took " + fuel);
            InventoryGui.instance.Hide();
            yield return Walk(p, c + new Vector3(1.32f, 0, 0.48f), "heater");
            yield return Until(() => p.InShelter(), 8, "Shelter for pour", () => p.transform.position.ToString());
            var target = Aim(p, fire);
            if (!target || target.transform != model) throw new Exception("Cannot aim at the actual stone heater from the aisle in " + Cabins.Names[i]);
            if (i == 3) Capture(c, "mistlands-cold", true);
            Lab.Record("Visible stove targeted from aisle " + target.name + " | initial " + fire.GetHoverText().Split('\n').Last());
            int logs = i == 2 ? 3 : 1;
            for (int n = 0; n < logs; n++) { PressUse(p, target); yield return new WaitForSeconds(0.4f); }
            if (i == 2)
            {
                yield return Until(() => fire.GetHoverText().Contains("Alternate Use to air"), 80, "Smoke firing", () => fire.GetHoverText());
                PressUse(p, Aim(p, fire), true);
            }
            yield return Until(() => fire.GetHoverText().Contains("Stones ready"), 35, "Heating/airing", () => fire.GetHoverText());
            PressUse(p, Aim(p, fire), true);
            yield return Until(() => fire.GetHoverText().Contains("Löyly active") && GameObject.Find("Löyly steam"), 4, "Visible pour", () => fire.GetHoverText());
            Lab.Record("Native Use and Alternate Use produced visible löyly");
            if (i == 1 || i == 3)
            {
                yield return new WaitForSeconds(0.75f);
                Capture(c, i == 1 ? "wood-sauna" : "mistlands-sauna", false);
            }
            yield return Walk(p, c + new Vector3(1.15f, 0, -1.42f), "leave stove bay");
            yield return Walk(p, c + new Vector3(Cabins.StairsX, 0, -2.12f), "foot of stairs");
            yield return Walk(p, c + new Vector3(Cabins.StairsX, 0, 0.08f), "first stair flight");
            yield return Walk(p, c + new Vector3(Cabins.StairsX, 2, 2.54f), "upper landing");
            if (p.transform.position.y < c.y + 1.94f) throw new Exception("Did not reach the 2 m deck.");
            yield return Walk(p, c + new Vector3(0.52f, 2, 2.60f), "bench approach");
            if (!Physics.Raycast(p.transform.position + Vector3.up * 0.15f, Vector3.up, out RaycastHit overhead, 8,
                LayerMask.GetMask("piece"), QueryTriggerInteraction.Ignore)) throw new Exception("Missing landing roof");
            float headroom = overhead.distance + 0.15f;
            if (headroom < p.GetCollider().height) throw new Exception("Standing aisle overhead is too low: " + headroom);
            var choices = Object.FindObjectsByType<Chair>(FindObjectsSortMode.None)
                .Where(ch => (ch.transform.position - (c + Cabins.BenchOffset)).sqrMagnitude < 1.4f)
                .OrderBy(ch => (ch.transform.position - p.transform.position).sqrMagnitude);
            Chair chosen = null;
            foreach (var ch in choices)
            {
                var hit = Aim(p, ch);
                if (!hit) continue;
                PressUse(p, hit);
                if (p.GetAttachPoint() == ch.m_attachPoint) { chosen = ch; break; }
            }
            if (!chosen || Utils.GetPrefabName(chosen.GetComponentInParent<Piece>().gameObject) != "piece_bench01")
                throw new Exception("Ordinary bench could not be used from landing at " + p.transform.position);
            var plugin = BepInEx.Bootstrap.Chainloader.PluginInfos["fi.akkauppi.valheimsauna"].Instance;
            object Field(string name) => plugin.GetType().GetField(name, Private).GetValue(plugin);
            Cover.GetCoverForPoint(p.GetCenterPoint(), out float cover, out bool roof);
            Lab.Record($"Seat at {p.transform.position:F2}, cover {cover:F2}, roof {roof}, headroom {headroom:F2}");
            StatusEffect Rested() => p.GetSEMan().GetStatusEffect(SEMan.s_statusEffectRested);
            yield return Until(() => (bool)Field("completed"), 26, "Rested", () =>
                $"attached {p.GetAttachPoint()}, sheltered {p.InShelter()}, stove {Field("sessionStove")}, cue {Field("lastCue")}, seconds {Field("steamSeconds")}, hover {fire.GetHoverText()}");
            int minutes = (int)Field("sessionMinutes");
            if (minutes != MaxMinutes[i] || Rested() == null || Rested().GetRemaningTime() < minutes * 60 - 2)
                throw new Exception("Unexpected reward " + minutes + " | " + Field("lastCue"));
            Lab.Record($"Ordinary bench | aisle headroom {headroom:F2} m | {Field("lastCue")} | Rested {minutes} min");
            yield return Walk(p, c + new Vector3(0.52f, 2, 2.45f), "stand and leave bench");
            yield return Walk(p, c + new Vector3(Cabins.StairsX, 2, 2.40f), "return to stairs");
            yield return Walk(p, c + new Vector3(Cabins.StairsX, 0, -2.45f), "down both flights");
            yield return Walk(p, outside, "back outdoors");
        }
    }

    private static void Capture(Vector3 c, string filename, bool detail)
    {
        var camera = new GameObject("Lab photograph").AddComponent<Camera>();
        camera.CopyFrom(GameCamera.instance.GetComponent<Camera>());
        camera.enabled = false;
        camera.transform.position = c + (detail ? new Vector3(2.65f, 1.75f, -1.76f) : new Vector3(-0.15f, 1.80f, -3.70f));
        camera.transform.LookAt(c + (detail ? new Vector3(2.42f, 0.81f, 1.12f) : new Vector3(0.32f, 1.67f, 2.0f)));
        camera.nearClipPlane = 0.08f;
        camera.fieldOfView = detail ? 42f : 71f;
        var fill = new GameObject("Photograph fill").AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = 10;
        fill.intensity = 1.25f;
        fill.color = new Color(1f, 0.91f, 0.80f);
        fill.transform.position = c + new Vector3(-0.2f, 3.2f, -1.7f);
        const int w = 1440, h = 900;
        var old = RenderTexture.active;
        var target = RenderTexture.GetTemporary(w, h, 24);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(w, h, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(Lab.DirectoryPath, filename + ".png"), image.EncodeToPNG());
        RenderTexture.active = old;
        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        Object.Destroy(image);
        Object.Destroy(camera.gameObject);
        Object.Destroy(fill.gameObject);
    }
}
