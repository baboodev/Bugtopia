using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartopiaMod
{
    public static class InsectNetFarm
    {
        private static bool debugLoggingEnabled => HeartopiaComplete.MasterLogInsectFarm;

        // Shared by the gated Log() and the unconditional FeatureLog Tier-1 lines, so one grep
        // finds both tiers.
        private const string LogTag = "InsectFarmNet";

        private static bool enabled = false;
        private static float catchCooldown = 1.5f;
        // Slider bounds. Default stays 12 m; the ceiling is only the knob's maximum.
        public const float ScanRangeMin = 1f;
        public const float ScanRangeMax = 200f;
        private const float ScanRangeDefault = 12f;
        private static float scanRange = ScanRangeDefault;
        private static int batchSize = 3;
        private static bool spawnNearPlayerEnabled;
        private static bool catchPositionAheadEnabled;
        private static float lastAttemptAt = -999f;
        private static string lastStatus = "Idle";
        private static string lastToolStatus = "Unknown";
        private static int sessionCatchCount = 0;
        private const float ToolStatusRefreshInterval = 0.25f;
        private const float ToolStatusRefreshIntervalWhileEquipping = 0.15f;
        private const float NetEquipRetryInterval = 3.25f;
        private const float NetEquipConfirmationGraceSeconds = 1f;
        private static bool lastKnownNetEquipped = false;
        private static bool netEquipRequestActive = false;
        private static float nextNetEquipAttemptAt = -999f;
        private static float nextToolStatusRefreshAt = -999f;
        private static float lastNetConfirmedAt = -999f;
        private static readonly Dictionary<uint, float> recentCountedNetIds = new Dictionary<uint, float>();
        private static readonly List<uint> expiredRecentCountedBuffer = new List<uint>(16);

        public static bool IsEnabled => enabled;
        public static void SetEnabled(bool value, HeartopiaComplete host = null)
        {
            if (enabled == value)
            {
                return;
            }

            // Read before the disable branch clears them: the end-of-run totals are the point.
            int endCatches = sessionCatchCount;
            int endConfirmed = sessionConfirmedCount;

            if (!value)
            {
                suspended = false; // a stopped farm must never stay paused — see ForceStop
            }

            enabled = value;
            lastAttemptAt = -999f;
            lastStatus = enabled ? "Enabled" : "Disabled";
            lastToolStatus = "Unknown";
            lastKnownNetEquipped = false;
            netEquipRequestActive = false;
            nextNetEquipAttemptAt = -999f;
            nextToolStatusRefreshAt = -999f;
            lastNetConfirmedAt = -999f;
            if (!enabled)
            {
                ResetAckStats();
                sessionCatchCount = 0;
                recentCountedNetIds.Clear();
                LastScanAt = -999f;
                LastInRangeCount = 0;
            }
            // TIER 1 — unconditional. MasterLogInsectFarm ships OFF, so before the split the only
            // evidence a run had ever happened was the NetCaughtInsectEvent hook install, and that
            // fires once per session at most.
            if (enabled)
            {
                FeatureLog.Toggle(LogTag, true,
                    $"cooldown={catchCooldown:F1}s range={scanRange:F0}m batch={batchSize}");
            }
            else
            {
                FeatureLog.Toggle(LogTag, false,
                    $"session totals: sent={endCatches} server-confirmed={endConfirmed}");
            }

            Log("Toggle changed: " + (enabled ? "enabled" : "disabled"));
        }

        public static void ToggleEnabled(HeartopiaComplete host = null)
        {
            SetEnabled(!enabled, host);
        }

        // ── Combined Farming: suspend/resume (CombinedFarmFeature) ───────────────────────────────
        // A PAUSE, not a stop — see the same block in AutoFishingFarm. This farm has no long-running
        // session, so any tick boundary is a safe suspend point.
        // Resume clears the net-equip confirmation (lastKnownNetEquipped, netEquipRequestActive,
        // the retry timers) so the net is requested immediately and the 1 s equip-confirmation
        // grace restarts honestly instead of trusting a "Net Equipped" reading from before another
        // tool was held. It does not snapshot a player tool. Counters are left alone.
        private static bool suspended;
        public static bool IsSuspended => suspended;
        public static void SetSuspended(bool value)
        {
            if (suspended == value)
            {
                return;
            }

            suspended = value;

            if (value)
            {
                lastStatus = "Paused (combined farming)";
                Log("Suspended by the combined-farm coordinator.");
                return;
            }

            lastAttemptAt = -999f;
            lastToolStatus = "Unknown";
            lastKnownNetEquipped = false;
            netEquipRequestActive = false;
            nextNetEquipAttemptAt = -999f;
            nextToolStatusRefreshAt = -999f;
            lastNetConfirmedAt = -999f;
            lastStatus = "Resumed";
            Log("Resumed by the combined-farm coordinator.");
        }
        public static bool IsDebugLoggingEnabled() => debugLoggingEnabled;
        public static string GetLastStatus() => string.IsNullOrWhiteSpace(lastStatus) ? "Idle" : lastStatus;
        public static string GetLastToolStatus() => string.IsNullOrWhiteSpace(lastToolStatus) ? "Unknown" : lastToolStatus;
        public static int GetSessionCatchCount() => sessionCatchCount;
        public static float LastScanAt { get; private set; } = -999f;
        public static int LastInRangeCount { get; private set; }
        public static float GetCatchCooldown() => catchCooldown;
        public static void SetCatchCooldown(float v) { catchCooldown = Mathf.Clamp(v, 0.2f, 10f); }
        public static float GetScanRange() => scanRange;
        public static void SetScanRange(float v) { scanRange = Mathf.Clamp(v, ScanRangeMin, ScanRangeMax); }
        public static int GetBatchSize() => batchSize;
        public static void SetBatchSize(int v) { batchSize = Mathf.Clamp(v, 1, 10); }
        public static bool GetSpawnNearPlayerEnabled() => spawnNearPlayerEnabled;
        public static void SetSpawnNearPlayerEnabled(bool v)
        {
            spawnNearPlayerEnabled = v;
        }
        public static bool GetCatchPositionAheadEnabled() => catchPositionAheadEnabled;
        public static void SetCatchPositionAheadEnabled(bool v) { catchPositionAheadEnabled = v; }

        private static void Log(string message)
        {
            if (!debugLoggingEnabled)
            {
                return;
            }
            ModLogger.Msg("[InsectFarmNet] " + message);
        }

        // ── Server ACK: NetCaughtInsectEvent ─────────────────────────────────────────────────────
        // The catch is fire-and-forget — CatchingInsectCommand goes out with a list of netIds and the
        // client learns nothing. The server does answer, though: CatchingInsectResult carries a
        // per-insect `CatchingResult` bool, and InsectProtocolManager dispatches
        // NetCaughtInsectEvent (keyed by the INSECT netId) for each success. A rejected insect
        // produces no event at all, which is exactly why an out-of-range catch looked like nothing
        // happening while sessionCatchCount kept climbing.
        //
        // So: remember where each sent insect was, then watch which netIds come back. That yields
        //   * an honest confirmed-catch count next to the optimistic sent-count, and
        //   * the empirical accept radius — the largest distance ever confirmed vs the smallest
        //     distance ever rejected, which brackets the server's real limit.
        //
        // Not covered: bubble/combo catches, which the game reports through InsectBubbleBouncingEvent
        // instead. Those show up here as "rejected" and are excluded from the radius bracket.
        private const string NetCaughtInsectEventName = "XDTDataAndProtocol.Events.NetCaughtInsectEvent";
        // {uint playerNetId@0; uint rewardNetId@4; bool IsFirstCatching@8; ShowOffReason reason@12;
        //  int quality@16; bool isQualityUp@20; bool isSelected@21} = 24B aligned. Only the dispatch
        // key (the insect netId) is actually read.
        private const int NetCaughtInsectEventBytes = 24;
        private const float SendAckTimeoutSeconds = 6f;

        private struct PendingSend
        {
            public float Distance;
            public float SentAt;
        }

        private static bool insectAckHookRegistered;
        private static int sessionSentCount;
        private static int sessionConfirmedCount;
        private static int sessionUnconfirmedCount;
        private static float maxConfirmedDistance = -1f;
        private static float minUnconfirmedDistance = -1f;
        private static readonly Dictionary<uint, PendingSend> pendingSends = new Dictionary<uint, PendingSend>();
        private static readonly List<uint> expiredPendingSendBuffer = new List<uint>(16);
        // Every netId the server has ever ACK'd this session. The farm re-sends a batch every tick,
        // and an insect that was already caught is still in the scan list until it despawns — so
        // without this the SAME insect is counted as "sent" again and then times out "unconfirmed",
        // which is what put a 0.6 m entry in the rejection bracket. A resend of a caught insect is
        // not a rejection, it is our own duplicate.
        private static readonly HashSet<uint> confirmedNetIds = new HashSet<uint>();
        private static bool ackStatsDirty;

        public static int GetSessionConfirmedCatchCount() => sessionConfirmedCount;

        private static bool AckLoggingEnabled =>
            HeartopiaComplete.MasterLogInsectFarm || HeartopiaComplete.MasterLogCombinedFarm;

        private static void AckLog(string message)
        {
            if (!AckLoggingEnabled)
            {
                return;
            }

            ModLogger.Msg("[InsectFarmAck] " + message);
        }

        // Registration is cheap and idempotent: it only records the request — the detour itself is
        // installed by the world-ready gate (HeartopiaComplete.EventHook.cs), never from here.
        private static void EnsureInsectAckHook(HeartopiaComplete host)
        {
            if (insectAckHookRegistered || host == null)
            {
                return;
            }

            insectAckHookRegistered = true;
            host.RegisterGameEventHookByNetId(NetCaughtInsectEventName, NetCaughtInsectEventBytes, OnNetCaughtInsect);
        }

        // Main-thread drain — safe to allocate/log here.
        private static void OnNetCaughtInsect(HeartopiaComplete.GameEventSnapshot e)
        {
            sessionConfirmedCount++;
            ackStatsDirty = true;
            // TIER 1, once per session — the farm is not just armed, the server is accepting.
            // Rejections are silent on this channel, so a missing line here is itself the signal.
            FeatureLog.Once(LogTag, "first-ack",
                "first server-confirmed catch this session (netId=" + e.NetId + ") — the farm is producing");

            uint insectNetId = e.NetId;
            if (insectNetId != 0U)
            {
                confirmedNetIds.Add(insectNetId);
            }

            if (insectNetId == 0U || !pendingSends.TryGetValue(insectNetId, out PendingSend pending))
            {
                // Confirmed, but we never recorded the send (e.g. caught before this session's
                // bookkeeping started). Counts toward the total, not toward the radius bracket.
                return;
            }

            pendingSends.Remove(insectNetId);
            if (pending.Distance > maxConfirmedDistance)
            {
                maxConfirmedDistance = pending.Distance;
            }
        }

        private static void RecordSentInsects(HeartopiaComplete host, float now)
        {
            List<uint> sentIds = host.GetLastInsectFarmSentNetIds();
            IReadOnlyList<Vector3> sentPositions = host.GetLastInsectFarmSentPositionsView();
            if (sentIds == null || sentIds.Count == 0)
            {
                return;
            }

            GameObject player = host.GetPlayerObject();
            Vector3 playerPos = player != null
                ? player.transform.position
                : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);

            for (int i = 0; i < sentIds.Count; i++)
            {
                uint netId = sentIds[i];
                if (netId == 0U)
                {
                    continue;
                }

                // Count each insect ONCE. A netId already confirmed is a duplicate send of a caught
                // insect (the server drops it, correctly); one already in flight must not restart its
                // own ACK timer or it could never time out.
                if (confirmedNetIds.Contains(netId) || pendingSends.ContainsKey(netId))
                {
                    continue;
                }

                float distance = -1f;
                if (sentPositions != null && i < sentPositions.Count)
                {
                    Vector3 insectPos = sentPositions[i];
                    distance = new Vector2(insectPos.x - playerPos.x, insectPos.z - playerPos.z).magnitude;
                }

                sessionSentCount++;
                pendingSends[netId] = new PendingSend { Distance = distance, SentAt = now };
            }

            ackStatsDirty = true;
        }

        // Anything still pending past the timeout was rejected: the server answered
        // CatchingResult=false (or dropped it), and no event will ever arrive.
        private static void SweepPendingSends(float now)
        {
            if (pendingSends.Count == 0)
            {
                return;
            }

            expiredPendingSendBuffer.Clear();
            foreach (KeyValuePair<uint, PendingSend> pair in pendingSends)
            {
                if (now - pair.Value.SentAt < SendAckTimeoutSeconds)
                {
                    continue;
                }

                expiredPendingSendBuffer.Add(pair.Key);
            }

            for (int i = 0; i < expiredPendingSendBuffer.Count; i++)
            {
                uint netId = expiredPendingSendBuffer[i];
                if (!pendingSends.TryGetValue(netId, out PendingSend pending))
                {
                    continue;
                }

                pendingSends.Remove(netId);
                sessionUnconfirmedCount++;
                if (pending.Distance >= 0f && (minUnconfirmedDistance < 0f || pending.Distance < minUnconfirmedDistance))
                {
                    minUnconfirmedDistance = pending.Distance;
                }

                ackStatsDirty = true;
            }
        }

        private static void LogAckStatsIfDirty()
        {
            if (!ackStatsDirty || !AckLoggingEnabled)
            {
                return;
            }

            ackStatsDirty = false;
            AckLog("confirmed " + sessionConfirmedCount + "/" + sessionSentCount + " sent"
                + " (" + sessionUnconfirmedCount + " unconfirmed, " + pendingSends.Count + " in flight)"
                + " | max confirmed " + (maxConfirmedDistance >= 0f ? maxConfirmedDistance.ToString("F1") + "m" : "n/a")
                + ", min unconfirmed " + (minUnconfirmedDistance >= 0f ? minUnconfirmedDistance.ToString("F1") + "m" : "n/a"));
        }

        private static void ResetAckStats()
        {
            sessionSentCount = 0;
            sessionConfirmedCount = 0;
            sessionUnconfirmedCount = 0;
            maxConfirmedDistance = -1f;
            minUnconfirmedDistance = -1f;
            pendingSends.Clear();
            confirmedNetIds.Clear();
            ackStatsDirty = false;
        }


        public static void Update(HeartopiaComplete host)
        {
            if (!enabled || suspended)
            {
                return;
            }

            if (host == null)
            {
                return;
            }

            float now = Time.unscaledTime;

            EnsureInsectAckHook(host);
            SweepPendingSends(now);
            LogAckStatsIfDirty();

            RefreshToolState(host, now);

            bool recentlyConfirmedNet = (now - lastNetConfirmedAt) <= NetEquipConfirmationGraceSeconds;
            if (!recentlyConfirmedNet)
            {
                if (!string.Equals(lastToolStatus, "Net Equipped", StringComparison.Ordinal))
                {
                    EnsureNetEquipped(host, now);
                    return;
                }

                lastStatus = "Checking tool...";
                return;
            }

            if (now - lastAttemptAt < catchCooldown)
            {
                return;
            }

            try
            {
                CleanupRecentCountWindow(now);

                Log($"Tick start: range={scanRange:F0} batch={batchSize} cooldown={catchCooldown:F1}");
                PublishLoadedInsectInRangeTelemetry(host, now);

                bool result = host.TryNetCatchNearbyInsects(
                    scanRange, batchSize, out int detectedCount, out int resolvedCount, out int sentCount, out string status);
                lastAttemptAt = now;
                lastStatus = status;
                if (result && sentCount > 0)
                {
                    RecordSentInsects(host, now);
                    foreach (uint netId in host.GetLastInsectFarmSentNetIds())
                    {
                        if (netId == 0U)
                        {
                            continue;
                        }

                        float until;
                        if (recentCountedNetIds.TryGetValue(netId, out until) && now < until)
                        {
                            continue;
                        }

                        recentCountedNetIds[netId] = now + 3f;
                        sessionCatchCount++;
                    }
                }

                Log($"Tick result: success={result} detected={detectedCount} resolved={resolvedCount} sent={sentCount} status={status}");
            }
            catch (Exception ex)
            {
                lastAttemptAt = now;
                lastStatus = "Error: " + ex.Message;
                Log("Update error: " + ex);
            }
        }

        public static void ForceStop()
        {
            enabled = false;
            // A stopped farm must never stay paused: if the coordinator were wedged (its circuit
            // breaker tripped, say) a leftover suspend flag would silently kill this farm the next
            // time the player switched it on.
            suspended = false;
            ResetAckStats();
            lastAttemptAt = -999f;
            lastStatus = "Disabled";
            lastToolStatus = "Unknown";
            lastKnownNetEquipped = false;
            netEquipRequestActive = false;
            nextNetEquipAttemptAt = -999f;
            nextToolStatusRefreshAt = -999f;
            lastNetConfirmedAt = -999f;
            sessionCatchCount = 0;
            recentCountedNetIds.Clear();
            LastScanAt = -999f;
            LastInRangeCount = 0;
        }

        private static void PublishLoadedInsectInRangeTelemetry(HeartopiaComplete host, float now)
        {
            if (host.TryGetLoadedInsectTargets(out int _, out List<uint> ids, out List<Vector3> positions, out string _)
                && ids != null
                && positions != null
                && ids.Count > 0
                && positions.Count > 0)
            {
                GameObject player = host.GetPlayerObject();
                Vector3 playerPos = player != null ? player.transform.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
                int inRangeCount = 0;
                int count = Mathf.Min(ids.Count, positions.Count);
                for (int i = 0; i < count; i++)
                {
                    if (Vector3.Distance(playerPos, positions[i]) <= scanRange)
                    {
                        inRangeCount++;
                    }
                }

                LastScanAt = now;
                LastInRangeCount = inRangeCount;
                return;
            }

            LastScanAt = now;
            LastInRangeCount = 0;
        }

        private static void CleanupRecentCountWindow(float now)
        {
            expiredRecentCountedBuffer.Clear();
            foreach (KeyValuePair<uint, float> pair in recentCountedNetIds)
            {
                if (now < pair.Value)
                {
                    continue;
                }

                expiredRecentCountedBuffer.Add(pair.Key);
            }

            if (expiredRecentCountedBuffer.Count == 0)
            {
                return;
            }

            for (int i = 0; i < expiredRecentCountedBuffer.Count; i++)
            {
                recentCountedNetIds.Remove(expiredRecentCountedBuffer[i]);
            }
        }

        private static void RefreshToolState(HeartopiaComplete host, float now)
        {
            if (host == null || now < nextToolStatusRefreshAt)
            {
                return;
            }

            bool gotToolStatus = host.TryGetInsectNetToolStatus(out bool netEquipped, out string toolStatus);
            string nextStatus = string.IsNullOrWhiteSpace(toolStatus) ? "Unknown" : toolStatus;
            lastToolStatus = gotToolStatus && netEquipped ? "Net Equipped" : nextStatus;

            if (gotToolStatus)
            {
                lastKnownNetEquipped = netEquipped;
                if (netEquipped)
                {
                    lastNetConfirmedAt = now;
                    if (netEquipRequestActive)
                    {
                        lastStatus = "Net equip confirmed.";
                        Log("Net equip confirmed.");
                    }

                    netEquipRequestActive = false;
                    nextNetEquipAttemptAt = -999f;
                }
                else
                {
                    lastKnownNetEquipped = false;
                }
            }

            nextToolStatusRefreshAt = now + (netEquipRequestActive ? ToolStatusRefreshIntervalWhileEquipping : ToolStatusRefreshInterval);
        }

        private static void EnsureNetEquipped(HeartopiaComplete host, float now)
        {
            if (host == null)
            {
                return;
            }

            netEquipRequestActive = true;

            if (now >= nextNetEquipAttemptAt)
            {
                host.EquipHandTool(5);
                nextNetEquipAttemptAt = now + NetEquipRetryInterval;
                nextToolStatusRefreshAt = now + ToolStatusRefreshIntervalWhileEquipping;
                lastStatus = "Equipping net...";
                Log("Net missing; sent equip request.");
                return;
            }

            lastStatus = "Waiting for net equip...";
        }
    }
}
