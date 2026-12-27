using System;
using System.Collections.Generic;

namespace HeartopiaMod
{
    public partial class HeartopiaComplete
    {
        // Positive id that is not an insect or bird staticId. A quick filter that matches
        // nothing still has to be a non-empty allow-list: empty means show every species.
        private const int RadarSpeciesFilterNoneId = 1;
        private const int RadarPictorialStateNotGet = 0;
        private const int RadarPictorialStateGot = 2;

        private static bool RadarCollectionFilterIsHidden(int staticId)
        {
            return staticId == 51305 || staticId == 51406 || staticId == 51503 || staticId == 63001;
        }

        // Certificcation._nextLevel where _level == 3. Rank 4 (_nextLevel 0) starts at this count.
        private static readonly Dictionary<int, int> RadarMasterThresholdByType = new Dictionary<int, int>
        {
            { 8001, 1200 }, { 8002, 1200 }, { 8003, 720 }, { 8004, 480 }, { 8005, 300 },
            { 7001, 2400 }, { 7002, 2400 }, { 7003, 1440 }, { 7004, 1080 }, { 7005, 600 },
        };

        // CollectCertification rows for insects and birds. Value is certificationType when
        // openCertification is true (7001..8005); 0 means the species has no catching/photo
        // master rank and Not Master still selects it. Starts as the bake and is replaced
        // whole by TrySyncRadarOpenCertifications once the live table is readable.
        // Hidden book ids are absent from both.
        private static Dictionary<int, int> radarOpenCertificationTypeById = BuildRadarOpenCertificationTypeById();
        private const int RadarCertificationTypeMin = 7001;
        private const int RadarCertificationTypeMax = 8005;
        private const int RadarCertificationClosed = 0;

        private readonly HashSet<int> radarInsectQuickUnopened = new HashSet<int>();
        private readonly HashSet<int> radarInsectQuickBelow5 = new HashSet<int>();
        private readonly HashSet<int> radarInsectQuickNotMaster = new HashSet<int>();
        private readonly HashSet<int> radarBirdQuickUnopened = new HashSet<int>();
        private readonly HashSet<int> radarBirdQuickBelow5 = new HashSet<int>();
        private readonly HashSet<int> radarBirdQuickNotMaster = new HashSet<int>();

        private enum RadarQuickLiveMode
        {
            None = 0,
            Below5 = 1,
            NotMaster = 2,
        }

        private RadarQuickLiveMode radarInsectQuickLiveMode = RadarQuickLiveMode.None;
        private RadarQuickLiveMode radarBirdQuickLiveMode = RadarQuickLiveMode.None;

        private static RadarQuickLiveMode NormalizeRadarQuickLiveMode(int raw)
        {
            if (raw == (int)RadarQuickLiveMode.Below5 || raw == (int)RadarQuickLiveMode.NotMaster)
            {
                return (RadarQuickLiveMode)raw;
            }

            return RadarQuickLiveMode.None;
        }

        private void SetRadarQuickLiveMode(bool insects, RadarQuickLiveMode mode)
        {
            if (insects)
            {
                this.radarInsectQuickLiveMode = mode;
            }
            else
            {
                this.radarBirdQuickLiveMode = mode;
            }
        }

        private void ClearRadarQuickLiveMode(bool insects)
        {
            this.SetRadarQuickLiveMode(insects, RadarQuickLiveMode.None);
        }

        // Rebuilds quick sets when dirty/not ready, then re-applies each category whose mode != None.
        // Clears radarCollectionFilterDirty only after a successful rebuild + apply. Returns false when
        // a rebuild was required and failed (dirty left true for retry).
        private bool TryApplyActiveRadarQuickLiveModes()
        {
            bool anyLive = this.radarInsectQuickLiveMode != RadarQuickLiveMode.None
                || this.radarBirdQuickLiveMode != RadarQuickLiveMode.None;
            if (!anyLive)
            {
                return true;
            }

            bool needRebuild = this.radarCollectionFilterDirty || !this.radarCollectionFilterReady;
            if (needRebuild && !this.TryRebuildRadarCollectionQuickSets())
            {
                return false;
            }

            this.TryApplyRadarQuickLiveModeForCategory(true);
            this.TryApplyRadarQuickLiveModeForCategory(false);
            this.radarCollectionFilterDirty = false;
            return true;
        }

        private void TryApplyRadarQuickLiveModeForCategory(bool insects)
        {
            RadarQuickLiveMode mode = insects ? this.radarInsectQuickLiveMode : this.radarBirdQuickLiveMode;
            if (mode == RadarQuickLiveMode.None)
            {
                return;
            }

            HashSet<int> ids;
            if (mode == RadarQuickLiveMode.Below5)
            {
                ids = insects ? this.radarInsectQuickBelow5 : this.radarBirdQuickBelow5;
            }
            else
            {
                ids = insects ? this.radarInsectQuickNotMaster : this.radarBirdQuickNotMaster;
            }

            this.ApplyRadarSpeciesFilter(insects, this.FilterRadarSpeciesToSpawnWindow(ids, insects));
        }

        private IntPtr radarPictorialTryGetMethod = IntPtr.Zero;
        private int radarCollectionFilterEpoch = -1;
        private bool radarCollectionFilterReady;
        private bool radarCollectionFilterDirty = true;
        private bool radarCollectionFilterScanFailedLogged;
        private bool radarCollectionFilterHooksRegistered;

        private static Dictionary<int, int> BuildRadarOpenCertificationTypeById()
        {
            Dictionary<int, int> map = new Dictionary<int, int>(340);
            AddRadarCertIds(map, 8001, new int[] { 51101, 51104, 51107, 51113, 51121, 51123, 51203, 51301, 51401, 51501 });
            AddRadarCertIds(map, 8002, new int[] { 51103, 51118, 51202, 51205, 51206, 51209, 51302, 51303, 51307, 51405, 51502, 51506, 51702, 51705 });
            AddRadarCertIds(map, 8003, new int[] { 51105, 51106, 51108, 51109, 51117, 51122, 51126, 51208, 51212, 51304, 51402, 51404, 51407, 51413, 51505, 51602, 51604, 51703, 51704, 51937, 51938 });
            AddRadarCertIds(map, 8004, new int[] { 51102, 51112, 51116, 51120, 51201, 51204, 51210, 51213, 51215, 51403, 51504, 51711 });
            AddRadarCertIds(map, 8005, new int[] { 51111, 51114, 51115, 51119, 51124, 51125, 51130, 51131, 51211, 51214, 51216, 51220, 51221, 51306, 51408, 51415, 51507, 51508, 51601, 51603, 51701, 51801, 51936, 51939 });
            AddRadarCertIds(map, 7001, new int[] { 61101, 61103, 61105, 61116, 61118, 61138, 61201, 61202, 61203, 61301, 61307, 61401 });
            AddRadarCertIds(map, 7002, new int[] { 61109, 61111, 61113, 61136, 61137, 61139, 61204, 61205, 61402, 61405, 61406, 61501, 61504, 61701 });
            AddRadarCertIds(map, 7003, new int[] { 61102, 61104, 61106, 61107, 61110, 61114, 61119, 61140, 61215, 61226, 61242, 61243, 61303, 61404, 61503, 61702 });
            AddRadarCertIds(map, 7004, new int[] { 61112, 61117, 61122, 61141, 61152, 61206, 61207, 61208, 61209, 61502, 61801, 61901 });
            AddRadarCertIds(map, 7005, new int[] { 61108, 61115, 61120, 61121, 61124, 61125, 61153, 61210, 61244, 61302, 61306, 61308, 61309, 61310, 61403, 61407, 61505, 61506, 61703, 61704, 61709, 61710, 61802, 61803, 61902, 61903, 61904 });
            AddRadarCertIds(map, RadarCertificationClosed, new int[] {
                51127, 51128, 51129, 51132, 51133, 51134, 51135, 51136, 51137, 51138, 51139, 51140, 51141, 51142,
                51207, 51217, 51218, 51219, 51222, 51223, 51224, 51225, 51226, 51227, 51228, 51229, 51230, 51231,
                51232, 51233, 51234, 51235, 51236, 51237, 51238, 51239, 51240, 51241, 51242, 51243, 51244, 51245,
                51246, 51247, 51248, 51249, 51308, 51309, 51310, 51311, 51312, 51313, 51409, 51410, 51411, 51412,
                51414, 51706, 51707, 51708, 51709, 51710, 51901, 51902, 51903, 51904, 51905, 51906, 51911, 51912,
                51913, 51914, 51921, 51922, 51923, 51924, 51925, 51926, 51927, 51928, 51929, 51930, 51931, 51932,
                51933, 51934, 51935,
                61126, 61127, 61128, 61129, 61130, 61131, 61132, 61133, 61134, 61135, 61142, 61143, 61144, 61145,
                61146, 61147, 61148, 61149, 61150, 61151, 61211, 61212, 61213, 61214, 61216, 61217, 61218, 61219,
                61220, 61221, 61222, 61223, 61224, 61225, 61227, 61228, 61229, 61230, 61231, 61232, 61233, 61234,
                61235, 61236, 61237, 61238, 61239, 61240, 61241, 61245, 61246, 61247, 61248, 61249, 61250, 61304,
                61305, 61311, 61408, 61409, 61410, 61411, 61412, 61507, 61508, 61509, 61510, 61511, 61512, 61705,
                61706, 61707, 61708, 61711, 61712, 61713, 61714, 61804, 61905, 61906, 61907, 62001, 62002, 62003,
                63002, 63003 });
            return map;
        }

        private static void AddRadarCertIds(Dictionary<int, int> map, int certificationType, int[] ids)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                map[ids[i]] = certificationType;
            }
        }

        private static void AddRadarTrackedSpeciesIds(HashSet<int> ids, Dictionary<int, int> suffixMap,
            Dictionary<string, int> tailMap, Dictionary<int, string> liveTailById)
        {
            if (suffixMap != null)
            {
                foreach (KeyValuePair<int, int> pair in suffixMap)
                {
                    ids.Add(pair.Value);
                }
            }

            if (tailMap != null)
            {
                foreach (KeyValuePair<string, int> pair in tailMap)
                {
                    ids.Add(pair.Value);
                }
            }

            if (liveTailById != null)
            {
                foreach (KeyValuePair<int, string> pair in liveTailById)
                {
                    ids.Add(pair.Key);
                }
            }
        }

        private static HashSet<int> BuildRadarTrackedSpeciesIds()
        {
            HashSet<int> ids = new HashSet<int>();
            AddRadarTrackedSpeciesIds(ids, insectSuffixToItemIdWorking, insectPrefabTailToItemIdWorking,
                insectLiveTailByItemId);
            AddRadarTrackedSpeciesIds(ids, birdSuffixToItemIdWorking, birdPrefabTailToItemIdWorking,
                birdLiveTailByItemId);
            return ids;
        }

        // Live CollectCertification rows (TableData.LevelTableCollectCertifications, all levels):
        // openCertification && certificationType in 7001..8005 keep that type; openCertification
        // false is stored as 0 so Not Master still selects the species. Hidden book ids excluded.
        // Replaces the allow-list whole; an empty result is treated as unreadable and keeps the
        // current one.
        private bool TrySyncRadarOpenCertifications(IntPtr tableDataClass)
        {
            Dictionary<int, int> live = new Dictionary<int, int>();
            HashSet<int> trackedSpecies = BuildRadarTrackedSpeciesIds();
            string error;
            int rows = this.VisitAuraMonoLevelTableRows(tableDataClass, "LevelTableCollectCertifications", row =>
            {
                int id;
                bool open;
                int certificationType;
                if (!this.TryGetMonoInt32Member(row, "id", out id)
                    || id <= 0
                    || RadarCollectionFilterIsHidden(id)
                    || !this.TryGetMonoBoolMember(row, "openCertification", out open))
                {
                    return;
                }

                if (!open)
                {
                    if (trackedSpecies.Contains(id))
                    {
                        live[id] = RadarCertificationClosed;
                    }

                    return;
                }

                if (this.TryGetMonoInt32Member(row, "certificationType", out certificationType)
                    && certificationType >= RadarCertificationTypeMin
                    && certificationType <= RadarCertificationTypeMax)
                {
                    live[id] = certificationType;
                }
            }, out error);

            if (live.Count == 0)
            {
                if (!this.speciesCertTableFailLogged)
                {
                    this.speciesCertTableFailLogged = true;
                    ModLogger.Msg("[RadarFilter] CollectCertification table unreadable ("
                        + (rows > 0 ? "no certification species in " + rows.ToString() + " rows" : error)
                        + ") - baked certification list stays in force.");
                }

                return false;
            }

            if (SpeciesMapEquals(radarOpenCertificationTypeById, live))
            {
                return true;
            }

            radarOpenCertificationTypeById = live;
            this.radarCollectionFilterDirty = true;
            ModLogger.Msg("[RadarFilter] certifications from table: " + live.Count.ToString()
                + " species (" + rows.ToString() + " rows).");
            return true;
        }

        private static void ClassifyRadarCollectionSpecies(
            int staticId, bool hasEntry, int state, bool starKnown, int star, bool countKnown, int count,
            out bool unopened, out bool below5, out bool notMaster)
        {
            unopened = false;
            below5 = false;
            notMaster = false;
            if (RadarCollectionFilterIsHidden(staticId) || !hasEntry)
            {
                return;
            }

            unopened = state == RadarPictorialStateNotGet;
            below5 = state == RadarPictorialStateGot && starKnown && star < 5;
            int certificationType;
            int threshold;
            if (!radarOpenCertificationTypeById.TryGetValue(staticId, out certificationType))
            {
                return;
            }

            // No catching/photo master rank: the species can never leave Not Master.
            if (certificationType == RadarCertificationClosed)
            {
                notMaster = true;
                return;
            }

            notMaster = RadarMasterThresholdByType.TryGetValue(certificationType, out threshold)
                && countKnown
                && count < threshold;
        }

        private int CountDisplayedRadarSpeciesFilter(HashSet<int> set)
        {
            if (set == null || set.Count == 0)
            {
                return 0;
            }

            int count = set.Count;
            if (set.Contains(RadarSpeciesFilterNoneId))
            {
                count--;
            }

            return count;
        }

        private static bool RadarSpeciesFilterEquals(HashSet<int> current, HashSet<int> quick)
        {
            if (current == null)
            {
                return false;
            }

            if (quick == null || quick.Count == 0)
            {
                return current.Count == 1 && current.Contains(RadarSpeciesFilterNoneId);
            }

            if (current.Count != quick.Count || current.Contains(RadarSpeciesFilterNoneId))
            {
                return false;
            }

            foreach (int id in quick)
            {
                if (!current.Contains(id))
                {
                    return false;
                }
            }

            return true;
        }

        // Same membership as FilterRadarSpeciesToSpawnWindow, without allocating a HashSet.
        // Quick chrome is "selected" iff current equals what a quick click would write.
        private bool RadarSpeciesFilterEqualsQuick(HashSet<int> current, HashSet<int> quick)
        {
            if (current == null)
            {
                return false;
            }

            if (quick == null || quick.Count == 0)
            {
                return current.Count == 1 && current.Contains(RadarSpeciesFilterNoneId);
            }

            if (current.Contains(RadarSpeciesFilterNoneId))
            {
                return false;
            }

            this.RefreshRadarSpawnGateSnapshot();
            int keptCount = 0;
            foreach (int id in quick)
            {
                RadarSpeciesFilterEntry entry = this.GetRadarSpeciesFilterEntry(id);
                if (!(current.Contains(id) || entry == null || this.RadarSpeciesInSpawnWindow(entry)))
                {
                    continue;
                }

                if (!current.Contains(id))
                {
                    return false;
                }

                keptCount++;
            }

            // Empty kept set is not "All species" (Count 0): Apply would write NoneId.
            if (keptCount == 0)
            {
                return false;
            }

            return keptCount == current.Count;
        }

        private void ApplyRadarSpeciesFilter(bool insects, HashSet<int> ids)
        {
            HashSet<int> set = insects ? this.radarInsectSpeciesFilter : this.radarBirdSpeciesFilter;
            List<int> list = insects ? this.radarInsectSpeciesFilterList : this.radarBirdSpeciesFilterList;
            set.Clear();
            list.Clear();
            if (ids != null)
            {
                foreach (int id in ids)
                {
                    if (id <= 0 || id == RadarSpeciesFilterNoneId || !set.Add(id))
                    {
                        continue;
                    }

                    list.Add(id);
                }
            }

            if (set.Count == 0)
            {
                set.Add(RadarSpeciesFilterNoneId);
                list.Add(RadarSpeciesFilterNoneId);
            }

            this.QueueRadarSettingsSave();
            this.DropRadarMarkersRejectedBySpeciesFilter(insects);
            UguiRadarFilterHandle handle = this.uguiRadarFilter;
            if (handle != null)
            {
                this.RebuildUguiRadarFilterVisible(handle, false);
                this.SyncUguiRadarFilterChrome(handle);
                this.SyncUguiRadarFilterGrid(handle);
            }
        }

        private bool TryRebuildRadarCollectionQuickSets()
        {
            try
            {
                this.EnsureRadarSpeciesCatalog();
                int epoch = AuraMonoWorldEpoch;
                if (epoch != this.radarCollectionFilterEpoch)
                {
                    this.radarCollectionFilterEpoch = epoch;
                    this.radarPictorialTryGetMethod = IntPtr.Zero;
                    this.radarCollectionFilterReady = false;
                }

                this.radarInsectQuickUnopened.Clear();
                this.radarInsectQuickBelow5.Clear();
                this.radarInsectQuickNotMaster.Clear();
                this.radarBirdQuickUnopened.Clear();
                this.radarBirdQuickBelow5.Clear();
                this.radarBirdQuickNotMaster.Clear();

                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread()
                    || auraMonoRuntimeInvoke == null || auraMonoObjectGetClass == null)
                {
                    this.radarCollectionFilterReady = false;
                    return false;
                }

                IntPtr systemObj;
                if (!this.TryResolveAuraMonoModule(
                        "XDTGameSystem.GameplaySystem.Pictorial.PictorialSystem", out systemObj)
                    || systemObj == IntPtr.Zero)
                {
                    this.radarCollectionFilterReady = false;
                    return false;
                }

                uint sysPin = AuraMonoPinNew(systemObj);
                if (sysPin == 0U)
                {
                    this.radarCollectionFilterReady = false;
                    return false;
                }

                try
                {
                    if (!this.ScanRadarCollectionCatalog(systemObj, this.radarInsectCatalog, true)
                        || !this.ScanRadarCollectionCatalog(systemObj, this.radarBirdCatalog, false))
                    {
                        this.radarCollectionFilterReady = false;
                        return false;
                    }
                }
                finally
                {
                    AuraMonoPinFree(sysPin);
                }

                this.radarCollectionFilterReady = true;
                this.radarCollectionFilterScanFailedLogged = false;
                return true;
            }
            catch (Exception ex)
            {
                this.radarCollectionFilterReady = false;
                if (!this.radarCollectionFilterScanFailedLogged)
                {
                    this.radarCollectionFilterScanFailedLogged = true;
                    ModLogger.Msg("[RadarFilter] pictorial scan failed: " + ex.Message);
                }

                return false;
            }
        }

        private bool ScanRadarCollectionCatalog(IntPtr systemObj, List<RadarSpeciesFilterEntry> catalog, bool insects)
        {
            if (catalog == null)
            {
                return true;
            }

            for (int i = 0; i < catalog.Count; i++)
            {
                if (!this.TryClassifyRadarCatalogEntry(systemObj, catalog[i], insects))
                {
                    return false;
                }
            }

            return true;
        }

        private unsafe bool TryClassifyRadarCatalogEntry(IntPtr systemObj, RadarSpeciesFilterEntry entry, bool insects)
        {
            if (entry == null || RadarCollectionFilterIsHidden(entry.Id))
            {
                return true;
            }

            if (this.radarPictorialTryGetMethod == IntPtr.Zero)
            {
                IntPtr sysClass = auraMonoObjectGetClass(systemObj);
                this.radarPictorialTryGetMethod = this.FindAuraMonoMethodOnHierarchy(sysClass, "TryGetPictorialData", 2);
            }

            if (this.radarPictorialTryGetMethod == IntPtr.Zero)
            {
                return false;
            }

            IntPtr exc = IntPtr.Zero;
            int id = entry.Id;
            IntPtr outSlot = IntPtr.Zero;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&id);
            args[1] = (IntPtr)(&outSlot);
            IntPtr boxedOk = auraMonoRuntimeInvoke(this.radarPictorialTryGetMethod, systemObj, (IntPtr)args, ref exc);
            bool hasEntry = exc == IntPtr.Zero && outSlot != IntPtr.Zero
                && (boxedOk == IntPtr.Zero || !this.TryUnboxMonoBoolean(boxedOk, out bool ok) || ok);
            // Confirmed "the game has no pedia record for this id" - distinct from "the read
            // failed" (exception / null box / unreadable members): only confirmed absence may
            // stamp the entry gate-known-open; a failed read leaves it unknown (fail open and
            // retried on the next scan, plan 11.4).
            bool confirmedAbsent = exc == IntPtr.Zero && outSlot == IntPtr.Zero
                && (boxedOk == IntPtr.Zero
                    || (this.TryUnboxMonoBoolean(boxedOk, out bool absent) && !absent));
            int state = 0;
            bool starKnown = false;
            int star = 0;
            bool countKnown = false;
            int count = 0;
            if (hasEntry)
            {
                uint pin = AuraMonoPinNew(outSlot);
                if (pin == 0U)
                {
                    return false;
                }

                try
                {
                    if (!this.TryGetMonoInt32Member(outSlot, "_state", out state))
                    {
                        hasEntry = false;
                    }
                    else
                    {
                        countKnown = this.TryInvokeAuraMonoZeroArgInt(outSlot, out count, "GetCount");
                        if (state == RadarPictorialStateGot)
                        {
                            // Lookup starts at the instance class, so birds hit PictorialBird.GetStarRate
                            // (maxScore) instead of the base field, which stays 0.
                            starKnown = this.TryInvokeAuraMonoZeroArgInt(outSlot, out star, "GetStarRate");
                        }

                        // Event/festival spawn-window verdict from the game itself (plan 11.4) -
                        // same pinned object, same scan, no extra data fetch. A failed verdict
                        // leaves the entry unknown, which fails open (never hides blindly).
                        this.TryApplyRadarSpawnEventGate(outSlot, entry);
                    }
                }
                finally
                {
                    AuraMonoPinFree(pin);
                }
            }

            if (confirmedAbsent)
            {
                // The game itself says there is no pedia record for this id = no festival gate.
                // A failed read (hasEntry=false but not confirmed absent) deliberately leaves the
                // verdict unknown instead: a field rename must not silently un-gate all species.
                entry.EventGateKnown = true;
                entry.EventGateClosed = false;
            }

            bool unopened;
            bool below5;
            bool notMaster;
            ClassifyRadarCollectionSpecies(entry.Id, hasEntry, state, starKnown, star, countKnown, count,
                out unopened, out below5, out notMaster);
            HashSet<int> unopenedSet = insects ? this.radarInsectQuickUnopened : this.radarBirdQuickUnopened;
            HashSet<int> below5Set = insects ? this.radarInsectQuickBelow5 : this.radarBirdQuickBelow5;
            HashSet<int> masterSet = insects ? this.radarInsectQuickNotMaster : this.radarBirdQuickNotMaster;
            if (unopened)
            {
                unopenedSet.Add(entry.Id);
            }

            if (below5)
            {
                below5Set.Add(entry.Id);
            }

            if (notMaster)
            {
                masterSet.Add(entry.Id);
            }

            return true;
        }

        private void EnsureRadarCollectionFilterHooks()
        {
            if (this.radarCollectionFilterHooksRegistered)
            {
                return;
            }

            this.radarCollectionFilterHooksRegistered = true;
            // Spawn-window gate rides the same world-ready registration (no new OnUpdate warm-ups).
            this.EnsureRadarSpawnGateHooks();
            this.RegisterGameEventHook(
                "XDTDataAndProtocol.Events.UpdatePictorialEvent", 0, this.OnRadarCollectionFilterPictorialDirty);
            this.RegisterGameEventHook(
                "XDTDataAndProtocol.Events.UpdatePictorialDetailEvent", 0, this.OnRadarCollectionFilterPictorialDirty);
            this.RegisterGameEventHook(
                "XDTDataAndProtocol.Events.UpdatePictorialExtraEvent", 0, this.OnRadarCollectionFilterPictorialDirty);
            this.RegisterWorldReadyCallback("RadarCollectionFilter", this.OnRadarCollectionFilterWorldReady);
        }

        private void OnRadarCollectionFilterPictorialDirty(GameEventSnapshot snapshot)
        {
            this.radarCollectionFilterDirty = true;
        }

        private bool OnRadarCollectionFilterWorldReady()
        {
            this.radarCollectionFilterDirty = true;
            if (this.radarInsectQuickLiveMode != RadarQuickLiveMode.None
                || this.radarBirdQuickLiveMode != RadarQuickLiveMode.None)
            {
                if (!this.TryApplyActiveRadarQuickLiveModes())
                {
                    this.radarCollectionFilterDirty = true;
                }
            }

            return true;
        }
    }
}
