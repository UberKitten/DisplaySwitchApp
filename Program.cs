using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;

class DisplaySwitch
{
    #region Constants

    const uint QDC_ALL_PATHS = 0x00000001;
    const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;
    const uint QDC_DATABASE_CURRENT = 0x00000004;

    // SetDisplayConfig flags
    const uint SDC_TOPOLOGY_INTERNAL = 0x00000001;
    const uint SDC_TOPOLOGY_CLONE = 0x00000002;
    const uint SDC_TOPOLOGY_EXTEND = 0x00000004;
    const uint SDC_TOPOLOGY_EXTERNAL = 0x00000008;
    const uint SDC_TOPOLOGY_SUPPLIED = 0x00000010;
    const uint SDC_USE_SUPPLIED_DISPLAY_CONFIG = 0x00000020;
    const uint SDC_VALIDATE = 0x00000040;
    const uint SDC_APPLY = 0x00000080;
    const uint SDC_NO_OPTIMIZATION = 0x00000100;
    const uint SDC_SAVE_TO_DATABASE = 0x00000200;
    const uint SDC_ALLOW_CHANGES = 0x00000400;
    const uint SDC_PATH_PERSIST_IF_REQUIRED = 0x00000800;
    const uint SDC_FORCE_MODE_ENUMERATION = 0x00001000;
    const uint SDC_ALLOW_PATH_ORDER_CHANGES = 0x00002000;

    const uint DISPLAYCONFIG_PATH_ACTIVE = 0x00000001;
    const uint DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE = 1;
    const uint DISPLAYCONFIG_MODE_INFO_TYPE_TARGET = 2;

    const uint DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;
    const uint DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME = 1;

    // Undocumented DPI scaling
    const int DISPLAYCONFIG_DEVICE_INFO_GET_DPI_SCALE = -3;
    const int DISPLAYCONFIG_DEVICE_INFO_SET_DPI_SCALE = -4;

    const uint DISPLAYCONFIG_SCANLINE_ORDERING_PROGRESSIVE = 1;
    const uint DISPLAYCONFIG_PIXELFORMAT_32BPP = 5;

    static readonly int[] DPI_VALS = { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 };

    #endregion

    #region Structs

    [StructLayout(LayoutKind.Sequential)]
    struct LUID
    {
        public uint LowPart;
        public int HighPart;
        public override bool Equals(object? obj) => obj is LUID l && LowPart == l.LowPart && HighPart == l.HighPart;
        public override int GetHashCode() => (int)LowPart ^ HighPart;
        public static bool operator ==(LUID a, LUID b) => a.Equals(b);
        public static bool operator !=(LUID a, LUID b) => !a.Equals(b);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_PATH_SOURCE_INFO
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_RATIONAL
    {
        public uint Numerator;
        public uint Denominator;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_PATH_TARGET_INFO
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint outputTechnology;
        public uint rotation;
        public uint scaling;
        public DISPLAYCONFIG_RATIONAL refreshRate;
        public uint scanLineOrdering;
        public int targetAvailable;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_PATH_INFO
    {
        public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
        public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
        public uint flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_2DREGION
    {
        public uint cx;
        public uint cy;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_VIDEO_SIGNAL_INFO
    {
        public ulong pixelRate;
        public DISPLAYCONFIG_RATIONAL hSyncFreq;
        public DISPLAYCONFIG_RATIONAL vSyncFreq;
        public DISPLAYCONFIG_2DREGION activeSize;
        public DISPLAYCONFIG_2DREGION totalSize;
        public uint videoStandard;
        public uint scanLineOrdering;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_TARGET_MODE
    {
        public DISPLAYCONFIG_VIDEO_SIGNAL_INFO targetVideoSignalInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct POINTL
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_SOURCE_MODE
    {
        public uint width;
        public uint height;
        public uint pixelFormat;
        public POINTL position;
    }

    [StructLayout(LayoutKind.Explicit)]
    struct DISPLAYCONFIG_MODE_INFO
    {
        [FieldOffset(0)] public uint infoType;
        [FieldOffset(4)] public uint id;
        [FieldOffset(8)] public LUID adapterId;
        [FieldOffset(16)] public DISPLAYCONFIG_TARGET_MODE targetMode;
        [FieldOffset(16)] public DISPLAYCONFIG_SOURCE_MODE sourceMode;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
    {
        public uint type;
        public uint size;
        public LUID adapterId;
        public uint id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string viewGdiDeviceName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DISPLAYCONFIG_TARGET_DEVICE_NAME
    {
        public uint type;
        public uint size;
        public LUID adapterId;
        public uint id;
        public uint connectorInstance;
        public uint flags;
        public uint outputTechnology;
        public ushort edidManufactureId;
        public ushort edidProductCodeId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string monitorFriendlyDeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string monitorDevicePath;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_GET_DPI
    {
        public int type;
        public uint size;
        public LUID adapterId;
        public uint id;
        public int minRelativeScale;
        public int curRelativeScale;
        public int maxRelativeScale;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DISPLAYCONFIG_SET_DPI
    {
        public int type;
        public uint size;
        public LUID adapterId;
        public uint id;
        public int relativeScale;
    }

    #endregion

    #region Native Methods

    [DllImport("user32.dll")]
    static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

    [DllImport("user32.dll")]
    static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements,
        [In, Out] DISPLAYCONFIG_PATH_INFO[] pathArray, ref uint numModeInfoArrayElements,
        [In, Out] DISPLAYCONFIG_MODE_INFO[] modeArray, IntPtr currentTopologyId);

    [DllImport("user32.dll")]
    static extern int SetDisplayConfig(uint numPathArrayElements,
        [In] DISPLAYCONFIG_PATH_INFO[]? pathArray, uint numModeInfoArrayElements,
        [In] DISPLAYCONFIG_MODE_INFO[]? modeArray, uint flags);

    [DllImport("user32.dll")]
    static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME requestPacket);

    [DllImport("user32.dll")]
    static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME requestPacket);

    [DllImport("user32.dll")]
    static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_GET_DPI requestPacket);

    [DllImport("user32.dll")]
    static extern int DisplayConfigSetDeviceInfo(ref DISPLAYCONFIG_SET_DPI requestPacket);

    #endregion

    #region Caches & Helpers

    static Dictionary<(LUID, uint), string> sourceNameCache = new();
    static Dictionary<(LUID, uint), string> targetNameCache = new();

    static string GetSourceName(LUID adapterId, uint sourceId)
    {
        var key = (adapterId, sourceId);
        if (sourceNameCache.TryGetValue(key, out var cached)) return cached;

        var name = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
        name.type = DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME;
        name.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SOURCE_DEVICE_NAME>();
        name.adapterId = adapterId;
        name.id = sourceId;
        int err = DisplayConfigGetDeviceInfo(ref name);
        string result = (err == 0) ? name.viewGdiDeviceName : $"(source {sourceId})";
        sourceNameCache[key] = result;
        return result;
    }

    static string GetTargetName(LUID adapterId, uint targetId)
    {
        var key = (adapterId, targetId);
        if (targetNameCache.TryGetValue(key, out var cached)) return cached;

        var name = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
        name.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
        name.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_TARGET_DEVICE_NAME>();
        name.adapterId = adapterId;
        name.id = targetId;
        int err = DisplayConfigGetDeviceInfo(ref name);
        string result = (err == 0 && !string.IsNullOrEmpty(name.monitorFriendlyDeviceName))
            ? name.monitorFriendlyDeviceName.Trim('\0')
            : $"(target {targetId})";
        targetNameCache[key] = result;
        return result;
    }

    static bool MatchesName(string srcName, string tgtName, string searchName)
    {
        return srcName.Equals(searchName, StringComparison.OrdinalIgnoreCase) ||
               tgtName.IndexOf(searchName, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static (int current, int recommended, int min, int max) GetDpiInfo(LUID adapterId, uint sourceId)
    {
        var getDpi = new DISPLAYCONFIG_GET_DPI();
        getDpi.type = DISPLAYCONFIG_DEVICE_INFO_GET_DPI_SCALE;
        getDpi.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_GET_DPI>();
        getDpi.adapterId = adapterId;
        getDpi.id = sourceId;
        int err = DisplayConfigGetDeviceInfo(ref getDpi);
        if (err != 0) return (-1, -1, -1, -1);

        int recommendedIdx = -getDpi.minRelativeScale;
        int currentIdx = recommendedIdx + getDpi.curRelativeScale;
        int maxIdx = recommendedIdx + getDpi.maxRelativeScale;

        int currentPct = (currentIdx >= 0 && currentIdx < DPI_VALS.Length) ? DPI_VALS[currentIdx] : -1;
        int recommendedPct = (recommendedIdx >= 0 && recommendedIdx < DPI_VALS.Length) ? DPI_VALS[recommendedIdx] : -1;
        int minPct = DPI_VALS[0];
        int maxPct = (maxIdx >= 0 && maxIdx < DPI_VALS.Length) ? DPI_VALS[maxIdx] : -1;

        return (currentPct, recommendedPct, minPct, maxPct);
    }

    #endregion

    static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("DisplaySwitch v6 - CCD-based display configuration");
            Console.WriteLine();
            Console.WriteLine("Usage:");
            Console.WriteLine("  DisplaySwitch list                        - List all displays + DPI");
            Console.WriteLine("  DisplaySwitch extend <name> [name2] ...   - Enable displays in extend mode");
            Console.WriteLine("  DisplaySwitch clone <name> [name2] ...    - Enable displays in clone mode");
            Console.WriteLine("  DisplaySwitch only <name>                 - Enable single display only");
            Console.WriteLine("  DisplaySwitch primary <name>              - Set primary display");
            Console.WriteLine("  DisplaySwitch dpi <name> <percent>        - Set DPI scaling");
            Console.WriteLine("  DisplaySwitch getdpi                      - Show DPI for active displays");
            Console.WriteLine("  DisplaySwitch mirror <mirror> <primary>   - Mirror: make <mirror> clone <primary>'s source");
            Console.WriteLine();
            Console.WriteLine("Names: GDI names (\\\\.\\DISPLAY2) or monitor names (LS49AG95, 65R617, VDD)");
            return 0;
        }

        string action = args[0].ToLower();

        // Query current active paths
        uint pathCount, modeCount;
        int err = GetDisplayConfigBufferSizes(QDC_ALL_PATHS, out pathCount, out modeCount);
        if (err != 0) { Console.Error.WriteLine($"GetDisplayConfigBufferSizes failed: {err}"); return 1; }

        var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
        var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
        err = QueryDisplayConfig(QDC_ALL_PATHS, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
        if (err != 0) { Console.Error.WriteLine($"QueryDisplayConfig failed: {err}"); return 1; }

        Array.Resize(ref paths, (int)pathCount);
        Array.Resize(ref modes, (int)modeCount);

        // ========== LIST ==========
        if (action == "list")
        {
            Console.WriteLine($"Paths: {pathCount}, Modes: {modeCount}");
            Console.WriteLine();
            var shownSources = new HashSet<(LUID, uint)>();

            for (int i = 0; i < pathCount; i++)
            {
                var p = paths[i];
                bool active = (p.flags & DISPLAYCONFIG_PATH_ACTIVE) != 0;
                string srcName = GetSourceName(p.sourceInfo.adapterId, p.sourceInfo.id);
                string tgtName = GetTargetName(p.targetInfo.adapterId, p.targetInfo.id);
                bool available = p.targetInfo.targetAvailable != 0;

                if (active || available)
                {
                    Console.WriteLine($"[{i}] {(active ? "ACTIVE" : "inactive")} src={srcName} -> tgt=\"{tgtName}\" available={available}");

                    if (active && p.sourceInfo.modeInfoIdx < modeCount && p.sourceInfo.modeInfoIdx != 0xFFFFFFFF)
                    {
                        var mode = modes[p.sourceInfo.modeInfoIdx];
                        if (mode.infoType == DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE)
                            Console.WriteLine($"     source: {mode.sourceMode.width}x{mode.sourceMode.height} pos=({mode.sourceMode.position.x},{mode.sourceMode.position.y})");
                    }
                    if (active && p.targetInfo.modeInfoIdx < modeCount && p.targetInfo.modeInfoIdx != 0xFFFFFFFF)
                    {
                        var mode = modes[p.targetInfo.modeInfoIdx];
                        if (mode.infoType == DISPLAYCONFIG_MODE_INFO_TYPE_TARGET)
                        {
                            var sig = mode.targetMode.targetVideoSignalInfo;
                            double refresh = sig.vSyncFreq.Denominator > 0 ? (double)sig.vSyncFreq.Numerator / sig.vSyncFreq.Denominator : 0;
                            Console.WriteLine($"     target: {sig.activeSize.cx}x{sig.activeSize.cy} @ {refresh:F1}Hz");
                        }
                    }

                    if (active)
                    {
                        var sourceKey = (p.sourceInfo.adapterId, p.sourceInfo.id);
                        if (!shownSources.Contains(sourceKey))
                        {
                            shownSources.Add(sourceKey);
                            var dpi = GetDpiInfo(p.sourceInfo.adapterId, p.sourceInfo.id);
                            if (dpi.current > 0)
                                Console.WriteLine($"     dpi: {dpi.current}% (recommended={dpi.recommended}%)");
                        }
                    }
                }
            }
            return 0;
        }

        // ========== EXTEND (multi-display) ==========
        if (action == "extend" && args.Length >= 2)
        {
            var wantNames = new List<string>();
            for (int a = 1; a < args.Length; a++) wantNames.Add(args[a]);
            return ApplyExtendTopology(paths, modes, wantNames);
        }

        // ========== ONLY (single display) ==========
        if (action == "only" && args.Length >= 2)
        {
            // For single display, just enable that one
            var wantNames = new List<string> { args[1] };
            return ApplyExtendTopology(paths, modes, wantNames);
        }

        // ========== CLONE ==========
        if (action == "clone" && args.Length >= 2)
        {
            return ApplyCloneTopology(paths, args.Skip(1).ToArray());
        }

        // ========== PRIMARY ==========
        if (action == "primary" && args.Length >= 2)
        {
            string primaryName = args[1];
            return SetPrimaryDisplay(paths, modes, primaryName);
        }

        // ========== MIRROR ==========
        if (action == "mirror" && args.Length >= 3)
        {
            return MirrorDisplay(paths, modes, args[1], args[2]);
        }

        // ========== GETDPI ==========
        if (action == "getdpi")
        {
            var shownSources = new HashSet<(LUID, uint)>();
            for (int i = 0; i < pathCount; i++)
            {
                if ((paths[i].flags & DISPLAYCONFIG_PATH_ACTIVE) == 0) continue;
                var sourceKey = (paths[i].sourceInfo.adapterId, paths[i].sourceInfo.id);
                if (shownSources.Contains(sourceKey)) continue;
                shownSources.Add(sourceKey);

                string srcName = GetSourceName(paths[i].sourceInfo.adapterId, paths[i].sourceInfo.id);
                string tgtName = GetTargetName(paths[i].targetInfo.adapterId, paths[i].targetInfo.id);
                var dpi = GetDpiInfo(paths[i].sourceInfo.adapterId, paths[i].sourceInfo.id);
                Console.WriteLine($"{srcName} -> {tgtName}: {dpi.current}% (recommended={dpi.recommended}%)");
            }
            return 0;
        }

        // ========== DPI ==========
        if (action == "dpi" && args.Length >= 3)
        {
            string displayName = args[1];
            if (!int.TryParse(args[2], out int targetPercent))
            {
                Console.Error.WriteLine($"Invalid percentage: {args[2]}");
                return 1;
            }

            for (int i = 0; i < pathCount; i++)
            {
                if ((paths[i].flags & DISPLAYCONFIG_PATH_ACTIVE) == 0) continue;

                string srcName = GetSourceName(paths[i].sourceInfo.adapterId, paths[i].sourceInfo.id);
                string tgtName = GetTargetName(paths[i].targetInfo.adapterId, paths[i].targetInfo.id);

                if (!MatchesName(srcName, tgtName, displayName)) continue;

                var dpi = GetDpiInfo(paths[i].sourceInfo.adapterId, paths[i].sourceInfo.id);
                Console.WriteLine($"{srcName} -> {tgtName}: currently {dpi.current}%");

                if (dpi.current == targetPercent)
                {
                    Console.WriteLine($"Already at {targetPercent}%");
                    return 0;
                }

                // Calculate relative scale
                int recommendedIdx = Array.IndexOf(DPI_VALS, dpi.recommended);
                int targetIdx = Array.IndexOf(DPI_VALS, targetPercent);
                if (targetIdx < 0)
                {
                    Console.Error.WriteLine($"Unsupported DPI: {targetPercent}%. Valid: {string.Join(", ", DPI_VALS)}");
                    return 1;
                }
                int relativeScale = targetIdx - recommendedIdx;

                var setDpi = new DISPLAYCONFIG_SET_DPI();
                setDpi.type = DISPLAYCONFIG_DEVICE_INFO_SET_DPI_SCALE;
                setDpi.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SET_DPI>();
                setDpi.adapterId = paths[i].sourceInfo.adapterId;
                setDpi.id = paths[i].sourceInfo.id;
                setDpi.relativeScale = relativeScale;

                int result = DisplayConfigSetDeviceInfo(ref setDpi);
                if (result != 0)
                {
                    Console.Error.WriteLine($"SetDpiScale failed: {result}");
                    return 1;
                }

                var newDpi = GetDpiInfo(paths[i].sourceInfo.adapterId, paths[i].sourceInfo.id);
                Console.WriteLine($"OK - set to {newDpi.current}%");
                return 0;
            }

            Console.Error.WriteLine($"Display not found: {displayName}");
            return 1;
        }

        Console.Error.WriteLine($"Unknown action: {action}");
        return 1;
    }

    /// <summary>
    /// Apply an extend topology with specified displays.
    /// Uses SDC_TOPOLOGY_SUPPLIED to let Windows choose modes from its database.
    /// Each display gets a unique source ID for proper extend behavior.
    /// </summary>
    static int ApplyExtendTopology(DISPLAYCONFIG_PATH_INFO[] allPaths, DISPLAYCONFIG_MODE_INFO[] allModes, List<string> wantNames)
    {
        // Step 1: For each wanted display, collect ALL available paths (candidate source→target combos)
        var candidatesPerDisplay = new List<(string wantName, uint targetId, List<(int pathIdx, LUID adapterId, uint sourceId, bool isActive)> paths)>();

        foreach (var wantName in wantNames)
        {
            uint? matchedTargetId = null;
            var candidates = new List<(int pathIdx, LUID adapterId, uint sourceId, bool isActive)>();

            for (int i = 0; i < allPaths.Length; i++)
            {
                var p = allPaths[i];
                if (p.targetInfo.targetAvailable == 0) continue;

                string srcName = GetSourceName(p.sourceInfo.adapterId, p.sourceInfo.id);
                string tgtName = GetTargetName(p.targetInfo.adapterId, p.targetInfo.id);

                if (!MatchesName(srcName, tgtName, wantName)) continue;

                // Lock to first matching target ID to avoid cross-matching
                if (matchedTargetId == null) matchedTargetId = p.targetInfo.id;
                if (p.targetInfo.id != matchedTargetId) continue;

                bool isActive = (p.flags & DISPLAYCONFIG_PATH_ACTIVE) != 0;
                candidates.Add((i, p.sourceInfo.adapterId, p.sourceInfo.id, isActive));
            }

            if (candidates.Count == 0)
            {
                Console.Error.WriteLine($"Display not found: {wantName}");
                return 1;
            }

            candidatesPerDisplay.Add((wantName, matchedTargetId!.Value, candidates));
        }

        // Step 2: Greedily assign unique sources. Process in order (first = primary).
        // For each display, prefer the active path if its source is still free; otherwise pick any free source.
        var selectedPaths = new List<(DISPLAYCONFIG_PATH_INFO path, string tgtName)>();
        var usedSources = new HashSet<(LUID, uint)>();

        foreach (var (wantName, targetId, candidates) in candidatesPerDisplay)
        {
            // Sort: active paths first, then by source ID for determinism
            var sorted = candidates.OrderByDescending(c => c.isActive).ThenBy(c => c.sourceId).ToList();

            (int pathIdx, LUID adapterId, uint sourceId, bool isActive)? chosen = null;

            // First pass: prefer active path with unused source
            foreach (var c in sorted)
            {
                if (c.isActive && !usedSources.Contains((c.adapterId, c.sourceId)))
                {
                    chosen = c;
                    break;
                }
            }

            // Second pass: any path with unused source
            if (chosen == null)
            {
                foreach (var c in sorted)
                {
                    if (!usedSources.Contains((c.adapterId, c.sourceId)))
                    {
                        chosen = c;
                        break;
                    }
                }
            }

            if (chosen == null)
            {
                // All sources taken — shouldn't happen with valid GPU config
                Console.Error.WriteLine($"No available source for {wantName} — all sources in use!");
                return 1;
            }

            var ch = chosen.Value;
            usedSources.Add((ch.adapterId, ch.sourceId));
            string tgtName = GetTargetName(allPaths[ch.pathIdx].targetInfo.adapterId, targetId);
            selectedPaths.Add((allPaths[ch.pathIdx], tgtName));
        }

        if (selectedPaths.Count == 0)
        {
            Console.Error.WriteLine("No displays selected!");
            return 1;
        }

        var newPaths = new List<DISPLAYCONFIG_PATH_INFO>();

        // Log what we're doing
        for (int i = 0; i < selectedPaths.Count; i++)
        {
            var (origPath, tgtName) = selectedPaths[i];
            bool wasActive = (origPath.flags & DISPLAYCONFIG_PATH_ACTIVE) != 0;
            string srcName = GetSourceName(origPath.sourceInfo.adapterId, origPath.sourceInfo.id);
            string primary = (i == 0) ? " [PRIMARY]" : "";
            Console.WriteLine($"  EXTEND: {srcName} -> {tgtName} (was {(wasActive ? "active" : "inactive")}){primary}");
        }

        // Log what we're disabling
        for (int i = 0; i < allPaths.Length; i++)
        {
            if ((allPaths[i].flags & DISPLAYCONFIG_PATH_ACTIVE) == 0) continue;
            string srcName = GetSourceName(allPaths[i].sourceInfo.adapterId, allPaths[i].sourceInfo.id);
            string tgtName = GetTargetName(allPaths[i].targetInfo.adapterId, allPaths[i].targetInfo.id);
            bool isSelected = selectedPaths.Any(sp => sp.path.targetInfo.id == allPaths[i].targetInfo.id);
            if (!isSelected)
            {
                Console.WriteLine($"  DISABLE: {srcName} -> {tgtName}");
            }
        }

        // Create new paths
        foreach (var (origPath, _) in selectedPaths)
        {
            var newPath = origPath;
            newPath.flags = DISPLAYCONFIG_PATH_ACTIVE;
            newPath.sourceInfo.modeInfoIdx = 0xFFFFFFFF;  // Let Windows choose
            newPath.targetInfo.modeInfoIdx = 0xFFFFFFFF;  // Let Windows choose
            newPaths.Add(newPath);
        }

        Console.WriteLine($"Applying: {newPaths.Count} paths (topology-supplied, extend)");

        // Use SDC_TOPOLOGY_SUPPLIED - this tells Windows:
        // "Use these exact paths, but look up modes from your database"
        // Combined with SDC_ALLOW_PATH_ORDER_CHANGES to handle path ordering flexibility
        uint flags = SDC_APPLY | SDC_TOPOLOGY_SUPPLIED | SDC_ALLOW_PATH_ORDER_CHANGES;

        int result = SetDisplayConfig((uint)newPaths.Count, newPaths.ToArray(), 0, null, flags);

        if (result != 0)
        {
            Console.Error.WriteLine($"SetDisplayConfig failed: {result} (0x{result:X})");

            // Check if all selected displays are currently active with mode data.
            // If so, we can use SDC_USE_SUPPLIED_DISPLAY_CONFIG with their real modes.
            bool allHaveModes = selectedPaths.All(sp =>
            {
                var p = sp.path;
                bool active = (p.flags & DISPLAYCONFIG_PATH_ACTIVE) != 0;
                bool hasSrcMode = p.sourceInfo.modeInfoIdx < allModes.Length && p.sourceInfo.modeInfoIdx != 0xFFFFFFFF;
                bool hasTgtMode = p.targetInfo.modeInfoIdx < allModes.Length && p.targetInfo.modeInfoIdx != 0xFFFFFFFF;
                return active && hasSrcMode && hasTgtMode;
            });

            if (allHaveModes)
            {
                Console.WriteLine("Fallback: USE_SUPPLIED_DISPLAY_CONFIG with real mode data...");
                var fbPaths = new List<DISPLAYCONFIG_PATH_INFO>();
                var fbModes = new List<DISPLAYCONFIG_MODE_INFO>();

                int posX = 0;
                for (int i = 0; i < selectedPaths.Count; i++)
                {
                    var (origPath, tgtName) = selectedPaths[i];
                    var p = origPath;
                    p.flags = DISPLAYCONFIG_PATH_ACTIVE;

                    // Copy source mode, adjust position (first=primary at 0,0)
                    var srcMode = allModes[origPath.sourceInfo.modeInfoIdx];
                    srcMode.sourceMode.position.x = posX;
                    srcMode.sourceMode.position.y = 0;

                    // Copy target mode as-is
                    var tgtMode = allModes[origPath.targetInfo.modeInfoIdx];

                    p.sourceInfo.modeInfoIdx = (uint)fbModes.Count;
                    fbModes.Add(srcMode);
                    p.targetInfo.modeInfoIdx = (uint)fbModes.Count;
                    fbModes.Add(tgtMode);

                    fbPaths.Add(p);
                    posX += (int)srcMode.sourceMode.width;

                    string srcName = GetSourceName(origPath.sourceInfo.adapterId, origPath.sourceInfo.id);
                    Console.WriteLine($"    {srcName} -> {tgtName}: {srcMode.sourceMode.width}x{srcMode.sourceMode.height} pos=({srcMode.sourceMode.position.x},{srcMode.sourceMode.position.y})");
                }

                // SDC_SAVE_TO_DATABASE so future TOPOLOGY_SUPPLIED calls will find this combo
                uint fbFlags = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DATABASE;
                result = SetDisplayConfig((uint)fbPaths.Count, fbPaths.ToArray(),
                                           (uint)fbModes.Count, fbModes.ToArray(), fbFlags);
                if (result == 0)
                {
                    Console.WriteLine("Fallback succeeded (saved to DB for future use)");
                    return 0;
                }
                Console.Error.WriteLine($"Fallback with real modes failed: {result} (0x{result:X})");
            }
            else
            {
                Console.WriteLine("Not all selected displays are active with modes — cannot use real mode fallback");
            }

            // Last resort: blanket extend all displays, return exit code 2 so PS can retry.
            // After blanket extend, all displays will be active with mode data, so the
            // real-mode fallback above will work on the retry.
            Console.WriteLine("Blanket extending all displays — retry needed...");
            result = SetDisplayConfig(0, null, 0, null, SDC_APPLY | SDC_TOPOLOGY_EXTEND);
            if (result != 0)
            {
                Console.Error.WriteLine($"Blanket extend failed: {result}");
                return 1;
            }
            Console.WriteLine("All displays extended. Caller should retry as fresh process.");
            return 2;
        }

        Console.WriteLine("OK");
        return 0;
    }

    /// <summary>
    /// Apply clone topology - all displays show the same content
    /// </summary>
    static int ApplyCloneTopology(DISPLAYCONFIG_PATH_INFO[] allPaths, string[] displayNames)
    {
        // For clone, we just use SDC_TOPOLOGY_CLONE which Windows handles
        Console.WriteLine($"Cloning displays: {string.Join(", ", displayNames)}");

        // SDC_TOPOLOGY_CLONE applies the last known clone configuration
        int result = SetDisplayConfig(0, null, 0, null, SDC_APPLY | SDC_TOPOLOGY_CLONE);

        if (result != 0)
        {
            Console.Error.WriteLine($"SetDisplayConfig (clone) failed: {result}");
            return 1;
        }

        Console.WriteLine("OK (applied last known clone configuration)");
        return 0;
    }

    /// <summary>
    /// Set primary display by shifting all source positions
    /// </summary>
    static int SetPrimaryDisplay(DISPLAYCONFIG_PATH_INFO[] allPaths, DISPLAYCONFIG_MODE_INFO[] allModes, string primaryName)
    {
        // Find the target matching primaryName among active displays
        int primaryPathIdx = -1;
        for (int i = 0; i < allPaths.Length; i++)
        {
            if ((allPaths[i].flags & DISPLAYCONFIG_PATH_ACTIVE) == 0) continue;
            string srcName = GetSourceName(allPaths[i].sourceInfo.adapterId, allPaths[i].sourceInfo.id);
            string tgtName = GetTargetName(allPaths[i].targetInfo.adapterId, allPaths[i].targetInfo.id);
            if (MatchesName(srcName, tgtName, primaryName))
            {
                primaryPathIdx = i;
                break;
            }
        }

        if (primaryPathIdx < 0)
        {
            Console.Error.WriteLine($"Display not found or not active: {primaryName}");
            return 1;
        }

        // Get current active paths with their positions
        var activePaths = new List<(int idx, int x, int y, uint w, uint h)>();
        for (int i = 0; i < allPaths.Length; i++)
        {
            if ((allPaths[i].flags & DISPLAYCONFIG_PATH_ACTIVE) == 0) continue;
            var p = allPaths[i];
            int x = 0, y = 0;
            uint w = 1920, h = 1080;
            if (p.sourceInfo.modeInfoIdx < allModes.Length && p.sourceInfo.modeInfoIdx != 0xFFFFFFFF)
            {
                var m = allModes[p.sourceInfo.modeInfoIdx];
                if (m.infoType == DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE)
                {
                    x = m.sourceMode.position.x;
                    y = m.sourceMode.position.y;
                    w = m.sourceMode.width;
                    h = m.sourceMode.height;
                }
            }
            activePaths.Add((i, x, y, w, h));
        }

        var newPrimary = activePaths.First(p => p.idx == primaryPathIdx);

        if (newPrimary.x == 0 && newPrimary.y == 0)
        {
            Console.WriteLine("Already primary");
            return 0;
        }

        Console.WriteLine($"Setting {primaryName} as primary...");

        // Shift all positions so newPrimary is at (0,0)
        int shiftX = -newPrimary.x;
        int shiftY = -newPrimary.y;

        var newPaths = new List<DISPLAYCONFIG_PATH_INFO>();
        var newModes = new List<DISPLAYCONFIG_MODE_INFO>();

        foreach (var (idx, x, y, w, h) in activePaths)
        {
            var origPath = allPaths[idx];

            // Copy source mode with shifted position
            var sourceMode = new DISPLAYCONFIG_MODE_INFO();
            sourceMode.infoType = DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE;
            sourceMode.adapterId = origPath.sourceInfo.adapterId;
            sourceMode.id = origPath.sourceInfo.id;
            sourceMode.sourceMode.width = w;
            sourceMode.sourceMode.height = h;
            sourceMode.sourceMode.pixelFormat = DISPLAYCONFIG_PIXELFORMAT_32BPP;
            sourceMode.sourceMode.position.x = x + shiftX;
            sourceMode.sourceMode.position.y = y + shiftY;

            // Copy target mode from original
            DISPLAYCONFIG_MODE_INFO targetMode;
            if (origPath.targetInfo.modeInfoIdx < allModes.Length && origPath.targetInfo.modeInfoIdx != 0xFFFFFFFF)
            {
                targetMode = allModes[origPath.targetInfo.modeInfoIdx];
            }
            else
            {
                targetMode = new DISPLAYCONFIG_MODE_INFO();
                targetMode.infoType = DISPLAYCONFIG_MODE_INFO_TYPE_TARGET;
                targetMode.adapterId = origPath.targetInfo.adapterId;
                targetMode.id = origPath.targetInfo.id;
            }

            uint sourceModeIdx = (uint)newModes.Count;
            newModes.Add(sourceMode);
            uint targetModeIdx = (uint)newModes.Count;
            newModes.Add(targetMode);

            var newPath = origPath;
            newPath.sourceInfo.modeInfoIdx = sourceModeIdx;
            newPath.targetInfo.modeInfoIdx = targetModeIdx;
            newPaths.Add(newPath);
        }

        uint flags = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_SAVE_TO_DATABASE | SDC_ALLOW_CHANGES;
        int result = SetDisplayConfig((uint)newPaths.Count, newPaths.ToArray(),
                                       (uint)newModes.Count, newModes.ToArray(), flags);

        if (result != 0)
        {
            Console.Error.WriteLine($"SetDisplayConfig failed: {result}");
            return 1;
        }

        Console.WriteLine("OK");
        return 0;
    }

    /// <summary>
    /// Mirror one display onto another's source — makes mirrorName show the same content as primaryName.
    /// Both must already be active. The mirror display gets reassigned to share the primary's source ID
    /// (i.e., same GDI device), which is how Windows implements per-path cloning.
    ///
    /// IMPORTANT: We cannot simply mutate an active path's source ID — the DISPLAYCONFIG_PATH_INFO
    /// struct contains hardware-level routing info that must match the source→target combination.
    /// Instead, we search QDC_ALL_PATHS for the path that already has the desired source→target combo.
    ///
    /// For clone, the shared source mode must be a resolution that BOTH targets can accept.
    /// The primary's native resolution (e.g. 5120×1440) won't work if the mirror target
    /// doesn't support that resolution. We try multiple strategies in order.
    /// </summary>
    static int MirrorDisplay(DISPLAYCONFIG_PATH_INFO[] allPaths, DISPLAYCONFIG_MODE_INFO[] allModes, string mirrorName, string primaryName)
    {
        // Find active paths for both displays
        int primaryActiveIdx = -1, mirrorActiveIdx = -1;
        for (int i = 0; i < allPaths.Length; i++)
        {
            if ((allPaths[i].flags & DISPLAYCONFIG_PATH_ACTIVE) == 0) continue;
            string srcName = GetSourceName(allPaths[i].sourceInfo.adapterId, allPaths[i].sourceInfo.id);
            string tgtName = GetTargetName(allPaths[i].targetInfo.adapterId, allPaths[i].targetInfo.id);
            if (MatchesName(srcName, tgtName, primaryName) && primaryActiveIdx < 0) primaryActiveIdx = i;
            if (MatchesName(srcName, tgtName, mirrorName) && mirrorActiveIdx < 0) mirrorActiveIdx = i;
        }

        if (primaryActiveIdx < 0) { Console.Error.WriteLine($"Primary display not found or not active: {primaryName}"); return 1; }
        if (mirrorActiveIdx < 0) { Console.Error.WriteLine($"Mirror display not found or not active: {mirrorName}"); return 1; }

        var primaryPath = allPaths[primaryActiveIdx];
        var mirrorPath = allPaths[mirrorActiveIdx];

        string priSrc = GetSourceName(primaryPath.sourceInfo.adapterId, primaryPath.sourceInfo.id);
        string mirSrc = GetSourceName(mirrorPath.sourceInfo.adapterId, mirrorPath.sourceInfo.id);
        string priTgt = GetTargetName(primaryPath.targetInfo.adapterId, primaryPath.targetInfo.id);
        string mirTgt = GetTargetName(mirrorPath.targetInfo.adapterId, mirrorPath.targetInfo.id);

        if (primaryPath.sourceInfo.id == mirrorPath.sourceInfo.id &&
            primaryPath.sourceInfo.adapterId == mirrorPath.sourceInfo.adapterId)
        {
            Console.WriteLine($"Already mirroring: {mirTgt} shares source {priSrc} with {priTgt}");
            return 0;
        }

        Console.WriteLine($"Mirroring {mirTgt} ({mirSrc}) -> {priTgt}'s source ({priSrc})");

        // Find the HARDWARE path in allPaths that routes primary's source → mirror's target.
        int clonePathIdx = -1;
        for (int i = 0; i < allPaths.Length; i++)
        {
            var p = allPaths[i];
            if (p.sourceInfo.adapterId == primaryPath.sourceInfo.adapterId &&
                p.sourceInfo.id == primaryPath.sourceInfo.id &&
                p.targetInfo.adapterId == mirrorPath.targetInfo.adapterId &&
                p.targetInfo.id == mirrorPath.targetInfo.id)
            {
                clonePathIdx = i;
                break;
            }
        }

        if (clonePathIdx < 0)
        {
            Console.Error.WriteLine($"No hardware path found for {priSrc} -> {mirTgt}. GPU may not support this clone combination.");
            return 1;
        }

        Console.WriteLine($"  Found hardware clone path at index {clonePathIdx}");

        // Build the two clone paths: primary + clone (both share primary's source)
        var priClonePath = primaryPath;
        priClonePath.flags = DISPLAYCONFIG_PATH_ACTIVE;

        var mirClonePath = allPaths[clonePathIdx];
        mirClonePath.flags = DISPLAYCONFIG_PATH_ACTIVE;

        // === Strategy 1: TOPOLOGY_SUPPLIED (let Windows pick modes from DB) ===
        {
            var paths1 = new[] { priClonePath, mirClonePath };
            foreach (ref var p in paths1.AsSpan())
            {
                p.sourceInfo.modeInfoIdx = 0xFFFFFFFF;
                p.targetInfo.modeInfoIdx = 0xFFFFFFFF;
            }

            Console.WriteLine($"  Strategy 1: TOPOLOGY_SUPPLIED clone");
            uint flags1 = SDC_APPLY | SDC_TOPOLOGY_SUPPLIED | SDC_ALLOW_PATH_ORDER_CHANGES | SDC_ALLOW_CHANGES;
            int result = SetDisplayConfig((uint)paths1.Length, paths1, 0, null, flags1);
            if (result == 0) { Console.WriteLine("OK (strategy 1)"); return 0; }
            Console.Error.WriteLine($"  Strategy 1 failed: {result} (0x{result:X})");
        }

        // === Strategy 2: USE_SUPPLIED_DISPLAY_CONFIG + ALLOW_CHANGES, no modes (let CCD pick) ===
        {
            var paths2 = new[] { priClonePath, mirClonePath };
            foreach (ref var p in paths2.AsSpan())
            {
                p.sourceInfo.modeInfoIdx = 0xFFFFFFFF;
                p.targetInfo.modeInfoIdx = 0xFFFFFFFF;
            }

            Console.WriteLine($"  Strategy 2: USE_SUPPLIED + ALLOW_CHANGES (no modes)");
            uint flags2 = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DATABASE;
            int result = SetDisplayConfig((uint)paths2.Length, paths2, 0, null, flags2);
            if (result == 0) { Console.WriteLine("OK (strategy 2, saved to DB)"); return 0; }
            Console.Error.WriteLine($"  Strategy 2 failed: {result} (0x{result:X})");
        }

        // === Strategy 3: Explicit common resolution (1920x1080) that both displays support ===
        {
            Console.WriteLine($"  Strategy 3: Explicit 1920x1080 clone source");

            var modes3 = new List<DISPLAYCONFIG_MODE_INFO>();
            var paths3 = new DISPLAYCONFIG_PATH_INFO[] { priClonePath, mirClonePath };

            // Shared source mode at 1920x1080
            var srcMode = new DISPLAYCONFIG_MODE_INFO();
            srcMode.infoType = DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE;
            srcMode.adapterId = primaryPath.sourceInfo.adapterId;
            srcMode.id = primaryPath.sourceInfo.id;
            srcMode.sourceMode.width = 1920;
            srcMode.sourceMode.height = 1080;
            srcMode.sourceMode.pixelFormat = DISPLAYCONFIG_PIXELFORMAT_32BPP;
            srcMode.sourceMode.position.x = 0;
            srcMode.sourceMode.position.y = 0;
            uint sharedSrcIdx = (uint)modes3.Count;
            modes3.Add(srcMode);

            // Both paths share the source mode; let CCD pick target modes
            paths3[0].sourceInfo.modeInfoIdx = sharedSrcIdx;
            paths3[0].targetInfo.modeInfoIdx = 0xFFFFFFFF;
            paths3[1].sourceInfo.modeInfoIdx = sharedSrcIdx;
            paths3[1].targetInfo.modeInfoIdx = 0xFFFFFFFF;

            uint flags3 = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DATABASE;
            int result = SetDisplayConfig((uint)paths3.Length, paths3, (uint)modes3.Count, modes3.ToArray(), flags3);
            if (result == 0) { Console.WriteLine("OK (strategy 3, saved to DB)"); return 0; }
            Console.Error.WriteLine($"  Strategy 3 failed: {result} (0x{result:X})");
        }

        // === Strategy 4: Blanket SDC_TOPOLOGY_CLONE (uses last known clone config) ===
        {
            Console.WriteLine($"  Strategy 4: SDC_TOPOLOGY_CLONE (system-level)");
            int result = SetDisplayConfig(0, null, 0, null, SDC_APPLY | SDC_TOPOLOGY_CLONE);
            if (result == 0) { Console.WriteLine("OK (strategy 4, system clone)"); return 0; }
            Console.Error.WriteLine($"  Strategy 4 failed: {result} (0x{result:X})");
        }

        Console.Error.WriteLine("All mirror strategies failed");
        return 1;
    }
}
