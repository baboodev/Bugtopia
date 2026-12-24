using System;
using UnityEngine;

namespace HeartopiaMod
{
    public partial class HeartopiaComplete
    {
        private const int VehicleTeleportHoldFrames = 24;

        private static readonly string[] VehicleTeleportProtocolImages =
        {
            "XDTDataAndProtocol", "XDTDataAndProtocol.dll",
            "Client", "Client.dll",
            "Assembly-CSharp", "Assembly-CSharp.dll",
        };

        private int vehicleTeleportHoldFrames;
        private Vector3 vehicleTeleportTargetPos;
        private bool vehicleTeleportHasTargetRot;
        private Quaternion vehicleTeleportTargetRot;
        private AuraMonoObjectCache vehicleTeleportComponentCache;
        private AuraMonoObjectCache vehicleTeleportControllerCache;
        private IntPtr vehicleTeleportTransformMethod;
        private bool vehicleTeleportTransformMethodResolved;
        private bool vehicleTeleportTransformMethodResolveFailed;
        private IntPtr vehicleTeleportWorldToLocalMethod;
        private bool vehicleTeleportWorldToLocalResolved;
        private bool vehicleTeleportWorldToLocalResolveFailed;
        private bool vehicleTeleportWorldToLocalFailLogged;

        private bool TryTeleportVehicleToLocation(Vector3 targetPos, Quaternion? targetRot)
        {
            if (!this.IsPlayerDrivingVehicle())
            {
                return false;
            }

            if (this.TryGetSelfEntityVehicleComponentMono() == IntPtr.Zero)
            {
                return false;
            }

            this.EnsureNoclipVehicleAuraMono(logIfPending: true);
            if (!this.noclipVehicleAuraReady)
            {
                return false;
            }

            if (!this.TryResolveNoclipVehicleContext(out IntPtr vehicleComponentObj, out IntPtr vehicleControllerObj, out _))
            {
                return false;
            }

            if (!this.TryGetMonoObjectMember(vehicleComponentObj, "entity", out IntPtr entityObj)
                || entityObj == IntPtr.Zero
                || !this.TryGetMonoUInt32Member(entityObj, "netId", out uint vehicleNetId)
                || vehicleNetId == 0)
            {
                return false;
            }

            float yAxis;
            if (targetRot.HasValue)
            {
                yAxis = targetRot.Value.eulerAngles.y;
            }
            else if (this.TryGetNoclipSelfAnchorPose(out _, out Quaternion selfRot, out bool hasSelfRot, out _) && hasSelfRot)
            {
                yAxis = selfRot.eulerAngles.y;
            }
            else
            {
                GameObject facingSkeleton = this.GetVerifiedLocalPlayerSkeleton();
                yAxis = facingSkeleton != null ? facingSkeleton.transform.eulerAngles.y : 0f;
            }

            this.ActivateNoclipVehicleDrivingOverride(vehicleComponentObj, vehicleControllerObj);
            this.ApplyNoclipVehicleWorldPlace(vehicleComponentObj, targetPos);
            if (targetRot.HasValue)
            {
                Vector3 flatDir = targetRot.Value * Vector3.forward;
                flatDir.y = 0f;
                if (flatDir.sqrMagnitude >= 0.04f)
                {
                    this.ApplyNoclipVehicleFacing(vehicleComponentObj, targetPos, targetRot.Value, flatDir);
                }
            }

            Quaternion sendRot = targetRot.HasValue ? targetRot.Value : Quaternion.Euler(0f, yAxis, 0f);
            this.TrySendVehicleTransformCommand(vehicleComponentObj, vehicleNetId, targetPos, sendRot, yAxis, 0f);

            this.vehicleTeleportComponentCache.Set(vehicleComponentObj);
            this.vehicleTeleportControllerCache.Set(vehicleControllerObj);
            this.vehicleTeleportTargetPos = targetPos;
            this.vehicleTeleportHasTargetRot = targetRot.HasValue;
            if (targetRot.HasValue)
            {
                this.vehicleTeleportTargetRot = targetRot.Value;
            }

            this.vehicleTeleportHoldFrames = VehicleTeleportHoldFrames;
            int passengerCount = this.TryVehicleTeleportCountPassengers(vehicleComponentObj);
            ModLogger.Msg(
                "[VehicleTeleport] warped vehicle netId="
                + vehicleNetId
                + " to "
                + targetPos.ToString("F1")
                + (passengerCount > 0 ? (" (+ " + passengerCount + " passenger(s))") : string.Empty));
            return true;
        }

        private void ProcessVehicleTeleportOnLateUpdate()
        {
            if (this.noclipEnabled || this.vehicleTeleportHoldFrames <= 0)
            {
                return;
            }

            this.vehicleTeleportComponentCache.TryGet(out IntPtr vehicleComponentObj);
            this.vehicleTeleportControllerCache.TryGet(out IntPtr vehicleControllerObj);
            if (vehicleComponentObj == IntPtr.Zero)
            {
                this.vehicleTeleportHoldFrames = 0;
                return;
            }

            this.ActivateNoclipVehicleDrivingOverride(vehicleComponentObj, vehicleControllerObj);
            this.ApplyNoclipVehicleWorldPlace(vehicleComponentObj, this.vehicleTeleportTargetPos);
            if (this.vehicleTeleportHasTargetRot)
            {
                Vector3 flatDir = this.vehicleTeleportTargetRot * Vector3.forward;
                flatDir.y = 0f;
                if (flatDir.sqrMagnitude >= 0.04f)
                {
                    this.ApplyNoclipVehicleFacing(
                        vehicleComponentObj,
                        this.vehicleTeleportTargetPos,
                        this.vehicleTeleportTargetRot,
                        flatDir);
                }
            }

            this.vehicleTeleportHoldFrames--;
            if (this.vehicleTeleportHoldFrames <= 0)
            {
                this.RestoreNoclipVehicleDrivingState(vehicleComponentObj, vehicleControllerObj);
                this.vehicleTeleportComponentCache.Clear();
                this.vehicleTeleportControllerCache.Clear();
            }
        }

        private int TryVehicleTeleportCountPassengers(IntPtr vehicleComponentObj)
        {
            if (vehicleComponentObj == IntPtr.Zero
                || auraMonoObjectGetClass == null
                || auraMonoClassGetMethodFromName == null
                || auraMonoRuntimeInvoke == null)
            {
                return 0;
            }

            IntPtr vehicleClass = auraMonoObjectGetClass(vehicleComponentObj);
            IntPtr getAllMethod = this.FindAuraMonoMethodOnHierarchy(vehicleClass, "GetAllPassenger", 0);
            if (getAllMethod == IntPtr.Zero)
            {
                return 0;
            }

            IntPtr exc = IntPtr.Zero;
            IntPtr listObj = auraMonoRuntimeInvoke(getAllMethod, vehicleComponentObj, IntPtr.Zero, ref exc);
            if (exc != IntPtr.Zero || listObj == IntPtr.Zero)
            {
                return 0;
            }

            System.Collections.Generic.List<IntPtr> items = new System.Collections.Generic.List<IntPtr>();
            System.Collections.Generic.List<uint> itemPins = new System.Collections.Generic.List<uint>();
            try
            {
                if (!this.TryEnumerateAuraMonoCollectionItems(listObj, items, itemPins))
                {
                    return 0;
                }

                int count = items.Count;
                if (this.TryGetSelfPlayerNetId(out uint selfNetId) && selfNetId != 0)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        if (items[i] != IntPtr.Zero
                            && this.TryUnboxMonoUInt32(items[i], out uint passengerNetId)
                            && passengerNetId == selfNetId)
                        {
                            count--;
                            break;
                        }
                    }
                }

                return Math.Max(0, count);
            }
            finally
            {
                FreeAuraMonoPins(itemPins);
            }
        }

        private bool TryEnsureVehicleTeleportTransformMethod()
        {
            if (this.vehicleTeleportTransformMethodResolved)
            {
                return this.vehicleTeleportTransformMethod != IntPtr.Zero;
            }

            if (this.vehicleTeleportTransformMethodResolveFailed)
            {
                return false;
            }

            IntPtr protocolClass = this.ResolveVehicleBypassClass(
                "XDTDataAndProtocol.ProtocolService.Vehicle",
                "VehicleProtocolManager",
                VehicleTeleportProtocolImages,
                "XDTDataAndProtocol.ProtocolService.Vehicle.VehicleProtocolManager");
            if (protocolClass == IntPtr.Zero)
            {
                protocolClass = this.FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.Vehicle.VehicleProtocolManager");
            }

            if (protocolClass != IntPtr.Zero)
            {
                this.vehicleTeleportTransformMethod = this.FindVehicleBypassMethod(
                    protocolClass,
                    "VehicleTransform",
                    6);
            }

            this.vehicleTeleportTransformMethodResolved = true;
            if (this.vehicleTeleportTransformMethod == IntPtr.Zero)
            {
                this.vehicleTeleportTransformMethodResolveFailed = true;
                return false;
            }

            return true;
        }

        // VehicleProtocolManager.VehicleTransform(netId, pos, yAxis, speed, platformNetId, platformVersion)
        // — the same post the game makes from SelfVehicleController.PostStateCommand. Shared: the
        // teleport warp sends one (speed 0), noclip streams them at the movement tick rate
        // (NoclipFeature.cs). Optional Mono parameters still count, so the lookup and invoke use argc 6.
        private unsafe bool TrySendVehicleTransformCommand(
            IntPtr vehicleComponentObj,
            uint vehicleNetId,
            Vector3 position,
            Quaternion rotation,
            float yAxis,
            float vehicleSpeed)
        {
            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            if (!this.TryEnsureVehicleTeleportTransformMethod())
            {
                return false;
            }

            uint platformNetId = 0u;
            uint platformVersion = 0u;
            this.TryPrepareVehicleTransformPlatformSpace(
                vehicleComponentObj,
                ref position,
                ref rotation,
                ref yAxis,
                out platformNetId,
                out platformVersion);

            uint netId = vehicleNetId;
            Vector3 pos = position;
            float axis = yAxis;
            float speed = vehicleSpeed;
            uint platNetId = platformNetId;
            uint platVersion = platformVersion;
            IntPtr exc = IntPtr.Zero;
            IntPtr* args = stackalloc IntPtr[6];
            args[0] = (IntPtr)(&netId);
            args[1] = (IntPtr)(&pos);
            args[2] = (IntPtr)(&axis);
            args[3] = (IntPtr)(&speed);
            args[4] = (IntPtr)(&platNetId);
            args[5] = (IntPtr)(&platVersion);
            auraMonoRuntimeInvoke(this.vehicleTeleportTransformMethod, IntPtr.Zero, (IntPtr)args, ref exc);
            return exc == IntPtr.Zero;
        }

        // Mirrors SelfVehicleController.PostStateCommand: GetDrivingPlatform, read
        // DrivingPlatformNetId / DrivingPlatformVersion, WorldToLocal when the Hierarchy exists.
        // Unread ids stay 0. Conversion is skipped (world pose + 0,0) if WorldToLocal cannot run.
        private void TryPrepareVehicleTransformPlatformSpace(
            IntPtr vehicleComponentObj,
            ref Vector3 position,
            ref Quaternion rotation,
            ref float yAxis,
            out uint platformNetId,
            out uint platformVersion)
        {
            platformNetId = 0u;
            platformVersion = 0u;
            if (vehicleComponentObj == IntPtr.Zero || auraMonoObjectGetClass == null || auraMonoRuntimeInvoke == null)
            {
                return;
            }

            uint componentPin = AuraMonoPinNew(vehicleComponentObj);
            uint platformPin = 0u;
            try
            {
                IntPtr componentObj = componentPin != 0u ? AuraMonoPinTarget(componentPin) : vehicleComponentObj;
                if (componentObj == IntPtr.Zero)
                {
                    return;
                }

                if (!this.TryGetVehicleDrivingPlatform(componentObj, out IntPtr platformObj) || platformObj == IntPtr.Zero)
                {
                    return;
                }

                if (componentPin != 0u)
                {
                    IntPtr refreshedComponent = AuraMonoPinTarget(componentPin);
                    if (refreshedComponent != IntPtr.Zero)
                    {
                        componentObj = refreshedComponent;
                    }
                }

                platformPin = AuraMonoPinNew(platformObj);
                if (platformPin != 0u)
                {
                    IntPtr pinnedPlatform = AuraMonoPinTarget(platformPin);
                    if (pinnedPlatform != IntPtr.Zero)
                    {
                        platformObj = pinnedPlatform;
                    }
                }

                if (!this.TryReadVehicleDrivingPlatformIds(componentObj, out platformNetId, out platformVersion)
                    || platformNetId == 0u)
                {
                    platformNetId = 0u;
                    platformVersion = 0u;
                    return;
                }

                if (platformPin != 0u)
                {
                    IntPtr refreshedPlatform = AuraMonoPinTarget(platformPin);
                    if (refreshedPlatform != IntPtr.Zero)
                    {
                        platformObj = refreshedPlatform;
                    }
                }

                Vector3 localPos = position;
                Quaternion localRot = rotation;
                if (!this.TryInvokeMovePlatformWorldToLocal(platformObj, ref localPos, ref localRot))
                {
                    platformNetId = 0u;
                    platformVersion = 0u;
                    if (!this.vehicleTeleportWorldToLocalFailLogged)
                    {
                        this.vehicleTeleportWorldToLocalFailLogged = true;
                        ModLogger.Msg("[VehicleTeleport] MovePlatformSpaceUtil.WorldToLocal unavailable; posting world pose with platform ids 0.");
                    }

                    return;
                }

                position = localPos;
                rotation = localRot;
                yAxis = localRot.eulerAngles.y;
            }
            finally
            {
                AuraMonoPinFree(platformPin);
                AuraMonoPinFree(componentPin);
            }
        }

        private bool TryGetVehicleDrivingPlatform(IntPtr vehicleComponentObj, out IntPtr platformObj)
        {
            platformObj = IntPtr.Zero;
            IntPtr vehicleClass = auraMonoObjectGetClass(vehicleComponentObj);
            if (vehicleClass == IntPtr.Zero)
            {
                return false;
            }

            IntPtr getPlatform = this.FindAuraMonoMethodOnHierarchy(vehicleClass, "GetDrivingPlatform", 0);
            if (getPlatform == IntPtr.Zero)
            {
                return false;
            }

            IntPtr exc = IntPtr.Zero;
            platformObj = auraMonoRuntimeInvoke(getPlatform, vehicleComponentObj, IntPtr.Zero, ref exc);
            return exc == IntPtr.Zero;
        }

        private bool TryReadVehicleDrivingPlatformIds(IntPtr vehicleComponentObj, out uint platformNetId, out uint platformVersion)
        {
            platformNetId = 0u;
            platformVersion = 0u;
            if (!this.TryGetMonoUInt32Member(vehicleComponentObj, "DrivingPlatformNetId", out platformNetId)
                && !this.TryGetMonoUInt32Member(vehicleComponentObj, "<DrivingPlatformNetId>k__BackingField", out platformNetId))
            {
                return false;
            }

            if (platformNetId == 0u)
            {
                platformVersion = 0u;
                return true;
            }

            if (!this.TryGetMonoUInt32Member(vehicleComponentObj, "DrivingPlatformVersion", out platformVersion)
                && !this.TryGetMonoUInt32Member(vehicleComponentObj, "<DrivingPlatformVersion>k__BackingField", out platformVersion))
            {
                platformVersion = 0u;
            }

            return true;
        }

        private bool TryEnsureVehicleTeleportWorldToLocalMethod()
        {
            if (this.vehicleTeleportWorldToLocalResolved)
            {
                return this.vehicleTeleportWorldToLocalMethod != IntPtr.Zero;
            }

            if (this.vehicleTeleportWorldToLocalResolveFailed)
            {
                return false;
            }

            IntPtr utilClass = this.ResolveVehicleBypassClass(
                "XDTLevelAndEntity.Gameplay.Component.MovePlatform",
                "MovePlatformSpaceUtil",
                VehicleBypassLevelEntityImages,
                "XDTLevelAndEntity.Gameplay.Component.MovePlatform.MovePlatformSpaceUtil");
            if (utilClass == IntPtr.Zero)
            {
                utilClass = this.FindAuraMonoClassByFullName(
                    "ScriptsRefactory.LevelAndEntity.Gameplay.Component.MovePlatform.MovePlatformSpaceUtil");
            }

            if (utilClass != IntPtr.Zero)
            {
                this.vehicleTeleportWorldToLocalMethod = this.FindVehicleBypassMethod(utilClass, "WorldToLocal", 3);
            }

            this.vehicleTeleportWorldToLocalResolved = true;
            if (this.vehicleTeleportWorldToLocalMethod == IntPtr.Zero)
            {
                this.vehicleTeleportWorldToLocalResolveFailed = true;
                return false;
            }

            return true;
        }

        private unsafe bool TryInvokeMovePlatformWorldToLocal(IntPtr platformObj, ref Vector3 position, ref Quaternion rotation)
        {
            if (platformObj == IntPtr.Zero || !this.TryEnsureVehicleTeleportWorldToLocalMethod())
            {
                return false;
            }

            Vector3 pos = position;
            Quaternion rot = rotation;
            IntPtr exc = IntPtr.Zero;
            IntPtr* args = stackalloc IntPtr[3];
            args[0] = platformObj;
            args[1] = (IntPtr)(&pos);
            args[2] = (IntPtr)(&rot);
            auraMonoRuntimeInvoke(this.vehicleTeleportWorldToLocalMethod, IntPtr.Zero, (IntPtr)args, ref exc);
            if (exc != IntPtr.Zero)
            {
                return false;
            }

            position = pos;
            rotation = rot;
            return true;
        }
    }
}
