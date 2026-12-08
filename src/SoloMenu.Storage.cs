using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class SoloMenu
{
    private const int WaypointLimit = 24;
    private const int WaypointPageSize = 4;
    private readonly List<NamedWaypoint> waypoints = new List<NamedWaypoint>();
    private string waypointName = "";
    private int waypointPage;
    private NamedWaypoint selectedWaypoint;
    private bool fieldWorldActive;
    private Map fieldMap;
    private Map.MapMarker storageMarker;
    private Chest pinnedChest;
    private string storageQuery = "";
    private int storagePage;
    private readonly List<StorageMatch> storageMatches = new List<StorageMatch>();

    private sealed class NamedWaypoint
    {
        public string Name;
        public Vector3 Position;
        public Transform Anchor;
        public Map.MapMarker Marker;
    }

    private sealed class StorageMatch
    {
        public int Id;
        public Chest Chest;
        public long Count;
        public string Item;
        public float Distance;
    }

    private void SyncFieldMap()
    {
        if (fieldMap != Map.Instance)
        {
            ClearMapPins();
            fieldMap = Map.Instance;
        }
        if (!HasFieldMap())
            return;

        foreach (NamedWaypoint point in waypoints)
        {
            if (point.Marker != null)
                continue;
            point.Anchor = new GameObject("Field Kit waypoint").transform;
            point.Anchor.position = point.Position;
            point.Marker = fieldMap.AddMarker(point.Anchor, Map.MarkerType.Ping, null,
                new Color(.36f, .95f, .66f), point.Name, .85f);
            var label = point.Marker.marker.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (label != null)
                label.richText = false;
        }
        if (storageMarker != null && pinnedChest == null)
            ClearStoragePin();
    }

    private bool HasFieldMap()
    {
        return fieldMap != null && fieldMap.mapTextureMaterial != null && fieldMap.mapTextureMaterial.mainTexture != null;
    }

    private void ClearStoragePin()
    {
        if (fieldMap != null && storageMarker != null)
            fieldMap.RemoveMarker(storageMarker);
        storageMarker = null;
        pinnedChest = null;
    }

    private void RemoveWaypointPin(NamedWaypoint point)
    {
        if (fieldMap != null && point.Marker != null)
            fieldMap.RemoveMarker(point.Marker);
        if (point.Anchor != null)
            Destroy(point.Anchor.gameObject);
        point.Marker = null;
        point.Anchor = null;
    }

    private void ClearMapPins()
    {
        ClearStoragePin();
        foreach (NamedWaypoint point in waypoints)
            RemoveWaypointPin(point);
    }

    private void ResetFieldWorld()
    {
        ClearMapPins();
        fieldMap = null;
        fieldWorldActive = false;
        savedWhileLeaving = false;
        worldSavePath = null;
        selectedWaypoint = null;
        waypoint = null;
        waypointPage = 0;
        waypointName = "";
        waypoints.Clear();
        storageMatches.Clear();
        storageQuery = "";
        storagePage = 0;
    }

    private void DrawWaypoints()
    {
        Card(new Rect(580, 112, 352, 410), "Named waypoints");
        waypointName = Field(new Rect(596, 153, 212, 34), waypointName, 28, "waypointName", false);
        if (EnabledButton(new Rect(816, 153, 100, 34), "Mark here", true, waypointName.Trim().Length != 0))
            SaveWaypoint();

        if (waypoints.Count == 0)
            GUI.Label(new Rect(596, 204, 320, 45), "Name a dry spot such as Camp, Mine or Ship.", wrappedSmall);

        for (int i = 0; i < WaypointPageSize && waypointPage * WaypointPageSize + i < waypoints.Count; i++)
        {
            NamedWaypoint point = waypoints[waypointPage * WaypointPageSize + i];
            if (Button(new Rect(596, 198 + i * 36, 320, 32), point.Name, selectedWaypoint == point))
            {
                selectedWaypoint = point;
                waypoint = point.Position;
            }
        }

        int pages = Mathf.Max(1, (waypoints.Count + WaypointPageSize - 1) / WaypointPageSize);
        if (EnabledButton(new Rect(596, 347, 65, 30), "Prev", false, waypointPage > 0))
            waypointPage--;
        if (EnabledButton(new Rect(851, 347, 65, 30), "Next", false, waypointPage + 1 < pages))
            waypointPage++;
        GUI.Label(new Rect(674, 347, 173, 30), string.Format("{0} / {1}    ({2} marks)", waypointPage + 1, pages, waypoints.Count), small);
        if (selectedWaypoint != null)
            GUI.Label(new Rect(596, 383, 320, 27), string.Format("X {0:0}   Y {1:0}   Z {2:0}",
                selectedWaypoint.Position.x, selectedWaypoint.Position.y, selectedWaypoint.Position.z), small);
        if (EnabledButton(new Rect(596, 423, 152, 34), "Return", true, selectedWaypoint != null))
            ReturnToWaypoint();
        if (EnabledButton(new Rect(758, 423, 158, 34), "Remove", false, selectedWaypoint != null))
        {
            RemoveWaypointPin(selectedWaypoint);
            waypoints.Remove(selectedWaypoint);
            selectedWaypoint = null;
            waypoint = null;
            waypointPage = Mathf.Min(waypointPage, Mathf.Max(0, (waypoints.Count - 1) / WaypointPageSize));
            message = "Waypoint removed.";
        }
        GUI.Label(new Rect(596, 469, 320, 32), "Green pins appear on the game map.", wrappedSmall);
    }

    private void FindStorage(string query)
    {
        storageMatches.Clear();
        if (query.Length == 0 || ChestManager.Instance == null || ChestManager.Instance.chests == null)
            return;

        Vector3 player = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform.position : Vector3.zero;
        foreach (var entry in ChestManager.Instance.chests)
        {
            Chest chest = entry.Value;
            if (chest == null || chest.cells == null || !chest.isActiveAndEnabled)
                continue;
            long count = 0;
            string name = null;
            foreach (InventoryItem stack in chest.cells)
            {
                if (stack == null || stack.amount <= 0 ||
                    stack.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                name = name == null || name == stack.name ? stack.name : "Matching items";
                count += stack.amount;
            }
            if (count > 0)
                storageMatches.Add(new StorageMatch { Id = entry.Key, Chest = chest, Count = count, Item = name,
                    Distance = Vector3.Distance(player, chest.transform.position) });
        }
        storageMatches.Sort((left, right) =>
        {
            int order = left.Distance.CompareTo(right.Distance);
            return order == 0 ? left.Id.CompareTo(right.Id) : order;
        });
    }

    private void PinStorage(StorageMatch match)
    {
        SyncFieldMap();
        if (!HasFieldMap() || match.Chest == null)
            return;
        ClearStoragePin();
        pinnedChest = match.Chest;
        storageMarker = fieldMap.AddMarker(pinnedChest.transform, Map.MarkerType.Ping, null,
            new Color(1f, .69f, .32f), "Storage #" + match.Id, 1.1f);
        OtherInput input = menuInput;
        CloseMenu();
        if (input != null && input.paused)
            input.Unpause();
        if (!fieldMap.active)
            fieldMap.ToggleMap();
        Vector3 position = fieldMap.map.InverseTransformPoint(storageMarker.marker.position);
        Vector3 offset = fieldMap.map.localScale.x * position;
        fieldMap.map.localPosition = new Vector3(-offset.x, -offset.y, fieldMap.map.localPosition.z);
    }

    private void DrawStorage()
    {
        Heading("Storage", "Find items in world containers and pin their location.");
        Card(new Rect(218, 112, 714, 415), "Container search");
        string entered = Field(new Rect(234, 151, 482, 34), storageQuery, 64, "storageQuery", false);
        if (entered != storageQuery)
        {
            storageQuery = entered;
            storagePage = 0;
        }
        if (EnabledButton(new Rect(727, 151, 189, 34), "Clear map pin", false, storageMarker != null))
            ClearStoragePin();

        string query = storageQuery.Trim();
        FindStorage(query);
        const int rows = 5;
        int pages = Mathf.Max(1, (storageMatches.Count + rows - 1) / rows);
        storagePage = Mathf.Min(storagePage, pages - 1);
        if (storageMatches.Count == 0)
            GUI.Label(new Rect(234, 207, 682, 37), query.Length == 0 ?
                "Enter an item name, such as Iron Bar." : "No containers contain this item.", body);

        for (int i = 0; i < rows && storagePage * rows + i < storageMatches.Count; i++)
        {
            StorageMatch match = storageMatches[storagePage * rows + i];
            float y = 199 + i * 48;
            Paint(new Rect(234, y, 682, 42), smallRound, Panel);
            GUI.Label(new Rect(247, y, 316, 42), match.Item + "  ×" + match.Count, body);
            GUI.Label(new Rect(563, y, 210, 42), string.Format("#{0}   •   {1:0} m", match.Id, match.Distance), small);
            if (EnabledButton(new Rect(777, y + 4, 129, 34), "Show on map", false, HasFieldMap(), ActionArt.Blueprint))
                PinStorage(match);
        }

        if (EnabledButton(new Rect(234, 466, 91, 33), "Prev", false, storagePage > 0))
            storagePage--;
        if (EnabledButton(new Rect(825, 466, 91, 33), "Next", false, storagePage + 1 < pages))
            storagePage++;
        GUI.Label(new Rect(345, 466, 461, 33), string.Format("{0} containers   •   Page {1} / {2}",
            storageMatches.Count, storagePage + 1, pages), small);
    }
}
