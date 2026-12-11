using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

// Developer-only plugin. The playable save and mod both run without this DLL.
[BepInPlugin("fi.akkauppi.loylylab", "Löyly Lab playtest", "0.3.0")]
[BepInDependency("fi.akkauppi.valheimsauna")]
public sealed class Lab : BaseUnityPlugin
{
    internal const string WorldName = "LoylyLab2";
    internal static string DirectoryPath;
    private static string report;
    private bool build;
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    private void Awake()
    {
        string[] args = Environment.GetCommandLineArgs();
        build = Array.IndexOf(args, "-loyly-build") >= 0;
        bool verify = Array.IndexOf(args, "-loyly-walk") >= 0;
        if (build == verify) return;
        int dir = Array.IndexOf(args, "-loyly-dir");
        if (dir < 0 || dir + 1 >= args.Length) throw new Exception("Supply an isolated -loyly-dir.");
        DirectoryPath = Path.GetFullPath(args[dir + 1]);
        if (!File.Exists(Path.Combine(DirectoryPath, "loyly-test-directory")))
            throw new Exception("The test directory needs a loyly-test-directory marker.");
        report = Path.Combine(DirectoryPath, build ? "build-report.txt" : "walk-report.txt");
        File.WriteAllText(report, "");
        Utils.SetSaveDataPath(DirectoryPath);
        var harmony = new Harmony("fi.akkauppi.loylylab");
        harmony.Patch(AccessTools.PropertyGetter(typeof(FileHelpers), "CloudStorageSupportedAndEnabled"),
            prefix: new HarmonyMethod(typeof(Lab), nameof(LocalOnly)));
        harmony.Patch(AccessTools.Method(typeof(ZNet), "UpdatePlayerHistory"),
            prefix: new HarmonyMethod(typeof(Lab), nameof(SkipPlaytestHistory)));
        harmony.Patch(AccessTools.Method(typeof(Player), nameof(Player.SetControls)),
            prefix: new HarmonyMethod(typeof(LabWalk), nameof(LabWalk.SupplyInput)));
        StartCoroutine(Guard(Run()));
    }

    private static bool LocalOnly(ref bool __result) { __result = false; return false; }
    private static bool SkipPlaytestHistory() => false;
    internal static void Record(string line) { File.AppendAllText(report, line + Environment.NewLine); }

    private IEnumerator Guard(IEnumerator run)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(run);
        while (stack.Count != 0)
        {
            object current;
            try
            {
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                current = stack.Peek().Current;
            }
            catch (Exception ex)
            {
                Record("FAIL " + ex);
                if (ZNet.instance) ZNet.instance.ShutdownWithoutSave(false);
                Application.Quit(1);
                yield break;
            }
            if (current is IEnumerator nested) stack.Push(nested);
            else yield return current;
        }
    }

    private IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(9f);
        SaveSystem.InvalidateCache();
        SaveSystem.ForceRefreshLocalCache(SaveDataType.World);
        World world;
        if (build)
        {
            if (Directory.Exists(Path.Combine(DirectoryPath, "worlds_local", WorldName))) throw new Exception("Use an empty test directory.");
            world = new World(WorldName, "NKN0gjbuVM") { m_fileSource = FileHelpers.FileSource.Local };
            SaveSystem.SetSaveNumber(0);
            world.SaveWorldFWLData(DateTime.Now);
            var profile = new PlayerProfile("LabWalker", FileHelpers.FileSource.Local);
            profile.SetName("LabWalker");
            profile.m_firstSpawn = false;
            profile.Save();
        }
        else
        {
            if (!SaveSystem.TryGetSaveByName(WorldName, SaveDataType.World, out var saved)) throw new Exception("Missing lab save.");
            world = World.LoadWorld(saved);
            if (world.m_dataError != World.SaveDataError.None || !world.IsChunkedSave()) throw new Exception("Invalid lab save.");
            SaveSystem.SetSaveNumber(world.SaveNumber());
        }
        if (world.m_fileSource != FileHelpers.FileSource.Local ||
            !Path.GetFullPath(world.GetSaveFWLPath()).StartsWith(DirectoryPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new Exception("Unexpected save destination " + world.GetSaveFWLPath());
        Record("Local " + WorldName + " generation " + world.SaveNumber() + " at " + world.GetSaveFWLPath());
        Game.SetProfile("LabWalker", FileHelpers.FileSource.Local);
        ZNet.SetServer(true, false, false, world.m_name, "", world);
        var menu = Object.FindFirstObjectByType<FejdStartup>();
        typeof(FejdStartup).GetMethod("LoadMainScene", PrivateInstance).Invoke(menu, null);
        float deadline = Time.realtimeSinceStartup + 120;
        while ((!Player.m_localPlayer || Player.m_localPlayer.InIntro()) && Time.realtimeSinceStartup < deadline) yield return null;
        var player = Player.m_localPlayer;
        if (!player) throw new Exception("No test character.");
        if (build) player.SetGodMode(true);
        yield return new WaitForSeconds(4);
        if (!build)
        {
            yield return LabWalk.Verify(player);
            Record("PASS four outdoor approaches, normal stair climbs, seated rounds and exits");
            ZNet.instance.ShutdownWithoutSave(false);
            Application.Quit();
            yield break;
        }
        Vector3 spawn = player.transform.position;
        Vector3 site = Cabins.FindSite(spawn);
        Record("Starter " + spawn + " | clearing " + site);
        for (int i = 0; i < Cabins.Heaters.Length; i++)
        {
            Record("Built " + Cabins.Names[i] + " floor " + Cabins.Build(i, site));
            yield return null;
        }
        Vector3 welcome = site + new Vector3(0, 0, -8.5f);
        welcome.y = Cabins.Ground(welcome);
        Cabins.Spawn("wood_pole2", welcome + Vector3.up * 0.8f, 0);
        Cabins.Sign(welcome + new Vector3(0, 1.4f, -0.10f), 180, "LÖYLY LAB\nFour saunas ahead");
        Vector3 guide = spawn + new Vector3(0, 0, 5);
        guide.y = Cabins.Ground(guide);
        Cabins.Spawn("wood_pole2", guide + Vector3.up * 0.8f, 0);
        Cabins.Sign(guide + new Vector3(0, 1.4f, -0.10f), 180, "LÖYLY LAB\nWalk north to the cabins");
        yield return new WaitForSeconds(45); // Native structural checks start after 30 seconds.
        foreach (string id in Cabins.Heaters)
            if (!LabWalk.FindPlaced(id)) throw new Exception("Heater lost structural support before save: " + id);
        world.m_playerHistory.Clear();
        Game.instance.SavePlayerProfile(true);
        ZNet.instance.Save(true);
        yield return new WaitForSeconds(3);
        Record("PASS saved native buildings and four supported heaters");
        ZNet.instance.ShutdownWithoutSave(false);
        Application.Quit();
    }
}
