using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppInterop.Runtime.Runtime;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

using UnityObject = UnityEngine.Object;
using Il2CppType = Il2CppSystem.Type;
using Il2CppFieldInfo = Il2CppSystem.Reflection.FieldInfo;
using Il2CppMethodInfo = Il2CppSystem.Reflection.MethodInfo;
using Il2CppPropertyInfo = Il2CppSystem.Reflection.PropertyInfo;
using Il2CppBindingFlags = Il2CppSystem.Reflection.BindingFlags;
using Il2CppObject = Il2CppSystem.Object;
using Object = UnityEngine.Object;


namespace HeartopiaMod
{
    public partial class HeartopiaComplete
    {
        // UGUI port of the old IMGUI crosshair (HeartopiaComplete.UguiOverlay.cs owns the canvas and
        // the pools). Geometry and colours are unchanged — the same 5 shadow quads then 5 foreground
        // quads, in the same order, so the visual result is identical. Called from the overlay frame
        // driver instead of OnGUI; leasing nothing when hidden is what makes it disappear, because
        // EndUguiOverlayFrame parks every element that was not leased.
        private void DrawMouseLookCrosshairUgui()
        {
            if (!this.mouseLookCaptureActive || !this.showMouseLookCrosshair)
            {
                return;
            }

            this.EnsureUiPrimitiveTextures();

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;
            float dotSize = 4f;
            float gap = 6f;
            float armLength = 8f;
            float armThickness = 2f;

            Rect dot = new Rect(centerX - dotSize * 0.5f, centerY - dotSize * 0.5f, dotSize, dotSize);
            Rect top = new Rect(centerX - armThickness * 0.5f, centerY - gap - armLength, armThickness, armLength);
            Rect bottom = new Rect(centerX - armThickness * 0.5f, centerY + gap, armThickness, armLength);
            Rect left = new Rect(centerX - gap - armLength, centerY - armThickness * 0.5f, armLength, armThickness);
            Rect right = new Rect(centerX + gap, centerY - armThickness * 0.5f, armLength, armThickness);

            Color shadow = new Color(0f, 0f, 0f, 0.4f);
            Texture white = Texture2D.whiteTexture;

            this.UguiOverlayDrawTexture(new Rect(dot.x - 1f, dot.y - 1f, dot.width + 2f, dot.height + 2f), this.uiCircleTexture, shadow);
            this.UguiOverlayDrawTexture(new Rect(top.x - 1f, top.y - 1f, top.width + 2f, top.height + 2f), white, shadow);
            this.UguiOverlayDrawTexture(new Rect(bottom.x - 1f, bottom.y - 1f, bottom.width + 2f, bottom.height + 2f), white, shadow);
            this.UguiOverlayDrawTexture(new Rect(left.x - 1f, left.y - 1f, left.width + 2f, left.height + 2f), white, shadow);
            this.UguiOverlayDrawTexture(new Rect(right.x - 1f, right.y - 1f, right.width + 2f, right.height + 2f), white, shadow);

            Color fill = new Color(1f, 1f, 1f, 0.95f);
            this.UguiOverlayDrawTexture(dot, this.uiCircleTexture, fill);
            this.UguiOverlayDrawTexture(top, white, fill);
            this.UguiOverlayDrawTexture(bottom, white, fill);
            this.UguiOverlayDrawTexture(left, white, fill);
            this.UguiOverlayDrawTexture(right, white, fill);
        }

        // ----------------------------------------------------------------------------------------
        // Input-ownership registry
        // ----------------------------------------------------------------------------------------
        // One source of truth for "which mod UI surface should the game ignore input for right
        // now", queried by BOTH gates that previously hand-enumerated the same ad hoc booleans:
        //   - click-blocking:    UpdateGameUiClickBlockState (below)
        //   - movement-blocking: ShouldBlockGameplayInput (HeartopiaComplete.cs)
        // The two gates stay asymmetric BY DESIGN:
        //   - MODAL surfaces (mod menu, UGUI shell): while visible, block clicks unconditionally
        //     (regardless of pointer position) AND count toward movement-blocking (which the
        //     consumer further gates on the user's blockGameUiWhenMenuOpen setting).
        //   - FLOATING surfaces (building move panel, quest assistant window, UGUI PoC): block
        //     clicks only while visible AND pointer-over, bump the blockInputReleaseUntil grace
        //     timer while pointer-over, and never contribute to movement-blocking.
        // Registration is idempotent by name (same idiom as RegisterUguiThemeRebuilder).
        // Delegates MUST read live instance fields on every call (e.g. () => this.uguiShell !=
        // null && ...) — never capture a window handle object into the closure, or a theme-reload
        // rebuild (which destroys and recreates the handle) leaves the registry checking a stale,
        // destroyed window forever.

        private sealed class InputOwnershipSurface
        {
            public string Name;
            public bool IsModal;
            public Func<bool> IsVisible;
            public Func<bool> IsPointerOver; // floating surfaces only; null/unused when IsModal
            public bool WarnedVisible;       // one-shot failure logs (aggregates run every frame)
            public bool WarnedPointerOver;
        }

        private readonly List<InputOwnershipSurface> inputOwnershipSurfaces = new List<InputOwnershipSurface>();

        // Idempotent by name — re-registering under the same name updates the entry in place.
        private void RegisterInputOwnershipSurface(string name, bool isModal, Func<bool> isVisible, Func<bool> isPointerOver)
        {
            if (string.IsNullOrEmpty(name) || isVisible == null)
            {
                return;
            }

            InputOwnershipSurface entry = new InputOwnershipSurface
            {
                Name = name,
                IsModal = isModal,
                IsVisible = isVisible,
                IsPointerOver = isPointerOver
            };
            for (int i = 0; i < this.inputOwnershipSurfaces.Count; i++)
            {
                if (this.inputOwnershipSurfaces[i].Name == name)
                {
                    this.inputOwnershipSurfaces[i] = entry;
                    return;
                }
            }
            this.inputOwnershipSurfaces.Add(entry);
        }

        // Phase 5: no surfaces register at init anymore. The IMGUI trio ("ModMenu" reading
        // showMenu, plus the two IMGUI floating panels) is retired; every surviving surface is
        // UGUI and registers itself on first build — shell = MODAL
        // (HeartopiaComplete.UguiShell.cs), building move panel / quest assistant window =
        // floating (HeartopiaComplete.UguiBuildingContent.cs /
        // HeartopiaComplete.UguiQuestAssistantWindowContent.cs).

        // Per-entry guarded reads: one broken delegate must never take down the aggregate or the
        // frame (same defensive convention as ProcessUguiKitThemeOnUpdate), and must fail OPEN
        // (returning false = don't block) so a broken surface can't wedge game input. Logged once
        // per entry, not per frame.
        private bool InputSurfaceVisibleSafe(InputOwnershipSurface entry)
        {
            try
            {
                return entry.IsVisible != null && entry.IsVisible();
            }
            catch (Exception ex)
            {
                if (!entry.WarnedVisible)
                {
                    entry.WarnedVisible = true;
                    ModLogger.Msg("[InputOwnership] '" + entry.Name + "' visibility check failed: " + ex.Message);
                }
                return false;
            }
        }

        private bool InputSurfacePointerOverSafe(InputOwnershipSurface entry)
        {
            try
            {
                return entry.IsPointerOver != null && entry.IsPointerOver();
            }
            catch (Exception ex)
            {
                if (!entry.WarnedPointerOver)
                {
                    entry.WarnedPointerOver = true;
                    ModLogger.Msg("[InputOwnership] '" + entry.Name + "' pointer-over check failed: " + ex.Message);
                }
                return false;
            }
        }

        // Movement-blocking aggregate: any MODAL surface visible. Floating surfaces never count.
        private bool IsAnyModalInputSurfaceOpen()
        {
            for (int i = 0; i < this.inputOwnershipSurfaces.Count; i++)
            {
                InputOwnershipSurface entry = this.inputOwnershipSurfaces[i];
                if (entry.IsModal && this.InputSurfaceVisibleSafe(entry))
                {
                    return true;
                }
            }
            return false;
        }

        // Grace-bump aggregate: any FLOATING surface visible with the pointer currently over it.
        private bool IsAnyFloatingInputSurfacePointerOver()
        {
            for (int i = 0; i < this.inputOwnershipSurfaces.Count; i++)
            {
                InputOwnershipSurface entry = this.inputOwnershipSurfaces[i];
                if (!entry.IsModal && this.InputSurfaceVisibleSafe(entry) && this.InputSurfacePointerOverSafe(entry))
                {
                    return true;
                }
            }
            return false;
        }

        // Click-blocking aggregate: any modal surface open, OR the pointer over any floating one.
        // (The blockInputReleaseUntil grace fallback and the autoBuy exclusion stay at the
        // consumer, wrapping this exactly as they wrapped the old hand-enumerated OR-chain.)
        private bool ShouldBlockGameUiClicks()
        {
            return this.IsAnyModalInputSurfaceOpen() || this.IsAnyFloatingInputSurfacePointerOver();
        }

        private void UpdateGameUiClickBlockState()
        {
            // Block game clicks while any registered MODAL surface is open, or while the pointer
            // is over a registered FLOATING surface (+ a short grace period after either ends,
            // blockInputReleaseUntil). A click landing on mod UI must never reach the game.
            //
            // Mechanism: a transparent full-screen uGUI overlay (Canvas + GraphicRaycaster + Image
            // with raycastTarget) sorted on top of every game canvas. The pointer raycast hits the
            // overlay (which has no handler → does nothing) instead of the game's world-input
            // component, so the click is neither passed through immediately NOR buffered. This
            // replaces the old EventSystem.enabled toggle, which caused a stale click to fire at the
            // current cursor when the EventSystem was re-enabled on menu close.
            //
            // (The auto-buy exclusion that used to sit on the end of this condition went with the
            // auto-buy state machines on 2026-08-07; nothing else needs real game-UI clicks here.)
            bool shouldBlock = this.ShouldBlockGameUiClicks() || Time.unscaledTime < this.blockInputReleaseUntil;
            if (this.IsAnyFloatingInputSurfacePointerOver())
            {
                this.blockInputReleaseUntil = Time.unscaledTime + 0.18f;
            }
            this.EnsureModClickBlockerOverlay(shouldBlock);
        }

        private void EnsureModClickBlockerOverlay(bool active)
        {
            try
            {
                if (this.modClickBlockerOverlay == null)
                {
                    if (!active)
                    {
                        return; // create lazily only when first needed
                    }

                    GameObject go = new GameObject("HeartopiaModClickBlocker");
                    Object.DontDestroyOnLoad(go);

                    Canvas canvas = go.AddComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.overrideSorting = true;
                    // Above every game canvas, but BELOW the mod's own UGUI window canvases
                    // (currently 29400/29500, see HeartopiaComplete.UguiKit.cs file header) and the
                    // Dropdown popup ceiling (30000) — otherwise, once a mod UGUI window becomes a
                    // registered input-ownership surface (HeartopiaComplete.CameraInput.cs's
                    // registry, above), simply opening it makes this overlay active, and if the
                    // overlay sat ABOVE the window's own canvas it would win every raycast over the
                    // window too, silently swallowing clicks meant for the window's own controls
                    // (confirmed live: this was exactly why the UGUI shell/PoC's buttons stopped
                    // responding to clicks the moment they were registered — dragging still worked
                    // because drag is polled directly, never routed through the raycaster).
                    canvas.sortingOrder = 20000;

                    go.AddComponent<UnityEngine.UI.GraphicRaycaster>();

                    UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
                    img.color = new Color(0f, 0f, 0f, 0f); // fully transparent
                    img.raycastTarget = true;
                    RectTransform rt = img.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;

                    this.modClickBlockerOverlay = go;
                }

                if (this.modClickBlockerOverlay != null && this.modClickBlockerOverlay.activeSelf != active)
                {
                    this.modClickBlockerOverlay.SetActive(active);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[ClickBlocker] overlay error: " + ex.Message);
            }
        }

        private void UpdateMenuMovementInputBlock()
        {
            bool shouldBlock = ShouldBlockGameplayInput();
            if (shouldBlock == this.menuMoveInputDisabled)
            {
                return;
            }

            // InputEvent.Move == 0 (ScriptsRefactory.BaseService.Input.InputEvent).
            const int InputEventMove = 0;
            if (shouldBlock)
            {
                // Only flip our state once the disable actually lands, so we don't leave an
                // unbalanced Enable later if the input manager wasn't ready yet (retry next frame).
                if (this.TrySetMonoInputDisabled(InputEventMove, true))
                {
                    this.menuMoveInputDisabled = true;
                }
            }
            else
            {
                this.TrySetMonoInputDisabled(InputEventMove, false);
                this.menuMoveInputDisabled = false;
            }
        }

        // InputEvent._Count (ScriptsRefactory.BaseService.Input.InputEvent): Move = 0 .. Interaction4 = 154.
        private const int KeyCaptureMutedInputEventCount = 155;

        // Covers the release of the captured key and the frame the capture ends on: the capture
        // pollers bind on key DOWN, and the game would otherwise still see that press or its hold.
        private const float KeyCaptureInputGrace = 0.35f;

        // While a Keybinds or Game Keys row waits for a key, the key the user presses is meant for
        // the mod alone - without this the game ran it too (Esc opened its menu, E interacted, a
        // digit swapped the tool). Mutes every game InputEvent through MonoInputManager's refcounted
        // DisableInput, so it stacks with the menu Move block and the build text-input guard.
        // Called every frame from OnUpdate, so it always sees capture end and can never leave the
        // game muted.
        private void UpdateKeyCaptureInputBlock()
        {
            float now = Time.unscaledTime;
            bool capturing = !string.IsNullOrEmpty(this.keyBindingActive) || this.gameKeyCaptureIndex >= 0;
            if (capturing)
            {
                this.keyCaptureInputReleaseAt = now + KeyCaptureInputGrace;
            }
            bool want = capturing || now < this.keyCaptureInputReleaseAt;
            if (want == this.keyCaptureInputDisabled)
            {
                return;
            }

            if (want)
            {
                // The first call proves the input manager is reachable; only then commit to the
                // whole set, so a half-applied disable can't leave the refcounts unbalanced.
                if (!this.TrySetMonoInputDisabled(0, true))
                {
                    return; // retry next frame
                }
                for (int e = 1; e < KeyCaptureMutedInputEventCount; e++)
                {
                    this.TrySetMonoInputDisabled(e, true);
                }
                this.keyCaptureInputDisabled = true;
            }
            else
            {
                for (int e = 0; e < KeyCaptureMutedInputEventCount; e++)
                {
                    this.TrySetMonoInputDisabled(e, false);
                }
                this.keyCaptureInputDisabled = false;
            }
        }

        // How far the axis must have moved behind our back before we treat it as the game's doing
        // rather than smoothing noise. Comfortably above a fast mouse frame's own contribution
        // (which is already folded into the accumulator, so it never shows up here) and well below
        // an auto-align, which swings the heading by tens of degrees.

        private void UpdateMouseLookState()
        {
            // "Menu open" = any MODAL registry surface (the UGUI shell) — showMenu is retired.
            bool shouldCapture = this.mouseLookEnabled &&
                                 !this.IsAnyModalInputSurfaceOpen() &&
                                 Time.unscaledTime >= this.blockInputReleaseUntil;
            if (!shouldCapture && !this.mouseLookEnabled && !this.mouseLookWasCaptureActive && !this.mouseLookCaptureActive)
            {
                return;
            }

            // Drive the GAME'S own free-look instead of steering the camera ourselves
            // (TrySetGameMouseControlMode in HeartopiaComplete.CameraRig.cs). Only on the edges:
            // the setter persists to PlayerPrefs, so poking it every frame would be wasteful and
            // would fight the player's own settings screen.
            if (shouldCapture != this.mouseLookWasCaptureActive)
            {
                if (shouldCapture)
                {
                    this.TrySetGameMouseControlMode(GameMouseControlModeMoveRotate);
                }
                else
                {
                    this.RestoreGameMouseControlMode();
                }
            }
            // Do NOT re-add a key remap here: rebinding lives in Settings→Game Keys, and a second
            // writer on the same binding would silently overwrite the player's own choice.

            // Deliberately NOT touching Cursor.visible / lockState any more: MouseControl owns the
            // cursor in this mode, together with the UI gating, the allowed player states and the
            // Alt-to-release bracket. Two owners would fight, and the game's rules are the correct
            // ones. The crosshair follows the game's actual state instead of our intent.
            this.mouseLookCaptureActive = shouldCapture && !Cursor.visible;
            this.mouseLookWasCaptureActive = shouldCapture;
        }

        private void ApplyCameraFOV()
        {
            if (this.mainCamera == null)
            {
                this.mainCamera = Camera.main;
                if (this.mainCamera != null && this.originalFOV < 0f)
                {
                    this.originalFOV = this.mainCamera.fieldOfView;
                    this.liveCameraFOVBase = this.originalFOV;
                }
            }

            if (this.mainCamera != null)
            {
                float currentFOV = this.mainCamera.fieldOfView;
                if (this.liveCameraFOVBase < 0f)
                {
                    this.liveCameraFOVBase = currentFOV;
                }

                if (this.lastAppliedCustomCameraFOV < 0f || Mathf.Abs(currentFOV - this.lastAppliedCustomCameraFOV) > 0.05f)
                {
                    this.liveCameraFOVBase = currentFOV;
                }

                float customOffset = (this.originalFOV >= 0f) ? (this.cameraFOV - this.originalFOV) : 0f;
                float targetFOV = this.liveCameraFOVBase + customOffset;
                if (Mathf.Abs(currentFOV - targetFOV) > 0.01f)
                {
                    this.mainCamera.fieldOfView = targetFOV;
                }

                this.lastAppliedCustomCameraFOV = targetFOV;
            }
        }

        private void RestoreCameraFOV()
        {
            if (this.mainCamera == null || !this.mainCamera)
            {
                this.mainCamera = Camera.main;
            }

            if (this.mainCamera != null)
            {
                float restoreFOV = this.liveCameraFOVBase >= 0f ? this.liveCameraFOVBase : this.originalFOV;
                if (restoreFOV >= 0f)
                {
                    this.mainCamera.fieldOfView = restoreFOV;
                }
            }

            this.lastAppliedCustomCameraFOV = -1f;
        }

        // Auto-farm camera nudge: adds `degrees` to the game camera controller's yaw axis and
        // lets the game's own LateUpdate swing Camera.main around the player — replaces the old
        // manual orbit math + Transform setter patches + 60-frame pin (anti-cheat surface #4).
        private void RotateCameraAroundPlayer(float degrees = 180f)
        {
            if (!this.TryNudgeCameraAxisYaw(degrees))
            {
                ModLogger.Msg("[CAMERA] Failed to rotate - camera controller axis unavailable");
            }
        }

        // After a window-focus switch the DragRotate camera bar can mark its native mouse
        // gesture invalid and drop the generation, while InputManager.TryReadNativeMouseDrag
        // still reports live deltas and the button is still held. ProcessNativeDrag then
        // swallows the drag and skips the Unity pointer-delta fallback, so camera look dies
        // and UI clicks keep working. Restore the generation while the native drag is alive
        // so SwapComponent can deliver the game's own look deltas again.
        private FeatureBreakerState nativeCameraDragRepairBreaker;
        private int nativeCameraDragLease;
        private long nativeCameraDragGeneration;
        private bool nativeCameraDragRepairLogged;
        private IntPtr nativeCameraDragInputClass;
        private IntPtr nativeCameraDragGetInstance;
        private IntPtr nativeCameraDragTryRead;
        private IntPtr nativeCameraDragRouteMethod;

        private void RepairInvalidNativeCameraDrag()
        {
            if (!this.IsWorldReady)
            {
                this.nativeCameraDragLease = 0;
                this.nativeCameraDragGeneration = 0L;
                return;
            }

            if (!this.nativeCameraDragRepairBreaker.ShouldRun(Time.unscaledTime))
            {
                return;
            }

            try
            {
                this.RepairInvalidNativeCameraDragCore();
                this.nativeCameraDragRepairBreaker.Success();
            }
            catch (Exception ex)
            {
                this.nativeCameraDragRepairBreaker.Failure("NativeCameraDragRepair", ex, Time.unscaledTime);
            }
        }

        private unsafe void RepairInvalidNativeCameraDragCore()
        {
            if (!Input.GetMouseButton(0) || !Application.isFocused)
            {
                if (!Input.GetMouseButton(0))
                {
                    this.nativeCameraDragLease = 0;
                    this.nativeCameraDragGeneration = 0L;
                }

                return;
            }

            if (!this.TryGetNativeCameraDragSwap(out IntPtr swapObj, out IntPtr commonControlObj, out uint swapPin, out uint controlPin))
            {
                return;
            }

            try
            {
                if (!this.TryGetMonoBoolMember(swapObj, "_nativeGesture", out bool gesture) || !gesture)
                {
                    return;
                }

                this.TryGetMonoBoolMember(swapObj, "_nativeGestureInvalid", out bool invalid);
                this.TryGetMonoIntMember(swapObj, "_nativeLease", out int lease);
                this.TryReadAuraMonoInt64Field(swapObj, "_nativeGeneration", out long generation);

                if (!invalid && generation != 0L && lease != 0)
                {
                    this.nativeCameraDragLease = lease;
                    this.nativeCameraDragGeneration = generation;
                    return;
                }

                if (!invalid || this.nativeCameraDragGeneration == 0L || this.nativeCameraDragLease == 0)
                {
                    return;
                }

                if (!this.TryGetNativeCameraDragRoute(commonControlObj, out int route) || route != 0)
                {
                    return;
                }

                if (!this.TryReadNativeCameraDrag(this.nativeCameraDragLease, this.nativeCameraDragGeneration, out Vector2 total, out bool ended) || ended)
                {
                    this.nativeCameraDragLease = 0;
                    this.nativeCameraDragGeneration = 0L;
                    return;
                }

                if (!this.TryWriteAuraMonoInt64Field(swapObj, "_nativeGeneration", this.nativeCameraDragGeneration)
                    || !this.TryWriteAuraMonoBoolField(swapObj, "_nativeGestureInvalid", false)
                    || !this.TryWriteAuraMonoVector2Field(swapObj, "_nativeWatermark", total))
                {
                    return;
                }

                if (!this.nativeCameraDragRepairLogged)
                {
                    this.nativeCameraDragRepairLogged = true;
                    ModLogger.Msg("[CAMERA] Restored native mouse drag after the gesture was invalidated.");
                }
            }
            finally
            {
                AuraMonoPinFree(swapPin);
                AuraMonoPinFree(controlPin);
            }
        }

        private bool TryGetNativeCameraDragSwap(out IntPtr swapObj, out IntPtr commonControlObj, out uint swapPin, out uint controlPin)
        {
            swapObj = IntPtr.Zero;
            commonControlObj = IntPtr.Zero;
            swapPin = 0;
            controlPin = 0;
            if (!this.TryGetAuraMonoTrackingPanel(out IntPtr trackingObj, out _) || trackingObj == IntPtr.Zero)
            {
                return false;
            }

            uint trackingPin = AuraMonoPinNew(trackingObj);
            try
            {
                if (!this.TryReadAuraMonoObjectField(trackingObj, out IntPtr trackingUi, "ui") || trackingUi == IntPtr.Zero)
                {
                    return false;
                }

                uint trackingUiPin = AuraMonoPinNew(trackingUi);
                try
                {
                    if (!this.TryReadAuraMonoObjectField(trackingUi, out commonControlObj, "common_control_widget") || commonControlObj == IntPtr.Zero)
                    {
                        return false;
                    }

                    controlPin = AuraMonoPinNew(commonControlObj);
                    if (!this.TryReadAuraMonoObjectField(commonControlObj, out IntPtr controlUi, "ui") || controlUi == IntPtr.Zero)
                    {
                        AuraMonoPinFree(controlPin);
                        controlPin = 0;
                        commonControlObj = IntPtr.Zero;
                        return false;
                    }

                    uint controlUiPin = AuraMonoPinNew(controlUi);
                    try
                    {
                        if (!this.TryReadAuraMonoObjectField(controlUi, out swapObj, "camera_control_bar_widget") || swapObj == IntPtr.Zero)
                        {
                            AuraMonoPinFree(controlPin);
                            controlPin = 0;
                            commonControlObj = IntPtr.Zero;
                            return false;
                        }

                        swapPin = AuraMonoPinNew(swapObj);
                        return swapObj != IntPtr.Zero;
                    }
                    finally
                    {
                        AuraMonoPinFree(controlUiPin);
                    }
                }
                finally
                {
                    AuraMonoPinFree(trackingUiPin);
                }
            }
            finally
            {
                AuraMonoPinFree(trackingPin);
            }
        }

        private unsafe bool TryGetNativeCameraDragRoute(IntPtr commonControlObj, out int route)
        {
            route = -1;
            if (commonControlObj == IntPtr.Zero)
            {
                return false;
            }

            if (this.nativeCameraDragRouteMethod == IntPtr.Zero)
            {
                IntPtr klass = auraMonoObjectGetClass != null ? auraMonoObjectGetClass(commonControlObj) : IntPtr.Zero;
                this.nativeCameraDragRouteMethod = klass != IntPtr.Zero ? this.FindAuraMonoMethodOnHierarchy(klass, "GetNativeMouseDragRoute", 0) : IntPtr.Zero;
            }

            if (this.nativeCameraDragRouteMethod == IntPtr.Zero
                || !TryAuraInvoke(this.nativeCameraDragRouteMethod, commonControlObj, IntPtr.Zero, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero
                || auraMonoObjectUnbox == null)
            {
                return false;
            }

            IntPtr raw = auraMonoObjectUnbox(boxed);
            if (raw == IntPtr.Zero)
            {
                return false;
            }

            route = *(int*)raw;
            return true;
        }

        private unsafe bool TryReadNativeCameraDrag(int lease, long generation, out Vector2 total, out bool ended)
        {
            total = Vector2.zero;
            ended = false;
            if (!this.EnsureNativeCameraDragInputMethods())
            {
                return false;
            }

            if (!TryAuraInvoke(this.nativeCameraDragGetInstance, IntPtr.Zero, IntPtr.Zero, out IntPtr inputObj, out _) || inputObj == IntPtr.Zero)
            {
                return false;
            }

            uint inputPin = AuraMonoPinNew(inputObj);
            try
            {
                int leaseArg = lease;
                long generationArg = generation;
                Vector2 totalArg = Vector2.zero;
                byte endedArg = 0;
                IntPtr* args = stackalloc IntPtr[4];
                args[0] = (IntPtr)(&leaseArg);
                args[1] = (IntPtr)(&generationArg);
                args[2] = (IntPtr)(&totalArg);
                args[3] = (IntPtr)(&endedArg);
                if (!TryAuraInvoke(this.nativeCameraDragTryRead, inputObj, (IntPtr)args, out IntPtr boxed, out _)
                    || boxed == IntPtr.Zero
                    || !this.TryUnboxMonoBoolean(boxed, out bool ok)
                    || !ok)
                {
                    return false;
                }

                total = totalArg;
                ended = endedArg != 0;
                return true;
            }
            finally
            {
                AuraMonoPinFree(inputPin);
            }
        }

        private bool EnsureNativeCameraDragInputMethods()
        {
            if (this.nativeCameraDragTryRead != IntPtr.Zero && this.nativeCameraDragGetInstance != IntPtr.Zero)
            {
                return true;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return false;
            }

            this.nativeCameraDragInputClass = this.FindAuraMonoClassByFullName("ScriptsRefactory.BaseService.Input.InputManager");
            if (this.nativeCameraDragInputClass == IntPtr.Zero)
            {
                return false;
            }

            this.nativeCameraDragGetInstance = this.FindAuraMonoMethodOnHierarchy(this.nativeCameraDragInputClass, "get_Instance", 0);
            this.nativeCameraDragTryRead = this.FindAuraMonoMethodOnHierarchy(this.nativeCameraDragInputClass, "TryReadNativeMouseDrag", 4);
            return this.nativeCameraDragGetInstance != IntPtr.Zero && this.nativeCameraDragTryRead != IntPtr.Zero;
        }

        private unsafe bool TryReadAuraMonoInt64Field(IntPtr obj, string fieldName, out long value)
        {
            value = 0L;
            if (obj == IntPtr.Zero || !this.TryGetMonoObjectMember(obj, fieldName, out IntPtr boxed) || boxed == IntPtr.Zero || auraMonoObjectUnbox == null)
            {
                return false;
            }

            IntPtr raw = auraMonoObjectUnbox(boxed);
            if (raw == IntPtr.Zero)
            {
                return false;
            }

            value = *(long*)raw;
            return true;
        }

        private unsafe bool TryWriteAuraMonoInt64Field(IntPtr obj, string fieldName, long value)
        {
            if (!this.TryGetAuraMonoFieldPtr(obj, fieldName, out IntPtr field))
            {
                return false;
            }

            long local = value;
            auraMonoFieldSetValue(obj, field, (IntPtr)(&local));
            return true;
        }

        private unsafe bool TryWriteAuraMonoBoolField(IntPtr obj, string fieldName, bool value)
        {
            if (!this.TryGetAuraMonoFieldPtr(obj, fieldName, out IntPtr field))
            {
                return false;
            }

            byte local = value ? (byte)1 : (byte)0;
            auraMonoFieldSetValue(obj, field, (IntPtr)(&local));
            return true;
        }

        private unsafe bool TryWriteAuraMonoVector2Field(IntPtr obj, string fieldName, Vector2 value)
        {
            if (!this.TryGetAuraMonoFieldPtr(obj, fieldName, out IntPtr field))
            {
                return false;
            }

            Vector2 local = value;
            auraMonoFieldSetValue(obj, field, (IntPtr)(&local));
            return true;
        }

        private bool TryGetAuraMonoFieldPtr(IntPtr obj, string fieldName, out IntPtr field)
        {
            field = IntPtr.Zero;
            if (obj == IntPtr.Zero || auraMonoObjectGetClass == null || auraMonoFieldSetValue == null)
            {
                return false;
            }

            IntPtr klass = auraMonoObjectGetClass(obj);
            if (klass == IntPtr.Zero)
            {
                return false;
            }

            field = this.FindAuraMonoFieldOnHierarchy(klass, fieldName);
            return field != IntPtr.Zero;
        }

    }
}
