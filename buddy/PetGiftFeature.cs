using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HeartopiaMod
{
    // One-shot "Claim pet gifts". TakePetGiftCommand offers a loaded Meow/Dog when the local
    // player owns it, animalComponentData.haveGift is set, movementComponent.isInAir is false,
    // and CheckInteract() is true. The button sends those netIds through PetModule.TakeGift.
    // That instance method is what fills AnimalGiftTakeNetworkCommand.Host; the scalar
    // SendCommand helper cannot. CatPresentChangedEvent only tracks the cat gift icon, and
    // PetTimeEvent is the photo after a take — neither is this set (a dog is in it).
    public partial class HeartopiaComplete
    {
        private const string PetGiftTag = "PetGift";
        private const string PetGiftModuleTypeName = "XDTGUI.Module.Pet.PetModule";
        private const string PetGiftMeowClassName = "XDTLevelAndEntity.Gameplay.Component.Meow.MeowComponent";
        private const string PetGiftDogClassName = "XDTLevelAndEntity.Gameplay.Component.Dog.DogComponent";
        private const string PetGiftAnimalClassName = "XDTLevelAndEntity.Gameplay.Component.Animal.AnimalComponent";
        private const string PetGiftMovementClassName = "XDTLevelAndEntity.Gameplay.Component.Animal.AnimalMovementComponent";
        private const float PetGiftDelayBetweenTakesSeconds = 0.45f;

        private IntPtr petGiftMeowClass = IntPtr.Zero;
        private IntPtr petGiftDogClass = IntPtr.Zero;
        private IntPtr petGiftMeowCheckInteractMethod = IntPtr.Zero;
        private IntPtr petGiftDogCheckInteractMethod = IntPtr.Zero;
        private IntPtr petGiftGetMovementMethod = IntPtr.Zero;
        private IntPtr petGiftGetIsInAirMethod = IntPtr.Zero;
        private IntPtr petGiftTakeGiftMethod = IntPtr.Zero;
        private bool petGiftResolveRegistered;
        private object petGiftClaimCoroutine;

        private void EnsurePetGiftResolveRegistered()
        {
            if (this.petGiftResolveRegistered)
            {
                return;
            }

            this.petGiftResolveRegistered = true;
            this.RegisterWorldReadyCallback(PetGiftTag, this.TryResolvePetGiftOnWorldReady);
        }

        private bool PetGiftHandlesReady()
        {
            return this.petGiftMeowClass != IntPtr.Zero
                && this.petGiftDogClass != IntPtr.Zero
                && this.petGiftMeowCheckInteractMethod != IntPtr.Zero
                && this.petGiftDogCheckInteractMethod != IntPtr.Zero
                && this.petGiftGetMovementMethod != IntPtr.Zero
                && this.petGiftGetIsInAirMethod != IntPtr.Zero
                && this.petGiftTakeGiftMethod != IntPtr.Zero;
        }

        private bool TryResolvePetGiftOnWorldReady()
        {
            if (this.PetGiftHandlesReady())
            {
                return true;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return false;
            }

            if (this.petGiftMeowClass == IntPtr.Zero)
            {
                this.petGiftMeowClass = this.FindAuraMonoClassByFullName(PetGiftMeowClassName);
            }

            if (this.petGiftDogClass == IntPtr.Zero)
            {
                this.petGiftDogClass = this.FindAuraMonoClassByFullName(PetGiftDogClassName);
            }

            // Meow overrides CheckInteract. Dog does not, so the hierarchy walk lands on
            // AnimalComponent.CheckInteract. Invoke the concrete method: mono_runtime_invoke on
            // the virtual declaration does not reliably reach the override.
            if (this.petGiftMeowCheckInteractMethod == IntPtr.Zero && this.petGiftMeowClass != IntPtr.Zero)
            {
                this.petGiftMeowCheckInteractMethod = this.FindAuraMonoMethodOnHierarchy(this.petGiftMeowClass, "CheckInteract", 0);
            }

            if (this.petGiftDogCheckInteractMethod == IntPtr.Zero && this.petGiftDogClass != IntPtr.Zero)
            {
                this.petGiftDogCheckInteractMethod = this.FindAuraMonoMethodOnHierarchy(this.petGiftDogClass, "CheckInteract", 0);
            }

            if (this.petGiftGetMovementMethod == IntPtr.Zero)
            {
                IntPtr animalClass = this.FindAuraMonoClassByFullName(PetGiftAnimalClassName);
                if (animalClass != IntPtr.Zero)
                {
                    this.petGiftGetMovementMethod = this.FindAuraMonoMethodOnHierarchy(animalClass, "get_movementComponent", 0);
                }
            }

            if (this.petGiftGetIsInAirMethod == IntPtr.Zero)
            {
                IntPtr movementClass = this.FindAuraMonoClassByFullName(PetGiftMovementClassName);
                if (movementClass != IntPtr.Zero)
                {
                    this.petGiftGetIsInAirMethod = this.FindAuraMonoMethodOnHierarchy(movementClass, "get_isInAir", 0);
                }
            }

            if (this.petGiftTakeGiftMethod == IntPtr.Zero)
            {
                IntPtr moduleClass = this.FindAuraMonoClassByFullName(PetGiftModuleTypeName);
                if (moduleClass != IntPtr.Zero)
                {
                    this.petGiftTakeGiftMethod = this.FindAuraMonoMethodOnHierarchy(moduleClass, "TakeGift", 1);
                }
            }

            if (!this.PetGiftHandlesReady())
            {
                FeatureLog.Fail(PetGiftTag, "resolve pending");
                return false;
            }

            FeatureLog.Once(PetGiftTag, "resolved", "resolved MeowComponent, DogComponent, CheckInteract, movement, PetModule.TakeGift");
            return true;
        }

        private void StartPetGiftClaim()
        {
            if (this.petGiftClaimCoroutine != null)
            {
                this.AddMenuNotification("Pet gift claim already running", new Color(0.45f, 0.88f, 1f));
                return;
            }

            this.petGiftClaimCoroutine = ModCoroutines.Start(this.PetGiftClaimRoutine());
        }

        private IEnumerator PetGiftClaimRoutine()
        {
            try
            {
                List<uint> netIds = new List<uint>();
                if (!this.TryCollectOwnedPetGiftNetIds(netIds, out string status))
                {
                    FeatureLog.Fail(PetGiftTag, "claim stopped: " + status);
                    this.AddMenuNotification("Pet gifts: " + status, new Color(0.45f, 0.88f, 1f));
                    yield break;
                }

                if (netIds.Count == 0)
                {
                    FeatureLog.Life(PetGiftTag, "no claimable pet gifts");
                    this.AddMenuNotification("Pet gifts: none to claim", new Color(0.45f, 0.88f, 1f));
                    yield break;
                }

                int claimed = 0;
                int failed = 0;
                FeatureLog.Life(PetGiftTag, "claim started count=" + netIds.Count);
                for (int i = 0; i < netIds.Count; i++)
                {
                    uint netId = netIds[i];
                    if (!this.TryInvokePetModuleTakeGift(netId, out string takeStatus))
                    {
                        failed++;
                        FeatureLog.Fail(PetGiftTag, "TakeGift failed netId=" + netId + ": " + takeStatus);
                        break;
                    }

                    claimed++;
                    FeatureLog.Life(PetGiftTag, "TakeGift ok netId=" + netId);
                    if (i + 1 < netIds.Count)
                    {
                        yield return ModWait.Realtime(PetGiftDelayBetweenTakesSeconds);
                    }
                }

                FeatureLog.Life(PetGiftTag, "claim done claimed=" + claimed + " failed=" + failed);
                this.AddMenuNotification(
                    "Pet gifts: " + claimed + " claimed" + (failed > 0 ? ", " + failed + " failed" : string.Empty),
                    claimed > 0 ? new Color(0.45f, 1f, 0.55f) : new Color(0.45f, 0.88f, 1f));
            }
            finally
            {
                this.petGiftClaimCoroutine = null;
            }
        }

        // Synchronous. Component, nested-data, and movement pins all die in this finally,
        // before the caller yields. Only uint netIds leave.
        private bool TryCollectOwnedPetGiftNetIds(List<uint> netIds, out string status)
        {
            if (netIds == null)
            {
                status = "not ready";
                return false;
            }

            netIds.Clear();
            if (!this.PetGiftHandlesReady())
            {
                status = "not ready";
                return false;
            }

            if (!this.TryGetLocalPlayerNetId(out uint localNetId) || localNetId == 0U)
            {
                status = "local player unavailable";
                return false;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || auraMonoRuntimeInvoke == null)
            {
                status = "not ready";
                return false;
            }

            List<uint> pins = new List<uint>();
            try
            {
                this.CollectPetGiftNetIds(this.petGiftMeowClass, this.petGiftMeowCheckInteractMethod, localNetId, pins, netIds);
                this.CollectPetGiftNetIds(this.petGiftDogClass, this.petGiftDogCheckInteractMethod, localNetId, pins, netIds);
                status = "ok";
                return true;
            }
            finally
            {
                FreeAuraMonoPins(pins);
            }
        }

        private void CollectPetGiftNetIds(IntPtr componentClass, IntPtr checkInteractMethod, uint localNetId, List<uint> pins, List<uint> netIds)
        {
            if (!this.TryAuraMonoGetComponentObjects(componentClass, out List<IntPtr> components, pins)
                || components == null)
            {
                return;
            }

            for (int i = 0; i < components.Count; i++)
            {
                this.TryAcceptPetGiftComponent(components[i], checkInteractMethod, localNetId, pins, netIds);
            }
        }

        private bool TryAcceptPetGiftComponent(IntPtr component, IntPtr checkInteractMethod, uint localNetId, List<uint> pins, List<uint> netIds)
        {
            if (component == IntPtr.Zero
                || !this.TryGetMonoObjectMember(component, "_petComponentData", out IntPtr petData)
                || petData == IntPtr.Zero
                || !this.TryPinPetGiftObject(petData, pins))
            {
                return false;
            }

            if (!this.TryGetMonoUInt32Member(petData, "ownerNetId", out uint ownerNetId) || ownerNetId != localNetId)
            {
                return false;
            }

            if (!this.TryGetMonoObjectMember(petData, "animalComponentData", out IntPtr animalData)
                || animalData == IntPtr.Zero
                || !this.TryPinPetGiftObject(animalData, pins))
            {
                return false;
            }

            if (!this.TryGetMonoBoolMember(animalData, "haveGift", out bool haveGift) || !haveGift)
            {
                return false;
            }

            if (!this.TryGetMonoUInt32Member(animalData, "netId", out uint netId) || netId == 0U)
            {
                return false;
            }

            if (!this.TryPetGiftMovementOnGround(component, pins))
            {
                return false;
            }

            if (!this.TryPetGiftCheckInteract(component, checkInteractMethod))
            {
                return false;
            }

            netIds.Add(netId);
            return true;
        }

        private bool TryPinPetGiftObject(IntPtr obj, List<uint> pins)
        {
            uint pin = AuraMonoPinNew(obj);
            if (pin == 0U)
            {
                return false;
            }

            pins.Add(pin);
            return true;
        }

        private unsafe bool TryPetGiftMovementOnGround(IntPtr component, List<uint> pins)
        {
            if (this.petGiftGetMovementMethod == IntPtr.Zero
                || this.petGiftGetIsInAirMethod == IntPtr.Zero
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            IntPtr exc = IntPtr.Zero;
            IntPtr movement = auraMonoRuntimeInvoke(this.petGiftGetMovementMethod, component, IntPtr.Zero, ref exc);
            if (exc != IntPtr.Zero || movement == IntPtr.Zero || !this.TryPinPetGiftObject(movement, pins))
            {
                return false;
            }

            exc = IntPtr.Zero;
            IntPtr boxed = auraMonoRuntimeInvoke(this.petGiftGetIsInAirMethod, movement, IntPtr.Zero, ref exc);
            if (exc != IntPtr.Zero || boxed == IntPtr.Zero || !this.TryUnboxMonoBoolean(boxed, out bool inAir))
            {
                return false;
            }

            return !inAir;
        }

        private unsafe bool TryPetGiftCheckInteract(IntPtr component, IntPtr method)
        {
            if (method == IntPtr.Zero || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            IntPtr exc = IntPtr.Zero;
            IntPtr boxed = auraMonoRuntimeInvoke(method, component, IntPtr.Zero, ref exc);
            return exc == IntPtr.Zero
                && boxed != IntPtr.Zero
                && this.TryUnboxMonoBoolean(boxed, out bool canInteract)
                && canInteract;
        }

        private unsafe bool TryInvokePetModuleTakeGift(uint netId, out string status)
        {
            status = "TakeGift unavailable";
            if (netId == 0U || this.petGiftTakeGiftMethod == IntPtr.Zero || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                status = "AuraMono not ready";
                return false;
            }

            if (!this.TryResolveAuraMonoModule(PetGiftModuleTypeName, out IntPtr module) || module == IntPtr.Zero)
            {
                status = "PetModule missing";
                return false;
            }

            try
            {
                IntPtr* args = stackalloc IntPtr[1];
                args[0] = (IntPtr)(&netId);
                IntPtr exc = IntPtr.Zero;
                auraMonoRuntimeInvoke(this.petGiftTakeGiftMethod, module, (IntPtr)args, ref exc);
                if (exc != IntPtr.Zero)
                {
                    status = "TakeGift failed";
                    return false;
                }

                status = "ok";
                return true;
            }
            catch (Exception ex)
            {
                status = ex.Message;
                return false;
            }
        }
    }
}
