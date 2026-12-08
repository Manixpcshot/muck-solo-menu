using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

public sealed partial class SoloMenu
{
    private bool worldSavesReady;
    private ConfigEntry<bool> saveOnExit;
    private bool savedWhileLeaving;
    private string worldSavePath;
    private List<NamedWaypoint> pendingWaypoints;

    private void ConnectWorldSaves()
    {
        saveOnExit = Config.Bind("World", "SaveOnExit", true, "Save the active solo world on a normal exit.");
        if (!Chainloader.PluginInfos.ContainsKey("MuckSaveGame.MichMcb"))
            return;

        try
        {
            RegisterWorldSaveData();
            worldSavesReady = true;
        }
        catch (Exception error)
        {
            Logger.LogWarning("MuckSaveGame integration unavailable: " + error);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void RegisterWorldSaveData()
    {
        MuckSaveGame.SaveSystem.Register(new WaypointSaveData(this));
    }

    private void DrawWorldSave()
    {
        Card(new Rect(218, 394, 347, 128), "World save");
        GUI.Label(new Rect(234, 428, 311, 23), worldSavesReady ? "Resume with Load Save" : "MuckSaveGame required", small);
        if (EnabledButton(new Rect(422, 468, 127, 34), "Save world", true, worldSavesReady))
            SaveFieldWorld();
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && worldSavesReady;
        bool auto = Toggle(new Rect(234, 468, 177, 34), "Save on exit", "", saveOnExit.Value);
        if (auto != saveOnExit.Value)
            saveOnExit.Value = auto;
        GUI.enabled = enabled;
    }

    private bool SaveOnQuit()
    {
        SaveBeforeLeaving();
        return true;
    }

    [HarmonyPatch(typeof(GameManager), "LeaveGame")]
    [HarmonyPrefix]
    private static void SaveOnLeave()
    {
        if (instance != null)
            instance.SaveBeforeLeaving();
    }

    private void SaveBeforeLeaving()
    {
        if (!saveOnExit.Value || savedWhileLeaving || !worldSavesReady || !IsSoloGame() || !HasLivingPlayer())
            return;
        try
        {
            savedWhileLeaving = WriteWorldSave();
            if (savedWhileLeaving)
                Logger.LogInfo("Saved solo world on exit.");
        }
        catch (Exception error)
        {
            Logger.LogError("Could not save world on exit: " + error);
        }
    }

    private void SaveFieldWorld()
    {
        if (!worldSavesReady || !IsSoloGame() || !HasLivingPlayer())
            return;

        try
        {
            message = WriteWorldSave() ? "World saved. Use Load Save in the solo lobby to resume." :
                "Wait for the world to finish loading and save before leaving the island.";
        }
        catch (Exception error)
        {
            Logger.LogError("World save failed: " + error);
            message = "World save failed. See the BepInEx log for details.";
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool WriteWorldSave()
    {
        if (MuckSaveGame.World.isLeavingIsland || (Boat.Instance != null && Boat.Instance.status == Boat.BoatStatus.LeftIsland))
            return false;
        if (!MuckSaveGame.World.doSave || string.IsNullOrEmpty(MuckSaveGame.LoadManager.selectedSavePath))
            return false;

        string path = MuckSaveGame.LoadManager.selectedSavePath;
        // A fresh run using the same seed gets its own file.
        if (worldSavePath != path && File.Exists(path))
            path = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) +
                "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mucksave");

        string staged = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            MuckSaveGame.SaveSystem.Save(staged);
            if (File.Exists(path))
                File.Replace(staged, path, null);
            else
                File.Move(staged, path);
            MuckSaveGame.LoadManager.selectedSavePath = worldSavePath = path;
        }
        finally
        {
            File.Delete(staged);
        }
        return true;
    }

    private sealed class WaypointSaveData : MuckSaveGame.ISaveDataManager
    {
        private readonly SoloMenu owner;
        private List<NamedWaypoint> loaded;

        public WaypointSaveData(SoloMenu owner)
        {
            this.owner = owner;
        }

        public string Name { get { return PluginId; } }

        public MuckSaveGame.ISaveData GetSaveData()
        {
            var xml = new XElement("Waypoints");
            if (IsSoloGame())
            {
                foreach (NamedWaypoint point in owner.waypoints)
                {
                    xml.Add(new XElement("Waypoint",
                        new XAttribute("name", point.Name),
                        new XAttribute("x", point.Position.x),
                        new XAttribute("y", point.Position.y),
                        new XAttribute("z", point.Position.z)));
                }
            }
            return new WaypointXml(xml);
        }

        public void LoadXml(XElement xml)
        {
            loaded = new List<NamedWaypoint>();
            XElement list = xml.Element("Waypoints");
            if (list == null)
                return;

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (XElement element in list.Elements("Waypoint"))
            {
                if (loaded.Count >= WaypointLimit)
                    break;
                string name = ((string)element.Attribute("name") ?? "").Trim();
                if (name.Length == 0 || name.Length > 28)
                    continue;
                try
                {
                    float? x = (float?)element.Attribute("x");
                    float? y = (float?)element.Attribute("y");
                    float? z = (float?)element.Attribute("z");
                    if (Finite(x) && Finite(y) && Finite(z) && names.Add(name))
                        loaded.Add(new NamedWaypoint { Name = name, Position = new Vector3(x.Value, y.Value, z.Value) });
                }
                catch (FormatException)
                {
                    // Ignore a malformed custom marker without discarding the base game save.
                }
            }
        }

        private static bool Finite(float? value)
        {
            return value.HasValue && !float.IsNaN(value.Value) && !float.IsInfinity(value.Value);
        }

        public void ApplyLoadedData()
        {
            owner.worldSavePath = MuckSaveGame.LoadManager.selectedSavePath;
            owner.pendingWaypoints = loaded;
            loaded = null;
        }

        public void Unload()
        {
            owner.pendingWaypoints = null;
            owner.ResetFieldWorld();
            loaded = null;
        }
    }

    private sealed class WaypointXml : MuckSaveGame.ISaveData
    {
        private readonly XElement data;

        public WaypointXml(XElement data)
        {
            this.data = data;
        }

        public void SaveXml(XElement xml)
        {
            xml.Add(data);
        }
    }
}
