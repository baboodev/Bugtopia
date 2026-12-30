# Features Reference

Complete feature catalog for **Bugtopia** (BepInEx). Menu toggled with **Insert** by default. Labels support en, es, zh-CN, pt-BR.

---

## UI Structure

### Main tabs

| Index | Tab | Purpose |
|-------|-----|---------|
| 0 | **Self** | Player movement, camera, AFK, building overlap bypass |
| 2 | **Resource Gathering** | Foraging, chop/mine, fishing, insects, birds |
| 3 | **Features** | Automation utilities (food, repair, shops, cooking, puzzle, pets) |
| 8 | **New Features** | Animal care, daily quests, homeland farm (crop-box automation) |
| 12 | **Hobby** | Pumpkin carving, sand sculpture, snow sculpting. Sidebar slot is immediately after New Features |
| 4 | **Radar** | World resource radar + visual ESP |
| 5 | **Teleport** | Fast travel, NPCs, events, custom points |
| 6 | **Bag / Warehouse** | Backpack ↔ warehouse transfer via `BackPackSystem` / `MoveBatchBackpackItems` |
| 7 | **Settings** | Keybinds, theme, language, notifications, overlays |

Tab index **1** is unused in the main tab bar (historical gap).

### Sub-tabs

**Self**

| Sub-tab | Content |
|---------|---------|
| Main | Camera toggle, noclip, anti-AFK |
| Building | Bypass overlap (placement collision bypass) |

**Resource Gathering**

| Sub-tab | Content |
|---------|---------|
| Foraging | Teleport farm + aura farm |
| Chop & Mine | Tree/stone patrol automation |
| Fishing | `AutoFishingFarm` (active fishing system) |
| Insects | `InsectNetFarm` |
| Birds | `BirdNetFarm` |

**Features**

| Sub-tab | Content |
|---------|---------|
| Main | Quick toggles, game speed, hide UI/player, FOV, login helpers |
| Food & Repair | Auto eat, auto repair, bag automation |
| Auto Buy | Cooking store purchase automation |
| Auto Sell | Inventory sell automation |
| Mass Cook | Network cooking at stoves; remote QTE + Permanent Stove Memory; dish-star labels + filters; Cook Until 5-Star Dish (batch-count concurrency with stove-set memory); Prefer Below-5 Ingredients |
| Puzzle | Auto puzzle solver |
| Pet Care | Feed all pets, auto cat play, auto dog train |

**New Features**

| Sub-tab | Content |
|---------|---------|
| Animal Care | Wild animal trough feed (manual), claim all wild animal gifts, **Wild Animal Roster** — every unlocked animal with live trough fullness + favourite foods, and a per-animal button that opens the game's own feeding panel (`WildAnimalRosterFeature`) |
| Daily Quests | Auto-submit item delivery orders (CanSubmit) |
| Homeland Farm | Crop-box farming: auto farm, water/weed/harvest/sow/fertilize in radius, seed/fertilizer selection |
| Pictures | Decrypt / re-encrypt `ScreenCapture` cache (Photo, Draw, …). Draw files get a color preview via game `ColorLut`; index maps kept in `Draw/.index/` |
| Extras | Ice skating: network "Perfect Ice Skating" sequences (`IceSkatingSequenceFeature`) + real-time **Auto Ice Skating** bot (`AutoIceSkatingFeature`) |
| Extra | Open Craft panel; **Clear Missed Calls** — empty the watch's missed-call list (`ClearMissedCallsFeature`); **Analog Move** gamepad-stick → character bridge (`MovementInputFeature`); **Furniture Lights** — radius slider + Turn ON/OFF for every light piece (campfires/lanterns) in the current house, whoever placed it (`FurnitureLightRadiusFeature`); hotkeys **Furniture Lights ON** / **Furniture Lights OFF**; **Carpet Stamp** — scan party carpets + send a single step-on/step-off (`CarpetStampFeature`); **Resort Auto-Confirm** — confirm finished placed-object construction and land/area unlock (`ResortSimulationAutoConfirmFeature`); **Resort Auto-Repair** — repair every eligible damaged object in the current hotel (`ResortSimulationAutoRepairFeature`); **Resort Shop Price Sort** — sort the resort build shop by card price, unlocked first (`SimulationShopPriceSortFeature`) |

**Hobby** (sidebar category immediately after New Features)

| Sub-tab | Content |
|---------|---------|
| Pumpkin Carving | Network carve of a placed rough: start, report four perfect stage scores, optional pickup. The in-game carving panel is suppressed (`PumpkinCarvingFeature`) |
| Sand Sculpture | Fully-automatic beach sand-sculpting: auto-place base + auto-sculpt correct model + auto-collect (`SandSculptureFeature`) |
| Snow Sculpting | Auto QTE, interact-icon start, move snowballs (id 5100) warehouse → bag |

Inventory scan / sort / filter rules for these (and Auto Sell, Bag transfer, pets): **[BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md)**.

**Teleport**

| Sub-tab | Content |
|---------|---------|
| Home | Return home / town entry |
| Animal Care | Animal care locations |
| NPCs | NPC teleport list (cached at runtime) |
| Locations | Fast travel points |
| Events | Event area teleports |
| House | House-related teleports |
| Custom | User-defined teleport list (saved) |
| (extra) | Additional teleport utilities |

---

## Global Controls

### Menu

- **Toggle menu:** Insert (default), rebindable in Settings. The mod toasts the current key once at startup, while the game is still booting (`StartupMenuHintFeature.cs`); it follows the Notifications toggle below.
- **Disable all:** Optional hotkey stops active farms and automation.
- **Status overlay:** Optional HUD showing active features and farm states. Settings → Status Overlay has a checkbox per overlay row; every new overlay label must be added to `StatusOverlayEntryLabels` or it always draws and has no toggle.
- **Notifications:** Toast-style messages inside the mod UI (position configurable).

### Risk marks

A red **!** next to a row flags a setting with a high detection risk (see the menu risk review).
Conditional: Insects →
Teleport (on), Noclip (speed above 4.3 m/s,
the server's on-foot threshold), Custom Jump (on), Game Speed (above 1x), Stealth Foraging (on),
Walk to Nodes (off), Auto Sell Interval (under 60 s; slider minimum is 30 s), Homeland Farm Privacy Pause (under 10 m),
Sea Clean radius (above 7 m; slider maximum is 7 m). Auto Collect Bubbles radius is fixed at 3 m.
Later: when a Sea Fishing activity is active, collect bubbles on the ship (own anchor; not implemented).
Kit helpers: `CreateUguiRiskMark` (checkbox gutter) and
`CreateUguiRiskMarkAfterLabel` (trails a slider caption), both in `HeartopiaComplete.UguiKit.cs`.

### Game speed

Hotkeys (all rebindable, default unbound):

- 1×, 2×, 5×, 10× game speed presets
- Slider in Features → Main; affects `Time.timeScale` clamped 1–10.

### Tool equip hotkeys

Quick-equip (when bound):

- Axe, insect net, fishing rod, sprinkler, bird scanner, building pad

### Hotkey suppression while typing

Whenever a game text field is focused (chat, renaming, search boxes, mail, …) **all mod hotkeys are
disabled except the menu toggle** — so typing a message never accidentally triggers a feature, and
you can still open/close the mod menu. Instrument note-keys are likewise suppressed while an
instrument panel is open. Both are automatic, no configuration needed (`InstrumentHotkeyGuardFeature.cs`).

### Pad build hotkeys — removed

Removed 2026-09-24. The game's build panel now has its own PC shortcuts for all five (Enter,
Esc, R, M, Delete — `BuildStatusPanel.BindPcInput`), rebindable in **Settings → Game Keys → Build
mode**, so the mod's Pad Confirm / Cancel / Rotate / Move / Delete only doubled the action.

### Building — god-mode camera and typing while building

- **Horizontal pan is the game's own** since 2026-09-24 (WASD in Advanced/God mode). The mod's
  WASD pan was removed: both ran together and the camera moved ~1.33x.
- **Vertical camera move stays a mod extra: E or Space up, Q down** (it was Space/Ctrl — Ctrl is
  now the game's modifier for Ctrl+Z and Ctrl+wheel, and each of those dipped the camera).
- The build-plane slider (0-24 m) follows the game's own Ctrl+wheel plane height (0-16 m), so the
  two never disagree.
- **While any text field is focused in build mode** (mod search, settings, the move panel's
  coordinate editor, or a game field) the game's build input events are muted, so typing Delete,
  Tab or Enter never packs the focused item, switches mode or confirms. Released 0.3 s after the
  field lets go. `ProcessBuildingTextInputGuardOnUpdate` in `BuildingFreeRotateFeature.cs`.

---

### Avatar Studio (floating window, Generate Avatar panel)

- Appears by itself while the game's **Generate Avatar** panel
  (`PersonalInformationCreateHeadIconPanel`, Profile → avatar → create) is open and disappears with
  it. The × hides it until the panel is opened again. Nothing is added to the mod menu.
- **Pose** — the panel's own 6 portrait poses (`TableSnapshotAction`) plus every `Singleaction`
  emote, named in the game's language and read live from `TableData`, so new emotes appear without a
  mod update. `(loop)` marks emotes that keep playing, `(posture)` sit/lie/squat.
- **Frame** — Pause freezes the model; the slider then scrubs the CURRENT animation state frame by
  frame (30 fps). Moving the slider while it plays pauses it first. A multi-part emote shows the part
  it was in when paused; press Play, pause again in the next part to reach it.
  Freezing the animator does not freeze the ACTION playing the emote: `PlayerSocialAction` has a
  35 s real-time safety timeout (`ActionClip._safe_time_check`) and used to end the emote under a
  paused model, dropping it back to the portrait pose. While paused, the running clip's timer is
  parked; Play gives it back its full `duration`.
- **Face** — the 63 `anim_facestation_*` clips on the model (the panel exposes 8): tongue, scared,
  sleep, pain, flustered, eat/drink, the laugh variants and the transition clips. One clip at a time;
  blending two does not combine them (measured).
- **Zoom** — 0.25x..3x on the avatar camera's field of view; below 1x shows the whole body, which
  also lets hand gestures below the chest into the frame. **Rotation** — ±180° on the model pivot,
  composing with the panel's own ±30° buttons. **Move X / Y** — ±1.5 world units, as sliders or by
  dragging the model with the RIGHT mouse button inside the capture circle (the left button stays the
  panel's own ±0.1 drag). The offset goes on `AvatarCamera`, whose parent `camera@go` is what the
  panel's drag writes, so the two add up; the drag speed follows zoom and depth, so the model stays
  under the cursor. **Reset view** returns zoom, rotation and move.
- **Background** — the panel's backdrop is a 3D plane (`background_plane@frame/backgroundimage01..10`),
  so any material on the visible plane is captured. The list offers: *Game* (hands control back to the
  panel's own button), *Panel 1..10* (its own ten, picked directly), 15 scene backgrounds the game
  ships for other screens (mini pass Dream/Foison/Kindergarten/Sauna/Star River/Street/Tribe,
  research, gacha 1001-1003, pay shop 1-2; loaded by the IL2CPP `ResManager.LoadObjectSync`
  through the interop and unloaded on close), and *File:* entries for every PNG/JPG in
  `%LocalLow%/Bugtopia/AvatarBackgrounds` (the **Folder** button creates and opens it; the list
  rescans every 2 s). Files are cover-cropped to the 2:1 the game's backgrounds use. A pick follows
  the plane if the panel's button switches it. The two private-island backgrounds are sky cubemaps
  and are left out.
- ⚠ The panel object is POOLED, not re-instantiated: anything written to it outlives a close/reopen.
  That is why every value is captured at open and put back on close — a manual edit that skips this
  (as a bridge test once did to `AvatarCamera`) stays wrong until the game restarts.
- **Why it is safe to use:** Confirm grabs a screen rectangle and uploads it as a plain picture; the
  server only receives the photo id (`EditAlternativeAvatarImages`), never the pose or the face. The
  window hides itself for the capture (the panel switches `blackbg@go` off for exactly that window),
  so it cannot be baked into the avatar even when dragged over the circle. Camera and pivot are put
  back when the panel closes.
- Implementation: `AvatarStudioFeature.cs` (detection via `UIPanelOpen/Closing/CloseEvent` +
  `UIManager.GetView`, model commands through AuraMono, camera/pivot/face on the Unity side) +
  `HeartopiaComplete.UguiAvatarStudioContent.cs` (window). Verbose trace: `MasterLogAvatarStudio`.

## Self Tab

### Camera Toggle (Mouse Look)

- Orbits camera around player with mouse capture.
- Optional crosshair.
- Restores default camera snapshot when disabled.
- Uses direct camera transform updates in `OnLateUpdate`.

### Noclip

- On foot: drives the game's own `PlayerMoveComponent` every frame through AuraMono (no Harmony
  patch — see [TECHNICAL.md](TECHNICAL.md) "anti-cheat surface cleanup"); `entity.position` feeds
  `TrySendSelfTransform`, so the server sees it like normal movement.
- Movement: WASD, Space/Ctrl vertical. Speed is the slider only.
- Speed configurable; persisted in config.
- Blocks normal character controller motion while active.
- **Sync Position To Server** (toggle directly under Noclip, persisted, default **on**) — posts the
  driven transform at the game's own 20 Hz movement tick (`VehicleConst.VehicleMotionParam.MovementTickInterval`)
  so the server and other players follow the flight instead of seeing it land in one jump:
  - *vehicle*: the hold is `VehicleComponent.ForceDisplacement(true)` + `stopMove`, which also parks
    the game's own poster (`SelfVehicleController.PostStateCommand`), so the mod posts
    `VehicleProtocolManager.VehicleTransform` itself, with the live yaw and the real horizontal speed
    (remote clients interpolate at that speed). Vehicle drive speed stays capped at
    `MovementAntiCheating.SpeedThresholdOnVehicle` (9).
  - *on foot*: nothing parks the game's poster, so the mod drives the game's **own** conditional
    sender (`BasePlayerComponent.TrySendSelfTransform(false)`) — it posts only on a real change, so
    there are no duplicate packets when the player tick already sent this frame, plus one forced post
    on release. Note the server's on-foot threshold is `SpeedThresholdWalk` (**4.3**). The speed
    slider goes down to 3, and the Noclip row shows a red **!** while speed is above 4.3.
  - Off = the mod posts nothing extra while noclip drives. On foot the game's own poster still
    sends the driven position, so the server sees the flight either way; only in a vehicle is the
    poster parked, and there the position arrives as one jump on release.

### Disable OOB Teleport

- Suppresses the game's out-of-bounds rescue: the client checks the local player's position every
  frame against the current scene's `GameSceneConfig.detectMin/detectMax` box and teleports you to a
  safe point when you leave it (e.g. SeaWorld is capped at `y = 0`, so surfacing in the open sea
  yanks you back). Detection *and* teleport are entirely client-side — the server never corrects the
  local player's position.
- Two Mono `NativeDetour`s on `PlayerFishingShipComponent` (`TryBackToShip` → true = short-circuit,
  `LeaveShipThenTeleportToSafePos` → no-op), installed lazily behind the world-ready gate; with the
  toggle off both forward to the originals, so vanilla behaviour is byte-exact.
- The Settings → "reset position" button is unaffected (different entry point).
- Persisted; default off. Source: `buddy/OutOfBoundsGuardFeature.cs`.

### Instant Teleport

- Skips the game's animated transfer for in-game teleports (teleport points, dialogue, quests, UGC):
  no `SwitchScenePanel` splash, no fixed 2 s + 1 s waits (`LevelScriptableConfig
  .TransferAnimationLimitTime` / `TransferLoadingLimitTime`), and no uninterruptible
  `PlayerSwitchSceneOn` action — that action is configured `InterruptFlags.Null`, which is what
  freezes movement for ~3 s in vanilla.
- One Mono `NativeDetour` on `TransferCommand.IsExecutable` returning `-1`
  (`InteractErrorCode.Invalid`). `EventCommand<T>.ExecuteAsync` then skips `OnExecuteAsync`
  entirely through the game's own path, and `PlayerInteraction.ToastInteractError` explicitly
  ignores `Invalid`, so the refusal is silent. The warp itself is driven from a
  the **command argument itself** — the `in TransferCommandEvent` pointer the detour receives
  (`switchSceneType` / `targetPos` / `angle`, offsets resolved at runtime from the struct metadata)
  — through the mod's normal `TeleportToLocation` path, which also redirects to the vehicle when
  driving. The argument is the only source that covers every producer: the command is built from
  `PlayerTeleportation`, from `CommonTeleportation` (the ordinary teleport-point round trip), from
  `PlayerFieldTeleportation`, and from two places with no event at all.
- Only `SwitchSceneType.Story` transfers with a validated target are refused; everything else
  forwards to the original, so the Settings → "reset position" button and the fishing-ship
  out-of-bounds rescue keep their vanilla behaviour.
- **Courier-station handshake.** The map's fast-travel points are courier stations, and that ride is
  the one teleport with server-side state: `StartTransferToCourierStationCommand` → the server adds
  the persisted, synced `TransferringToCourierStationComponent` → the transfer's `action` callback
  sends `EndTransferToCourierStationCommand` once it has verified the player is within 1 m of the
  target. Refusing the command swallows that callback, so the feature **sends the End itself** right
  after the warp (the 1 m check holds by construction — it warps onto the target). Without it the
  player would stay flagged "transferring" permanently and be dragged back to the station on every
  login. `EndTransferToCourierStation` is resolved at install time; if it is missing the feature
  refuses to arm rather than risk leaving that state open.
- **Cross-level teleports are untouched by construction**: `TeleportModule.PlayerTeleportation`
  routes those to `TransferToRoom` → `LoginSystem.TeleportToRoomLevel`, which never goes through
  `TransferCommand`. Room/world transfers keep their normal loading screen.
- **Wait For Field Load** (second toggle, default on): after the warp, hold the player on the
  target until `EntityUtil.IsFieldLoaded(inFieldOwnerId)` reports the destination field streamed in
  (bounded at 6 s, re-assert every 0.15 s), then release. This is vanilla's `WaitUntilRendered`
  protection against dropping through unloaded terrain, minus the fixed wait — normally a fraction
  of a second. Off = single warp, free to move immediately. If the probe can't be resolved on the
  build, it falls back to a 0.6 s blind hold.
- Skipped side effects of the vanilla command: it also closed the fullscreen panel the teleport was
  triggered from (the map may stay open) and exited the current player state first (we warp as-is,
  like every other mod teleport).
- Persisted; default off. Source: `buddy/InstantTeleportFeature.cs`.
- Since the 2026-09-24 update a warp over ~50-80 m makes the **server** unspawn and respawn the
  player (2-6 s invisible and frozen; `PlayerSyncSystem` logs `UnSpawnPlayer`/`SpawnPlayer`). Vanilla
  hides it behind its splash. The warp itself stays instant; the mod only keeps itself consistent
  across the gap (Self-respawn guard below).

### Self-respawn guard (always on)

- When the server re-creates our player (see Instant Teleport above) the client deletes the player
  entity and builds a new one. The guard follows the game's `PlayerUnSpawnEvent` /
  `PlayerSpawnEvent` for our netId and, between them (plus a 0.5 s settle, bounded at 25 s):
  - holds the Auto Farm state machine without advancing its clock, so the collect wait of the node
    just hopped to resumes afterwards instead of timing out and parking a healthy spot;
  - skips the Aura Farm tick (no player to scan from);
  - makes `GetLocalPlayer()` return null instead of a nearby remote player's skeleton, and keeps
    `TeleportToLocation` from writing to one;
  - drops the noclip drive cache on both edges — it used to keep driving the deleted component, so
    noclip and Stealth Foraging lost the player until the next world change. Noclip may take the new
    entity from the spawn event on (during the settle), so a Stealth dive does not fall meanwhile.
- On close it checks where the player came back against the mod teleport that caused the respawn
  (within the last 2 s). More than 30 m off (seen once: a Stealth area dive whose spawn event never
  came, player found at y = -1254) repeats that teleport, once per destination; Stealth Foraging's
  hover is re-pinned to the dive target either way.
- Log: `[SelfRespawn] the server removed our player (respawn #n)` / `player back (…)`.
  Source: `buddy/SelfRespawnGuardFeature.cs`.

### Untranslated game strings (always on)

- Some game strings exist only in Chinese: in `designTable.db` 4927 of 41826 rows have no `en` text
  (same in the global and the China build, 2026-09-30). The game shows those as `LOC:<hash>`, e.g. the
  task conditions of "Scenic Dreamweave" (`LOC:1306391685  0/1`). The mod shows the Chinese original
  instead — the same fallback the game's own `Localize` applies to an empty string.
- How: once per world load, one query on the game's own `designTable.db` connection lists the rows
  missing the current language, decrypts their `zhHans` text with the game's `GetDecryptedData`, and
  puts it into the design table's lookup cache (`LocalizationDb._cache`, keyed by hash). No hook: the
  native `GetText` returns the cached text like any translation. ~27 ms for 4927 rows. Labels already on
  screen are re-resolved once; a language switch re-enters the world and refills for the new language.
  Nothing happens while the game language is Simplified Chinese.
- Log: `[LocFallback] language 2: column en: N untranslated strings now show the Chinese original, …`.
  Source: `buddy/LocalizationFallbackFeature.cs`.

### Language switch button on the China build (always on)

- The China build (TapTap CN) hides Settings → "切换语言 / Switch language": `SettingPanel.OnStart`
  shows it only when `LoginSystem.IsOverSea`, and that build never sets the flag. The button, its
  handler, `LanguageSwitchPanel`, all 12 languages and every translation are otherwise intact.
- The mod re-activates the button on `UIPanelOpenEvent` (dispatched right after `OnStart`), found by
  its hierarchy path under `XDUIRoot/Full/SettingPanel(Clone)`. On the global build it is already
  visible and nothing happens.
- The login screen opens the same `SettingPanel`, but event hooks install only once a world is up, so
  there a Unity-only check takes over: `GameObject.Find` twice a second until the panel shows, then an
  `activeSelf` read per frame on the cached button. No Mono is touched before the world.
  `LoginPanel`'s own `language@btn` is not touched (the global build hides it too).
- Picking a language in a world re-enters it through the game's own loading screen; on the login
  screen the game closes its panels and reopens `LoginPanel` in the new language. English needs the
  font-sweep fix in `UguiKitTmp` (the mod must not hold the game's `fonts_*.ab`), and the strings the
  game never translated show in Chinese (previous section).
- Log: `[LanguageButton] settings language button was hidden by the game (China build) — shown.`
  Source: `buddy/LanguageSwitchButtonFeature.cs`.

### Skip Craft / Dye Animations

- Cuts the character animation that plays after the server confirms a craft or a dye, so the
  workbench loop stops costing several seconds per item.
- Crafting and dyeing are **one path**: `CraftCompositeDetailPanel` (craft), `DyeColorPanel` (dye)
  and `DrawSewingPanel` (artwork overlay) all dispatch `MakeItemEvent` → `MakeItemCommand`, which
  hides the scene UI, sends the command and waits on `RPCRespTask<MakeItemResultEvent>`; on the
  response it casts `PlayerCraftsmanArg` → `PlayerCraftsmanAction` (animator trigger `Craftsman`,
  or `Dye` when `staticId == 0`, in the `interactivecraftsman` controller, 10 s `timeOut`).
- Lever: **`ActorActionGraph.EndCasting()`** — the exact call the game itself makes when a cast
  finishes naturally (`AbilityCaster.TickGraph` calls it the moment the sequence track reports
  done) and when one action interrupts another. It runs `_sequenceTrack.Finish()` →
  `ClipWrapper.SetState(Done)` → `clip.Finish()` → `OnBehaveFinish`, i.e. the identical termination
  the natural path takes. Deliberately **not** `ActorActionGraph.Stop()`, which also tears down the
  motion graph — that shape broke fishing once.
- Everything that matters survives the cut because it lives in
  `PlayerCraftsmanAction.OnBehaveFinish`: `CancelOccupyCommand()` (releases the bench), the
  `SceneUIVisibilityRequestedEvent{visible=true}` that restores the HUD, and the reward toast /
  flaunt. The item itself is granted server-side before the animation, so nothing is lost.
- Safety gate: it fires **only** once `animationComponent.IsAnimState(Craftsman | Dye)` is true —
  the very condition `PlayerCraftsmanAction.OnBehaveTick` waits on. Those triggers are set in
  `OnBehaveStart`, so seeing the state proves the clip reached its Action phase (the only phase in
  which `ActorBehaveClip.OnDestroy` runs `OnBehaveFinish`) and that the walk-to-bench before-action
  is over. Cutting earlier would strand the player occupying the bench with a hidden HUD.
- Second belt on that one destructive call: `ActorActionGraph.actionContext` must be the
  `PlayerCraftsmanArg` (`AbilityCaster._context` is set once per cast), so `EndCasting()` is
  provably scoped to the craft/dye cast.
- Trigger is event-first: `MakeItemResultEvent` (payload snapshotted for logging only) opens a 6 s
  poll window at 20 Hz; until that detour installs a 3.3 Hz fallback poll keeps the feature working
  (`IsGameEventHookInstalled` pattern). All game access is public API over AuraMono — no native
  detour, no IL2CPP `.text` patch. Local player only; other players' craft animations are untouched.
- **The walk to the bench is left alone.** `PlayerCraftsmanArg` implements `IMoveStrideWhenStart`,
  so `PlayerActionGraph.GetBeforeActions` expands the cast into `Generic_MoveStride` →
  `Generic_FaceDirectionAction` → `PlayerCraftsmanAction`, and the trip cannot be cancelled anyway:
  `Generic_MoveStride.OnBehaveFinish` does `WorldPlaceTo(_destination)` unconditionally, so the
  player lands at the bench however the clip ends. For plain crafting, Direct Craft Send below
  removes the whole sequence — walk included. Dye still walks; that is vanilla.
- Persisted; default off. Source: `buddy/CraftAnimationSkipFeature.cs`.

### Direct Craft Send

- The alternative to the above for plain crafting: the Craft button sends the network command and
  that is all — no occupancy, no walk, no animation, because `PlayerCraftsmanArg` is only ever cast
  from `MakeItemCommand`'s RPC callback, which never runs.
- Nothing has to close the UI: `CraftCompositeDetailPanel._Make()` already does
  `CloseView(this)` + `CloseView<CraftCompositeMainPanel>()` **before** it submits.
- Same lever as **Instant Teleport**: a Mono `NativeDetour` on `MakeItemCommand.IsExecutable`
  returning `-1` (`InteractErrorCode.Invalid`). `ButtonCommand<T>.ExecuteAsync` then skips
  `OnExecuteAsync` through the game's own path, and `PlayerInteraction.ToastInteractError` ignores
  `Invalid`, so the refusal is silent. The payload is read from the `in MakeItemEvent` pointer the
  detour receives — the one place all three producers funnel through — with offsets **resolved at
  runtime from the struct's metadata** (`mono_field_get_offset` minus the 2-pointer boxed header)
  and sanity-checked. That matters here: `MakeItemEvent` mixes scalars with a `List<>` reference, so
  its layout is not safely guessable.
- The send is `WebRequestUtility.SendCommand<MakeItemNetworkCommand>` on the next main-thread tick
  (the detour body stays callback-free: scalar reads, static writes, constant return or trampoline).
  Built directly rather than via `CraftProtocolManager.MakeItem`, whose `int? themeId` would mean a
  `Nullable<>` argument over `mono_runtime_invoke`.
- **Plain crafts only.** Dye and artwork overlay forward to the original — their payload lives in
  the `List<(int, Color32)> colors` reference field, which cannot be reconstructed from a native
  callback without holding a mono object pointer across frames. They keep the vanilla sequence and
  are covered by Skip Craft / Dye Animations instead.
- **Occupy release (required, not optional).** The vanilla craft always ends with
  `CharacterProtocolManager.CancelOccupyCommand()` — from `PlayerCraftsmanAction.OnBehaveFinish` on
  success and from the `RPCRespTask` timeout callback on failure. Refusing the command skips both,
  and the bench stays flagged occupied; `LocalPlayerComponent.EnabledInteraction` bails early on
  `levelObject.isOccupied`, so the bench's interact icon never comes back (the bug this feature
  shipped with on 2026-08-03). The mod therefore owes the server that release and sends
  `ItemReleaseNetworkCommand { ReleaseItemNetId = 0, CharacterPartMask = Body }` itself — byte-for-
  byte what `CancelOccupyCommand()` sends with its defaults — on the `MakeItemResultEvent`, or after
  a 1.5 s fallback if no result arrives (just past vanilla's 1 s `RPCRespTask` timeout, so both
  vanilla branches are covered). A pending release is flushed even if the toggle is switched off in
  the meantime.
- Vanilla checks not replicated (they need game-Mono calls, forbidden inside the callback): missing
  focus object, bench owner in build mode, and player not in free locomotion. So crafting works
  while seated, where vanilla refuses with tip 92001. The server still validates recipe/materials.
  No reward toast either — that comes from `OnBehaveFinish`, which never runs; the item still
  arrives and the bag refresh fires.
- ⚠ A **new** native detour, the project's highest-risk category. Opt-in, default off, and the
  detour is `Undo()`n the moment the toggle goes off, so leaving it alone adds no surface.
- Persisted; default off. Source: `buddy/CraftDirectSendFeature.cs`.

### Ignore Interaction-Area Obstacles

- Removes the client refusal **"Obstacles in the interaction area!"** (`InteractErrorCode
  .InteractAreaUnSafe` = 91525 — the error code *is* the localization id of the toast, dispatched as
  `UITipEvent{ tipId }` and rendered by `UIEventBridge` → `TipDecorator.Toast`).
- What the game is testing: prefabs may carry help points named `interact_collision_safe` ..
  `interact_collision_safe5` (`LevelObjectHelpPointName`) marking where the character will stand.
  `ActorMovementComponent.CheckAreaCollisionSafe` requires ground under that spot
  (`CheckHasWalkableBelow`, SphereCast 500 m down) **and** an empty player-sized capsule at it
  (`LevelLayerManager.CheckPlayerCollisionSafe`, `OverlapCapsule` on `playerCollisionLayer`, radius
  `InteractSystem.InteractCollisionSafeRadius` = 0.3 m by default from
  `LevelScriptableConfig.interactionConfigPC`). Colliders belonging to the interaction target itself
  are excluded (`levelObject.IsOwnerHandleCollision`); anything else — a chair pushed against the
  stove, a UGC prop, a pet — blocks the interaction.
- Three producers return 91525, and the first two both fire on a single click, so all three are
  hooked: `LocalPlayerComponent.CanExecuteInteraction` (the generic gate, run before **any**
  `HasTargetCommand`; vanilla skips it only for CommandId 21 = Repair),
  `InteractWithCookerCommand.IsExecutable` (pots and stoves) and
  `PressurePadTriggerCommand.IsExecutable` (UGC springboards).
- Lever: one Mono `NativeDetour` per producer that **calls the original through its trampoline** and
  rewrites only the `91525` answer to `0`. Deliberately not a constant hook —
  `CanExecuteInteraction` is also where stamina, bag-full, invalid-target and build-in-building are
  decided, and a blanket `0` would silently disable all of them. Every other refusal, and every
  other toast, is untouched.
- Client-side only: the interaction still travels the game's own command path and the server still
  validates it. This cannot conjure an interaction the server would refuse — it stops the client
  refusing one before it is ever sent.
- The detours install behind the world-ready gate the first time the toggle is on and are never torn
  down (`native-detours-world-change-corruption`); switching the toggle off makes every body forward
  to the original, i.e. byte-exact vanilla. A missing target after a game update disarms that one
  hook with a log line and leaves the others working.
- **Second toggle — Ignore build mode on the interaction target** (separate, also default off).
  Removes **"Target being adjusted. Unable to interact now."** =
  `InteractErrorCode.TargetInBuilding` (10144), whose only producer in the whole client is the same
  `CanExecuteInteraction`, ten lines below the obstacle test: it takes the target's parent
  `FieldComponent` and asks `EntityUtil.IsBuildInBuilding` — true when the plot owner has
  `PlayerBuildModeData.BuildMode` set, or the private home has `PrivateHomeComponentData.buildMode`.
  So the refusal means "somebody is editing the plot this object sits in", which is a different
  question from "the way is blocked" and gets its own switch: while a plot really is being edited the
  furniture can move or vanish server-side, so this is the likelier of the two to be refused again on
  the server. No extra detour — the gate is already hooked; only one more code is rewritten, and the
  toggle arms it independently. `IsBuildInBuilding` also clears a stale build-mode flag of your own
  (`CharacterProtocolManager.PostBuildMode(false, 4)`) — the original still runs through the
  trampoline, so that self-heal is kept.
- **Third toggle — Pet cats and dogs from any height** (`PetHeightLimitBypassFeature.cs`, default
  off). Removes **"Too far to interact."** = `InteractErrorCode.BeyondHeightLimit` (11041). Despite the
  wording it is a *vertical* test: `AnimalComponent.CheckHigh` →
  `|player.y − pet.y| > PetConfig.interactHeightLimit`, with the config taken from
  `LevelScriptableConfig.Instance.catConfig` / `.dogConfig`. Producers: `PetTouchUtil.IsExecutable`
  (petting) and `FeedPetCommand.IsExecutable` (feeding / "Here we go"). Lever is a **data write**, not
  a detour: `interactHeightLimit` is raised to 10000 on both configs from the world-ready gate
  (originals captured first, restored when the toggle goes off). A code-rewrite detour would be wrong
  here, because `FeedPetCommand` tests height *before* busy, so rewriting 11041 → 0 would also skip the
  busy test. Client gate only: the pet RPC still goes to the server.
- Live status shows how many blocks were cleared this session; `[InteractObstacle]` verbose logging
  is a Settings → Logging row.
- Persisted; default off. Source: `buddy/InteractObstacleBypassFeature.cs`.

### Push Snap Fix

- Self tab toggle **Push items without the "too crowded" refusal** (default off). Makes the push
  interaction on UGC pieces (chess pieces and other ChestMove items) work instead of refusing with
  **"It's too crowded ahead. Try another direction!"** = `ErrorCode.CantMoveIfTooCrowded` (94157).
- **Why the game refuses:** `CrafeMode_Moving.Input_ConfirmMoveTowards` re-detects the destination onto
  the put-zone grid and demands the snapped XZ equal the requested one to 0.1 mm
  (`XZ().AlmostZero()`, sqrMagnitude < 1e-8). Measured live 2026-10-01 in a home whose field root is
  yawed 7.2°: the zone was found every time (`result` Success), yet millimetre rounding alone missed
  by 0.2–0.7 mm even along the grid axes, and a piece standing at 45° to the floor grid missed by
  4.3 cm. A tolerance artefact, not an obstacle.
- **Lever:** one Mono NativeDetour on `BuildSystemBaseMode.RayDetection(in Ray, Vector3, Quaternion,
  bool)` that calls the original, then — for a `CrafeMode_Moving` instance (class read off the
  vtable) with `force == true` — sets the alignment's XZ back to the requested destination at any
  distance, and rewrites `OutOfPutZoneXZ` (309) to Success. The same toast is also
  `GenConfirmOptions` → `BuildSingle.IsOutOfFieldBounds` returning 309; a second detour drops that
  309 for the confirm just armed (`CancelCraftResult` clears the arm). A destination ray that
  misses the surface nulls `placeZone` (`NoBuildingZone` / `NotMatchPutFlag`), and the confirm
  forces 94157 on that null; the detour then calls the original again from the piece position
  already in `_dstPosition` (the mode's ray is only 0.2 m, so that call widens it) and writes the
  requested XZ back.
  The path box-cast (93200) and the destination overlap (94156) are the next two toggles.
- Live status counts the pushes it let through. Source: `buddy/PushSnapFixFeature.cs`.

### Push Path Clear

- Self tab toggle **Push items without the "obstacles in the path" refusal** (default off, independent
  of Push Snap Fix). Skips **"Obstacles in the movement path."** = `ErrorCode.MovingPathHasBlocked`
  (93200) on a ChestMove push.
- **Why the game refuses:** after the snap check, `CrafeMode_Moving.Input_ConfirmMoveTowards` box-casts
  from the destination back to the piece (`craftBox.boxSize * 0.4`, `LayerMasks.Building`). A
  non-trigger hit that is not the piece itself sets 93200.
- **Lever:** one Mono NativeDetour on `PhysicsExtension.BoxCastNonAlloc(Vector3, Vector3, Vector3,
  XDRaycastHitArrayWrapper, Quaternion, float, int)` — the 7-argument overload, whose only caller is
  that cast. The hook calls the original; while the toggle is on and the cast hit something, it
  returns 0 so the 93200 loop does not run. Vehicle and ice casts use other overloads.
  A destination that overlaps something is the next toggle (`CantMoveIfObstacle` 94156).
- Live status counts blocked paths it cleared. Source: `buddy/PushPathClearFeature.cs`.

### Push Obstacle Ahead

- Self tab toggle **Push items without the "obstacle ahead" refusal** (default off, independent of
  the two toggles above). Skips **"Obstacle ahead. Try another direction!"** =
  `ErrorCode.CantMoveIfObstacle` (94156) on a ChestMove push.
- **Why the game refuses:** `Input_ConfirmMoveTowards` remaps `ErrorCode.HasCollision` (92349) to
  94156. The value comes from the destination probe (`RayDetection` stores it on the alignment) or,
  when that probe succeeded, from `IntersectionTesting.Test` inside `GenConfirmOptions`. The 0.1 mm
  snap check runs first: a snap miss is still 94157 and never reaches this toast.
- **Lever:** the RayDetection detour rewrites a push-mode HasCollision result to Success, and arms
  a one-shot only when the snap check will pass. `IntersectionTesting.Test(3)` then turns a
  HasCollision result into Success while that arm is set. `BuildFocus.CancelCraftResult` (the
  push's `finally`) clears the arm. Other error codes, and every placement test outside that
  window, are unchanged.
- Live status counts the obstacle refusals it cleared. Source: `buddy/PushObstacleAheadFeature.cs`.

### Push Out Of Range

- Self tab toggle **Push items without the "out of placement range" refusal** (default off,
  independent). Skips **"Out of placement range."** Localization id 346 is
  `ErrorCode.AlignmentInValidGrid`, not `OutOfHomeLandXZ` (314, which reads "Target outside Home
  boundaries").
- **Why the game refuses:** `Alignment.DetectAdsorption` returns 346 when every snapped cell fails
  `_IsAlignmentPosInArea`. The confirm copies `alignment.result` into the tip. A piece re-ray that
  finds a zone and then fails that grid snap leaves 346 on the alignment.
- **Lever:** the RayDetection detour, while this toggle is on, writes that 346 back to Success and
  puts the requested XZ on the alignment so the snap check does not turn it into 94157. A near
  piece re-ray with 346 is accepted the same way. 314, 331 and 332 stay enforced.
- Live status counts the range refusals it cleared. Source: `buddy/PushSnapFixFeature.cs`.

### Auto-learn Recipes

- Learns every blueprint / cookbook / music sheet that lands in the backpack — no Learn animation,
  no batch-confirm panel, no click.
- **Trigger:** `QuickLearnEvent`. The game's own `QuickLearnSystem` listens to
  `DataCreated<BackpackItem>` and dispatches it 0.5 s after a learnable item arrives (the same
  signal that raises the vanilla quick-learn prompt), so the feature is event-driven with a 10 s
  poll fallback until the detour installs. The payload's `List<uint>` is never read — the dispatch
  alone is the signal and the netIds are re-derived from the bag.
- **Action:** `CharacterProtocolManager.LearnRecipes(List<uint>)` over AuraMono, i.e.
  `LearnMoreRecipeNetworkCommand`. This is the same call the game itself makes in
  `BackpackLearnRecipe`'s animation-free branch (taken when a full-screen UI is open or the player
  is busy), which is why nothing has to cancel a cast: there is no cast. Batches are chunked to the
  command's `[MaxLength(120)]`.
- **Selection is a strict allowlist** of `EntityType` blueprint (302), cookbook (47) and music sheet
  (42) — exactly `BackPackSystem.GetAllRecipe()`'s predicate. `QuickLearnSystem`'s own cache also
  queues choosable treasure chests, which are not recipes and must never reach the command;
  `homelandblueprint` (228) is likewise excluded, so house blueprints are never consumed.
- Each item netId is attempted at most twice per world load (ledger cleared on world-ready), so a
  recipe the server refuses cannot loop.
- ⚠ Learning **consumes** the item. Recipes you meant to gift, sell or keep will be used up while
  this is on. Also note that with AutoSell running as well, the two features race for the same bag
  contents — whichever sweeps first wins.
- Persisted; default off. Self → Main. Source: `buddy/AutoLearnRecipeFeature.cs`.

### Self → Main

- **Auto-focus UI text fields** (toggle, default **on**): when bag search (`SearchAndFilterPanel`),
  Redeem/Nickname-style `AlertPanel` input, or `ChatRecordPanel` opens, focus the panel's
  `InputField` so typing starts without an extra click. Does not touch the HUD chat field.
  Bag search forces `SingleLine` and **Enter** clicks the Search button; chat **Enter** still
  sends via the game's submit path, then the field is re-focused for the next message.
  Source: `buddy/UiInputAutoFocusFeature.cs`.

### Auto-like Own Home

- Sends the one daily "very nice" reaction to your own mailbox, without walking to it — the same
  thing a click on the like bar over the mailbox does. Received likes feed
  `HouseLikeBpComponent.LikeCount` and thus `StateEnum.HouseLikeLevel`, whose 20 / 50 / 100
  thresholds (`BpLikeLevel`) unlock the seasonal mailbox pendants and emissions.
- **Action:** `EmojiFeedBackProtocolManager.SendFeedBack(ownerNetId, [999], [])` over AuraMono, i.e.
  `EmojiFeedBackCommand`. Expression 999 is hardcoded because it is the only row in the design
  tables whose `emojiFeedBackTypes` contains `EmojiFeedBackType.Home` — which is also why the
  vanilla click never opens the reaction picker (`ShouldQuickSubmit` skips it at one available
  expression). The target is the home owner's **player** netId, so for your own home it is simply
  your own — no entity scan, no proximity, no mailbox.
- **State:** the same pair the mailbox widget draws its `alreadyLiked` from —
  `EmojiReactionPanelLogic.GetHomeTodayFeedbackGuid(selfNetId)` then `IsEmojiFeedbackLiked(guid)`.
  Nothing is sent while it reports liked. ⚠ `HouseLikeProtocolManager.GetSelfHouseLikeData()` looks
  like the natural answer and is **not**: measured live, neither its `IsGaveLike` nor its `Today`
  moves for an EmojiFeedBack like (`today 0, total 4` across a clean send).
- **Where it fires:** an empty today-feedback guid means your home's feedback entity is not streamed
  to the client here — the state in which the mailbox widget could not show a like bar either — so
  nothing is sent and the feature waits. In practice that makes it fire in your homeland. netIds are
  room-scoped, so a command naming your player netId from the wrong room is at best a no-op.
- **Trigger:** `EmojiFeedBackRecordUpdateEvent`, dispatched whenever your own feedback records
  change, so confirmation is immediate and the daily rotation of the today-entity is noticed inside
  a running session; a timer re-check backs it up (30 s while waiting, 15 min once done). The hook
  is registered only once the toggle is on.
- At most two sends between confirmations. If the like does not show up in your own records
  afterwards, the feature says so in the log and stops instead of re-sending.
- ⚠ Sends a real command to a live server on its own schedule, unattended.
- Persisted; default off. Self → Main. Source: `buddy/HomeLikeFeature.cs`.

### Auto Furniture Repair

- Repairs your own broken furniture without standing next to it and without the repair-kit item —
  the same send as a click on the in-game Repair button. The button shows when
  `FurnitureBaseComponent.IsBroken` is true and the owner is the local player. `OwnerId` 0 also
  shows the button (a zero owner is treated as Everyone); this feature does not send for it.
- **Action:** the static `HomelandProtocolManager.Repair(uint netId)` over AuraMono — the manager
  builds and sends the `RepairBuildItemNetworkCommand` itself, so this is byte-for-byte what the
  button puts on the wire. No proximity, no interaction, no kit item.
- **Scan:** while enabled, every `FurnitureBaseComponent` in the loaded world is enumerated through
  the pinned AuraMono `GetComponents` path about every 2.5 s (5 s backoff after a failure). A broken
  piece is sent only when `get_OwnerId` equals the local player net id
  (`PlayerDataCenter.GetSelfNetPlayerId`). That is the same id the Repair button checks: Interaction
  21 uses house-permission type Self, which the settings screen does not expose, so nobody else's
  furniture can be repaired. `HomeNetId` is the house instance and is not this check. `OwnerId` 0
  and a failed owner read are skipped, not sent. At most
  8 repairs go out per pass; heals and refusals are still applied past that cap, and the rest wait
  for the next pass. Each broken piece of yours gets one repair sent; it is then held in a pending set until
  the server answers — never re-sent while waiting. A pending entry with no ack at all after 12 s
  is dropped and the repair re-sent (covers a missing `RepairResultEvent` hook).
- **Server ack decides success.** `RepairResultEvent` (dispatched by `HomelandSyncSystem` from the
  server's `RepairBuildItemNetworkEvent`) carries `buildItemNetId` + `errorCode`; a non-zero code
  (`RepairBuildItemFailed = 91`) means the server refused — that netId moves from the pending set
  into a refused set that blocks re-sends (IsBroken stays true after a refusal, so merely dropping
  the pending entry would let the scan send it again every 2.5 s). Only refusals of sends this
  feature itself made are recorded: a late packet after the state was cleared (toggle off / scene
  change) and refusals of other players' or manual repairs fall through and are ignored, so they
  can never block auto-repair of a reused netId. The "repaired" moment is the next scan seeing
  `IsBroken` clear on a pending netId whose `OwnerId` is still the local player. A reused netId that
  is not ours is dropped with no toast. `SetRepaired` is the client write behind that clear and is
  never called.
- **State hygiene:** the pending set and the refused set are cleared on world change (netIds are
  room-scoped) and when the toggle flips off, so a leftover entry can never suppress repair of a
  reused id in the next town or be toasted as fixed.
- **Toast:** "Auto fixed furniture: N" fires only when a repair actually lands (ack) and the piece's
  `OwnerId` is still the local player, never on send; one line per healed piece. An empty component
  scan reports "no broken furniture"; "scan unavailable" is only a failed query. Refused pieces are
  counted in the scan status (`refused xN`) so a town where every broken piece was refused does not
  report "no broken furniture".
- ⚠ Sends real commands to a live server on its own schedule, unattended — your own broken furniture
  is repaired without you doing anything while the toggle is on. Someone else's furniture is not.
- Persisted; default off. Self → Main. Source: `buddy/FurnitureAutoRepairFeature.cs`.

### Anti-AFK

- Periodically simulates mouse input to reduce idle kick.
- Configurable interval (5–120 seconds).

### Building — Bypass Overlap

- Client-side building placement overlap bypass: Mono `NativeDetour`s on
  `IntersectionTesting.Test` and `BuildSingle.OverlapCompleteWithSlab` (no Harmony / IL2CPP patch).
- The game's own **Ignore Overlap** setting (2026-09-24, needs Home Evaluation > 1500) is weaker: it
  still refuses overlap with scene colliders and slab-on-slab overlap, and it is hidden below the
  score. Details: [HOUSE_BUILDING.md §12](./HOUSE_BUILDING.md).
- Credits third-party contributor in UI.

### Building — Unlock all wall / floor paint styles (Self → Building sub-tab)

- Lists every `Housetexture` row in the build paint panel, not just the ones the account owns.
  137 rows total (type 1 = wall 64, 2 = floor 50, 3 = ceiling 19, plus 4 with type 0); only **43**
  carry no unlock condition. The other 94 carry `PlayerHomeLevel >= 999` (93) or
  `PlayerHomeLevel <= -10` (1) — deliberately unsatisfiable, i.e. reachable only through a
  server-synced unlock entity.
- `BuildPaintPanel` has no lock check of its own: the single filter in the whole path is
  `HouseTextureClientService.GetAllUnlockTexture()`, which admits a row when
  `HouseUnlockClientService.IsHouseBuildUnlock(Texture, id)` says so, or when the row's
  `unlockConditionExpression` evaluates true locally.
- **Two Mono `NativeDetour`s**, no Harmony / IL2CPP `.text` patch:
  - `HouseUnlockClientService.IsHouseBuildUnlock(type, id)` → true **for `Texture` only**; every
    other type falls through to the trampoline. `HouseBuildItemUnlockType` is
    `{ None, Material, Texture }` and the same method also gates the build-shop catalogue
    (`HouseMaterialClientService.MaterialIsUnlock`) and house modules — answering true for those
    would advertise furniture the server refuses at save time anyway with
    `ErrorCode.ShopConditionNotEnough` (→ loc 92889, *"Shop unlock conditions not met."*).
  - `HouseTextureClientService.TextureIsUnlock(id)` → true. `GetAllUnlockTexture` does **not**
    call it (the logic is duplicated inline), but `CraftBank.CheckTextureIsLock` →
    `BuildModule.CheckCanPutModule` does: without this second hook a blueprint/module carrying a
    locked texture would still be refused.
- Both delegates return `byte`, never `bool` — Mono hands a 1-byte result back in AL and the
  default `Boolean` marshalling would read all four bytes of EAX off the trampoline.
- The detours are installed once and **never undone** (tearing a live detour down across a world
  change corrupts); the toggle only flips a static bool the hook bodies read, so switching off
  restores stock behaviour without touching native code from a UI callback. Reopen the paint panel
  after toggling — the list is rebuilt on `RefreshChosen()`.
- **Unverified:** whether the server keeps a style it never granted.
  `XDT.Scene.Shared.Modules.Player.ErrorCode` has ~40 build codes and none is about a texture or
  paint material (items have `ShopConditionNotEnough`) — suggestive, but an argument from silence.
  Treat surviving a relog as the only proof.
- Toggle persisted in config (`paintStyleUnlockEnabled`). Implementation:
  `PaintStyleUnlockFeature.cs`; UI row in `HeartopiaComplete.UguiBuildingContent.cs`.

### Building — Free place & rotate for all items (Free Placement list: Self → Building and the floating Move Panel)

- Lets the game's own **Free** rotation (1° steps) and free placement be chosen for the items it
  blacklists from them: whole entity types `wall` (209), `floor` (214), `quarterwall` (227),
  `lighting` (55), plus 360 staticIds (77 staircases, fan terraces, platforms, pools, cubes,
  windows, pillars, glass floors, Ice Rink Flooring 35383 …) — table `FreePlaceAndRotateBlackList`.
- The rotation is snapped once, at confirm, in `BuildSingle.GenConfirmOption` with
  `EffectiveAnglePrecision(element.anglePrecision, settings.rotatePrecision)`, which returns **1**
  whenever the mode is Free, and `GodCraftMode.OnUpdate` copies `HomelandSystem.rotatePrecision`
  into those settings every frame. The blacklist is enforced **only in the UI**
  (`BuildStatusPanel` / `SimulationBuildStatusPanel.ApplyFreePlaceRotateBlackList`, reached from
  `EnableTarget`), which forces Free → Fixed90 for a listed object. `EnableTarget` skips that for a
  group — the gap a player used to leave Ice Rink Flooring at 30° with `anglePrecision` 90.
- Implementation: no detour. The two `HashSet<int>` lists on `BuildModule`
  (`_freePlaceRotateStaticIdBlackList`, `_freePlaceRotateEntityTypeBlackList`) are emptied with
  `Clear()` after first calling the game's own `InitFreePlaceRotateBlackList()` (so its table
  source is recorded and the lists are not rebuilt behind our back). A 1 Hz count check re-clears.
  `IsFreePlaceRotateBlackListed` is not detoured on purpose: it has two one-argument overloads,
  `(int)` and `(IBuildObject)`, that name + arity cannot tell apart. Switching off calls the init
  once, restoring the lists from the table.
- One list gates both free rotation and free placement, so both become available; neither is
  forced. Refocus the object after toggling — the panel re-evaluates on the next focus change.
- **What keeps a free angle after save (verified live):** Ice Rink Flooring (35383) — yes;
  walls — yes; plain **Flooring — no**, it snaps back to 90°. Other listed items are untested.
  The wire carries whole degrees (`ToBuildingRotValue` packs `(x<<20)|(z<<10)|y`), so the floor
  snap is the storage format, not the client: a plain floor is kept as
  `ServerLocationCollection` / `LocationCollection` — an axis-aligned box in grid cells plus
  `rotation /= 90` (integer division) — and `BakeRenderingProcessorFloor` draws it with
  `Quaternion.identity`, using rotation only to pick the plank direction. Do NOT generalise this to
  all structure: `BakeRenderingProcessorWall` decodes the same `LocationCollection`, yet walls keep
  their angle, so off-grid walls evidently end up in another representation (not yet traced).
- Toggle persisted as `freePlaceRotateUnlockEnabled`. Implementation: `FreePlaceRotateUnlockFeature.cs`.

### Building — Free colour picker for furniture (Self → Building sub-tab)

- A floating window with a graphics-app picker (SV square + hue strip + hex field + the item's own
  palette), shown automatically while a **dyeable** object is focused in build mode.
- **What the owner sees is not what a visitor sees.** The owner's renderer
  (`DyeColorClientUtil.GetDyeColor`) paints the raw packed `Color32`. A second client shows the
  colour only when that `Color32` is byte-identical to one entry of this item's palette. One
  channel off is drawn as the part's default, not as a near colour. Full rule, the window
  measurement, and the Confirm/Save split: [DYE_REPLICATION.md](./DYE_REPLICATION.md).
- `DyeColorCosts` keys on `(staticId, body)` — the part, so the price does not depend on which
  swatch was picked. Measured 2026-09-09 on Workbench 330001: a pure-magenta `0xFF00FFFF` was
  accepted and the server charged 2 Dye (`41001`, 11 → 9). That was not a two-client check. A
  rejected op would have hit `RevertInvalidLocalOperations` + `CraftBank.RevertCurrency`.
- The game itself ships an unreachable version of this: `DyeColorPanel_Auto` binds
  `customDyeBar@go` (H/S/V sliders, three recent-colour slots, confirm/cancel) and the server syncs
  `LatestUsedDayColorComponent` for the recent list — but the only code that reveals it hangs off a
  list cell at `index == colors.Length` while the list is filled with `SetCount(colors.Length)`, and
  nothing binds the sliders.
- **Dyeable** = not structure (`HomelandSystem.CheckCanPaint` — EntityType wall/floor/quarterwall
  take the paint-style flow) **and** at least one `ColorPart` with a non-empty `colors` array in
  `DyeColorConfig.itemDyeColorConfigs[staticId]`. The Building page shows the verdict as a line
  under the toggle, including the reason when the answer is no.
- ⚠ Walls / floors / ceilings are deliberately refused: their colour lives in the bake as ONE BYTE
  of palette index per location, re-resolved as `material.colorThemes[colorindex]` in
  `BakeRenderingProcessorFloor`/`Wall`. An arbitrary RGB has nowhere to live there.
- Implementation notes: the SV square is three stacked Images (hue fill + white saturation ramp +
  black value ramp), so only a `img.color =` changes with the hue — no per-frame texture rebuild.
  Pointer input is POLLED like the kit's window drag (no injected `IDragHandler`). The object
  recolours live, throttled to 12.5 Hz with a guaranteed apply on release; the focus walk runs at
  10 Hz and pauses entirely during a drag. Nothing is sent by the picker. Confirm on the dye
  panel only queues a local `OptionDyeColor`. The upload is `BuildStatusPanel.Save`, and only
  while craft state is Free — see [DYE_REPLICATION.md](./DYE_REPLICATION.md). A colour that is
  not an exact palette entry stays on the owner.
- Toggle persisted in config (`furnitureDyePickerEnabled`). Implementation:
  `FurnitureDyeFeature.cs` (model) + `HeartopiaComplete.UguiColorPicker.cs` (window).

### Chat Translate Unlock

- Unlocks chat translation for messages the game refuses to translate: the game tags every
  message with the **sender's UI language** (`ChatMessageComponent.LangCode`, reported once via
  `ConnectScene_CS`), not the language of the text — so a player typing e.g. Russian on an
  English UI produces messages an English-UI receiver gets no Translate button for.
- Hooks the `ReceiveChatMessage` EventCenter event (scalar fields only) and for non-self
  messages whose langKey **equals** ours sends `ChatProtocolManager.RequestTranslateStream(msgId,
  originalText)` directly (AuraMono static invoke), skipping the client-side langKey gate. The
  text is resolved by msgId from `ChatSystem.record` — the stream endpoint rejects an empty
  `OriginalMessage` with 4207. Foreign-langKey messages stay with the game's own translate
  pipeline (its in-panel Translate toggle) — never double-requested, because duplicate stream
  chunks would corrupt the game's append-only translation cache.
- The langKey gate is **client-side only**: the server translates by detecting the language of the
  supplied text, so these messages do get translated once the request goes out (verified live).
- Results ride the game's own stream pipeline (`RequestTranslateStreamResultEvent` →
  `ChatSystem` cache → `TranslateResultUIEvent`), so bubbles/HUD/history update natively.
- Requires the overseas game build (translation service); server weekly char limits still apply.
  Toggle persisted in config (`chatForceTranslateEnabled`). Implementation:
  `ChatForceTranslateFeature.cs`.
- Sub-toggles:
  - **Debug Log** (`chatTranslateVerboseLog`) — per-message decision trace (sender langKey vs
    yours, message text, and every server stream result incl. game-initiated) to the mod log.
    On completion logs the finished translation (`orig -> translated`), not just errors.
  - **Force ALL Languages** (`chatTranslateForceAllLangs`) — also request foreign-langKey messages,
    but only when the in-game Translate toggle is off (never double-request the game's own path).
  Note: the Debug Log toggle is **session-only** — it is never saved to config, so it always starts
  off (it prints a line per chat message).

### Clean Photos — hide mod surfaces in in-game photos (Self → Privacy sub-tab)

Every in-game photo flow — the menu camera (**GamePhotoMode**) and the automatic **QuickSnap** shots on
balloon / sightseeing / coaster / skate / hide-and-seek — hides the game's own UI panels for the capture
frame, then reads the composited backbuffer. Mod canvases are not in the game's UI layer registry, so
they were composited into every photo. The mod hooks the same
`CanvasSnapStateRequestedEvent{active}` the game dispatches around each capture (payload table in
[GAME_EVENTS.md](GAME_EVENTS.md)) and mirrors its hide window — no poll, no patch.

| Toggle | Default | Covers |
|---|---|---|
| **Hide mod UI in photos** (`hideModUiInPhotos`) | ON | The six `CreateUguiWindow` canvases (menu shell, Avatar Studio, Action Panel, Building Move Panel, Dye Picker, Quest Assistant), toast root, status-overlay root |
| **Hide mod ESP in photos** (`hideModEspInPhotos`) | ON | `HeartopiaModOverlay` (screen-space ESP tags / crosshair) and `Universal_Mushroom_Radar` (world-space radar markers) |

The hide is re-applied at the end of every `LateUpdate` while a capture is in flight — the toast and
status-overlay drivers re-show their roots in `OnUpdate`, and `QuickSnap` captures one frame after the
event — and each root's `activeSelf` is restored from the value saved when the hide began, so a window
the user had closed stays closed. A 10 s watchdog and a world-epoch change force the restore if a
capture flow is torn down before its `active=false`. Implementation `HeartopiaComplete.PhotoSnapUi.cs`;
roots register at the mod's own window-creation chokepoints only.

### Party & Events Auto-Decline (Self → Privacy sub-tab)

**Four** toggles, in two independent pairs — because the game has two parallel "join other players"
systems that look the same in the UI and share no code:

| Pair | Covers | Table | File |
|---|---|---|---|
| **Party** | the 5 minigame party types: Free, Sea Fishing, Tea, Obstacle, Hide-and-Seek | `Party` (5 rows) | `PartyAutoDeclineFeature.cs` |
| **Events** | every scheduled world event — all the fish-shoal events (Neritic Shoal Event = id 225/226), toy-fish, ice-crystal fish… | `ActivityEvent` (~606 rows) | `ActivityEventAutoDeclineFeature.cs` |

**The daily events that auto-join you in an area are the Events pair, not the Party pair.** A party
toggle will not touch a shoal event and vice versa; if a toggle appears to do nothing, first check
which subsystem the thing you are testing against actually belongs to.

The Events pair mirrors the Party pair exactly: `ActivityInvitedEvent` /
`OtherRoomActivityInvitedEvent` suppressed for invites, `SelfActivityChangedEvent` +
`ActivityEventSystem.IsSelfInActivity()` as the membership trigger,
`ActivityEventProtocolManager.SendQuitActivityEventCommand()` to leave, and
`OnRequestJoinActivitySuccess` (plus an invite deliberately let through, plus `IsSelfVisitor()`) as
the deliberate-join discriminators. Persisted as `activityAutoDeclineInvites` /
`activityAutoLeaveEvents`, both default off. Verbose tracing: `MasterLogActivityAutoDecline`.

One known gap on the Events side: activities *do* have a real reject command
(`SendRejectActivityEventCommand`, `ActivityOpType.Reject = 3`) that the game sends on hang-up, but
it needs the inviter's **short** id while the event carries only net ids — and the conversion
(`TryGetPlayerShortId(uint, out long)`) is a value-type out-param through `mono_runtime_invoke`, the
documented stack-corruption trap. So invites are suppressed rather than rejected: the inviter sees a
timeout instead of an immediate decline.

The Party pair below (`partyAutoDeclineInvites` / `partyAutoLeaveParties`, both default off). Kept
separate on purpose: the first is side-effect free, the second talks to the server.

- **Auto-Decline Party Invites** — an invite is not a dialog, it is a **phone call**
  (`PartyInvitedEvent` → `PartyModule.NoticeInvited` → `PhoneModule.AddCall` → 30 s ringing
  overlay → missed-call entry + red point). The toggle suppresses the `PartyInvitedEvent` /
  `OtherRoomPartyInvitedEvent` dispatch, so no call is ever built: no ring, no overlay, no missed
  call. **Nothing is sent to the server** — the game has no "reject party invite" command at all
  (`PhoneModule.DropCall` only emits a reject for activity and joint-building calls, the party
  branch is empty), so a suppressed invite looks exactly like a missed call.
  - Trade-off: the same handler feeds `_canJoinPartyIds`, which gates
    `PartyModule.CanJoinToPrivateParty`. While this is on, a **private** party you were invited to
    cannot be joined by hand — the invite never reaches the client. Open parties and the party
    festival are unaffected.
- **Auto-Leave Parties Joined By Area** — walking into a party's home area joins you to it, and
  that is **100% server-side**: the client's 500 ms area tick
  (`PartyClientService.CheckPlayerPartyArea`) only raises local enter/leave events and sends no
  join, so there is nothing to refuse — the only possible answer is to leave afterwards. The
  toggle watches `PartyMembershipChangedEvent` and calls `PartyProtocolManager.LeaveParty()`, the
  exact static behind the in-game Exit button, which is why it inherits the server's "left
  deliberately → do not re-add me when I walk back in" behaviour.
  - **Your own joins are left alone.** Two signals mark a membership as deliberate:
    `ApplyPartyGameResultEvent{Success}` (only ever produced by a join *we* requested; an area
    auto-add arrives as `JoinPartyTipsEvent` instead) and `PartySystem.IsSelfVisitor()` (visitor
    status in another town is only reachable by clicking Join on a cross-town party).
  - Attempts are capped — 3 s apart, at most 3 per 60 s — after which the feature stops and toasts
    *"leave the party area on foot"*. In normal operation exactly one leave is ever sent; the cap
    only exists for edge cases (party recreated with a fresh netId, re-invite, server restart) and
    for a server that refuses the leave outright (`PartyErrorCode.NotAllowLeaveParty`, e.g. during
    hide & seek).
- The Privacy sub-tab shows a live counter (`Invites declined: N | parties left: M`) and the
  feature's status line. Verbose tracing: `MasterLogPartyAutoDecline`.

### Auto-Claim Event Rewards (Self)

Drains the rewards of a player-hosted **ActivityEvent** the moment it ends, so the "Claim Rewards"
button on `PartyMembersPanel` never has to be pressed. Implementation:
`ActivityRewardAutoClaimFeature.cs`, persisted as `activityRewardAutoClaim`. The toggle sits on the
main Self tab, not under Privacy — it claims rewards rather than refusing contact.

- **The button does not claim.** `PartyMembersPanel.ClaimReward` only opens `EventRewardPanel`; the
  claim is two independent static sends in that panel —
  `ActivityEventProtocolManager.SendGetActivityEventRewardCommand(Personal|Team, info.NetId)`. The
  feature calls the **manager**, never building `GetActivityRewardCommand` itself: its `RewardType`
  is an enum field and `TrySetObjectMember` cannot set enums without `Enum.ToObject`.
- **Gates mirrored from the panel:** `ActivityEventSystem.CanGetReward(idArg, netId, type)` — the
  same call that drives the button's interactability — where `idArg` is
  `GetPersonalGoalId(staticId)` for Personal (a `0` result means the event has no personal goal, so
  that half is skipped for good) and `staticId` itself for Team; plus `CheckRewardClaimed(netId,
  type)`, the local dictionary the game's own panel writes, which stops a second send after a manual
  claim. `CanGetReward` is backed by a server-pushed component and can turn true *after* the end, so
  the job polls every 2 s for up to 120 s instead of firing once.
- **Trigger costs zero hook slots.** `SelfActivityChangedEvent` is already hooked by the auto-decline
  half at `payloadBytes` 0; re-registering appends a second handler to the same entry and grows the
  payload to 64 for both. `hasValue` of its `ActivityEventInfo?` is the end discriminator — every
  join/start/update dispatch is `default(...)`, while both end paths (organizer via
  `ActivityEndEvent`, participant via `QuitActivityEvent{ActivityFinish}`) converge on
  `OnEndActivity` and set it. Jobs dedupe by netId because both can fire for one end.
- **Offsets** (bare, i.e. boxed minus 16): `hasValue`@0, `NetId`@8, `StaticId`@12, `StatusType`@32 —
  `ActivityEventInfo` keeps declaration order and `Nullable<T>` on this build is corefx-ordered
  (`hasValue` first), both measured live.
- **Why the event payload and not the list.** `GetAllActivityEventInfo()` is a safe reference-returning
  call, but it is useless at end time: the end is raised with `needWithDestroy: true`, so the entity
  may already carry `NetworkEntityDestroyedTag` while the list defaults to filtering those out. The
  list is used only for the world-ready sweep (an event still sitting in `Ending` after a relog),
  filtered by `StatusType == Ending` and `CheckPlayerInActivity(netId, selfNetId)`.
- **Failures are silent.** `ActivityRewardRefreshEvent` is dispatched only on
  `ActivityErrorCode.Success`; a rejection goes to `ShowErrorToast` and never reaches the mod. A
  claim is therefore judged by the *absence* of an ack: no ack in 10 s → one retry → give up with a
  `FeatureLog.Fail` naming netId/staticId. An event that simply ended with an unmet goal logs at
  `Once`, not `Fail` — that is the normal outcome of a lost team target.
- One command per 2 s tick, so the two claims of an event never leave in the same frame.
- **Separate toggle: "Hide the event results panel"** (`activityHideEndPanel`).
  `ActivityEventEndingNoticeRequestedEvent` has exactly one listener
  (`UIEventBridge.OnActivityEventEndingNoticeRequested`) whose body only opens
  `PartySoonPanel(Finish)` and, when the event's `isOpenResult` is set, wires the callback that
  opens `PartyMembersPanel`. Suppressing the dispatch removes both and nothing else. Deliberately
  NOT tied to auto-claim: that panel is also the only manual claim route, so hiding it is the
  player's call rather than a side effect of automation.
- **The trigger reads BOTH candidate `Nullable<T>` layouts.** `ActivityEventInfo` itself was
  measured, but the wrapper was not — the offsets came from describing the open generic and
  inferring the closed instantiation, and the first live run produced no trigger line at all while
  the game's end panel opened normally. corefx order (`hasValue` first → NetId@8/StaticId@12) and
  Mono order (`value` first → NetId@0/StaticId@4, `has_value` past the 64-byte snapshot) are both
  read and both offered as jobs; a misread pair is harmless because nothing is sent until
  `CanGetReward` accepts that netId, which it never will for garbage. The first 12 dispatches dump
  their leading bytes at `FeatureLog.Life` so the layout gets settled from evidence.
- ⚠️ **Not yet witnessed at a real event end** — the layout was measured while nothing was ending, so
  the dispatch order and the `StatusType` value at that instant are read off the decompiled code.
  The trigger therefore logs every end it sees at `FeatureLog.Life` unconditionally: the first real
  end is meant to confirm `hasValue=1` with a sane netId/staticId before the automation is trusted.

### Custom Jump (Self → Fun sub-tab)

- Four numeric input fields that retune the player's jump arc by writing the game's live
  `MotionConfig` (`LevelScriptableConfig.Instance.playerMotion`) — the object every jump/gravity
  constant is read through, every frame, with no caching:
  - **Jump Height, hold (m)** → `JumpingHighest` (default 1.3)
  - **Jump Height, tap (m)** → converted to `JumpingInitSpeed` via `v = √(2·|G|·h)` (default 0.72 m
    = the stock 4.8 m/s launch)
  - **Gravity (m/s²)** → `Gravity`, stored positive and negated on write (default 16)
  - **Fall Speed Limit (m/s)** → `FallingSpeedLimit`, likewise (default 13)
- **The two heights are separate on purpose.** While Space is held the game solves a dynamic
  gravity so the apex lands exactly on `JumpingHighest` (`StandLocomotion.cs:406-443`), which means
  raising the launch speed alone does nothing for a held jump — "hold" is the number that raises it.
  A tap never reaches the solver, so it is governed by launch speed vs gravity instead.
- **Reset to Defaults** button restores the values the *live game* had (captured off the config
  object before the first write), falling back to the stock constants if the feature has not applied
  yet this session. It rewrites the four inputs only — the toggle is left as-is, since Custom Jump
  on + default values is the same arc as off.
- **Fully client-side**: no signal, no packet, no dirty-mask status. (The trampoline's
  `moveComponent.SetMoveSpeed` route would have gone out over `SendSyncStatus`; this one does not.)
- Heights clamp to 0.2–8 m, gravity to 2–60, fall limit to 3–80. The upper bounds are a
  fall-through guard, not taste: `XDCharacterController` sweeps once per frame, so a much faster
  launch starts tunnelling through floors and stair colliders.
- Originals are captured from the live object before the first write and restored when the toggle
  goes off; values re-apply on a 0.5 s throttle so a config reload cannot silently revert them, and
  nothing is attempted outside a loaded world (`IsGameDataQueryable`).
- Caveat: the constants are **global**, so remote players' jumps look altered on your client too,
  and skating / holding-hands locomotion read the same values. Cosmetic only.
- Toggle + the four values persist in config (`jumpTuningEnabled`, `jumpTuningHoldHeight`,
  `jumpTuningTapHeight`, `jumpTuningGravity`, `jumpTuningFallSpeedLimit`). Implementation:
  `JumpTuningFeature.cs`.

### Quiet congratulation popups (Self)

Swallows the family of full-screen "well done" cards the game throws up after a collection
milestone, at the event level — the panel is never built.

| Channel | Event | Panel |
| --- | --- | --- |
| Справочник → сертификация коллекционера | `XDTDataAndProtocol.Events.PictorialProgressRewardEvent` | `PictorialProgressRewardPanel` |
| Ранг коллекционера | `XDTDataAndProtocol.Events.CertificationLevelUpEvent` | `PictorialCollectLevelUpTipPanel` |
| Достижения | `XDTGameSystem.UI.AchievementUnlockedNotifyEvent` | `AchievementTipPanel` |
| Уровень хобби | `XDTGameSystem.UI.HobbyUnlockedEvent` | `HobbyUnlockPanel` |
| «Новая запись в справочнике» | `XDTGame.UI.PictorialTipShowRequestedEvent` | `PictorialTipPanel` |
| BattlePass collect tip | `XDTGameSystem.UI.BattlePassCollectTipEvent` | `BattlePassCollectTipPanel` |

- Each of these events has exactly **one** listener in the whole game (`UIEventBridge`) and each of
  those handlers does nothing but `SomePanel.Open(...)`. Rewards are already granted server-side
  before the dispatch (`MailSyncSystem` raises them off a `RewardNotice`), and every panel on the
  receiving end is display-only — none sends a protocol, marks anything read, or writes PlayerPrefs.
  Suppressing the forward therefore removes the visual and nothing else.
- Same mechanism as Skip Show Off's `AlertRewardsEvent`: a suppress-forward hook on the EventCenter
  dispatch detour. No `.text` patches.
- **Hooks register lazily**, only the first time the toggle goes on — slots are never released and
  the pool is shared with every other feature, so an unused filter costs nothing. A refused hook is
  logged at Warning naming the channel, because the visible symptom would otherwise read as
  "the toggle does nothing".
- Not covered: the "Obtained" reward modal (`AlertRewardPanel`) — that one lives under **Skip Show
  Off**. Persisted as `quietCongratsPopups`. Implementation: `QuietPopupsFeature.cs`.

**Separate toggle: "Hide the Battle Pass reward popup"** (`quietBpPayRewardPopup`).
`AlertBPPayRewardPanel` — the granted battle-pass rewards *plus* a "buy the paid pass" upsell
(`payRewardBg` / `toBuy@btn` / `payRewards@list`) — so it is not a pure congratulation card and gets
its own switch and its own hook latch. Chain: `MailSyncSystem` (`WorldSystem.ShowBattlePassPayReward`)
→ `ShowBpPayRewardEvent` → `DefaultModule.ShowBpPayRewardEventHandler` (pure field copy) →
**`XDTGameSystem.UI.AlertBPPayRewardEvent`** → `UIEventBridge.OnAlertBPPayReward` →
`AlertBPPayRewardPanel.Open`. Hooked at the lower, terminal channel for the same reason
`AlertRewardsEvent` is preferred over `AlertRewardEvent`. payloadBytes 0.

**Separate toggle: "Hide animal cards"** (`quietAnimalCardPopups`, own latch, two hook slots).
Two wild-animal cards, both display-only with a single `UIEventBridge` listener whose handler is a
bare `Panel.Open`:

- **Bond Level Up** — `AnimalModule.OnWildAnimalFavoriteLvChanged` →
  **`XDTGameSystem.UI.WildAnimalLevelUpEvent`** `{AnimalGroup group}` →
  `UIEventBridge.OnWildAnimalLevelUp` → `AnimalLevelUpPanel.Open`. A full-width card ("Tap empty
  area to close") that sits there until it is tapped — the one the visiting-gift auto-claim keeps
  raising. payloadBytes 4 (the group, traced only).
- **An animal came to visit** — `AnimalModule.OnWildAnimalVisitEventChanged` →
  **`XDTGameSystem.UI.WildAnimalVisitNotifyEvent`** → `UIEventBridge.OnWildAnimalVisit` →
  `AnimalArrivedTipPanel.Open`. payloadBytes 0 (group + bool, Mono picks the layout).

Bond level and visit state are server-side and already updated when the dispatch happens, so
swallowing it removes the card and nothing else. Default **Off**.

### Game UI — Custom UI Timings (Self → Game UI sub-tab)

- Editable display durations for the game's tip/toast popups: item-obtained bubbles
  (`LightToastPanel`, game default 2.5 s), text toasts, buff icon toasts, and the four
  `HarvestTipPanel` banners (pictorial / achievement / cat-buff / task).
- Overrides float fields of the live `TipShowTimeConfig` (`ConfigManager.TipConfig.TipShowTimeConfig`)
  via AuraMono `mono_field_set_value`; re-applied on a 0.5 s throttle so config reloads can't revert it.
- Originals captured before the first write; disabling the toggle restores them.
- Sliders 0.5–15 s + "Reset to game defaults" button; persisted in config
  (`gameUiTimingsEnabled` / `gameUiTimingSeconds`). Implementation: `GameUiTimingsFeature.cs`.

### Minimap Zoom (Self → Minimap sub-tab)

- Scales the HUD minimap: **Zoom** 0.5×–3× (above 1× = closer). Applies to both minimaps — the
  normal `StatusPanel` one and the `VehicleStatusPanel` one shown while riding.
- **Auto-zoom by speed**: 0 m/s → "Zoom at rest", the current car's `RunForwardMaxSpeed`
  (8 m/s on foot) → "Zoom at top speed" (0.3×–1.5×), log-interpolated. **Reaction**
  Smooth / Normal / Fast sets how fast it zooms out when speeding up, how slowly it zooms back
  in, and how long a slowdown is ignored first.
- Speed: on foot / swimming / skating `MovementComponent._realSpeed`; driving the vehicle
  controller's `moveSpeed`; as a passenger (`VehicleLocomotionRemote`, whose `currSpeed` only
  mirrors network messages and sticks) the visible minimap's own offset delta.
- How: `maproot@t` scaled by k, the spot layer `map_sketch@t` scaled 0.55k with its offset
  rewritten every frame after `CommonMapBar.TriggerByMe`, spot icons counter-scaled to keep their
  size, and `MiniMapSystem.distance`/`trackDistance` divided by k so spots stay inside the circle.
  `MapSystem.MapRatio` is not touched (the big map shares it). Client-only UI; nothing is sent.
- **Look-ahead while moving** (10–60 % of the radius, on the same speed scale as the zoom curve, so
  running offsets about half as far as a car at full speed): the arrow moves
  off-centre so more map shows ahead — straight down the screen with the game's rotating-map
  setting, behind the heading with north-up. Arrow, `maproot@t` and the spot layer get the same
  offset. The spot cut-off centre (`DefaultModule._playerMapPos`) cannot be moved (the game
  rewrites it before the spots tick), so while look-ahead is on `trackDistance` is unbounded,
  `distance` reaches the far edge ahead, and the mod applies the vanilla rule itself against the
  shifted circle: an icon whose centre is outside is put on the rim along the ray from the arrow
  if it is a tracked pin / notification, hidden otherwise. Tracked icons are recognised by matching
  positions against `MiniMapSystem.GetMiniMapSpots()` (`isTrackedPoint || isNotification`, every
  0.5 s). Icons may overhang the rim exactly as in vanilla (no mask).
- Disabling restores the vanilla scales, positions and the original distances. Persisted as
  `miniMapZoomEnabled` / `miniMapZoomRest` / `miniMapAutoZoomEnabled` / `miniMapZoomTop` /
  `miniMapZoomReaction` / `miniMapLookAheadEnabled` / `miniMapLookAheadAmount`. Implementation: `MiniMapZoomFeature.cs` (+ `HeartopiaComplete.UguiMiniMapContent.cs`).

### Game LOD — World Detail / Draw Distance (Self → Game LOD sub-tab)

Overrides the game's five client-side LOD/streaming systems so more world objects render, further
away, at higher quality. All controls default OFF, re-apply idempotently every ~2.5 s (world
reloads / mode switches recreate the managers), and revert to game defaults when switched off.
Implementation: `GameLodFeature.cs` + `HeartopiaComplete.UguiGameLodContent.cs`; research map in
memory `world-lod-streaming-map`.

| Section | Controls | Mechanism (all AuraMono; mirrors the game's own debug `ObserverPanel` where one exists) |
|---------|----------|------------------------------------------------------------------------------------------|
| Furniture & buildings | toggle + max objects (60–5000), draw distance (100–9999 m), mesh detail distance (100–2000 m) | `IRenderingSystem.LoaderManager.SetParam(max, loadNum, 20, strucLoadNum, dist[4], dist[4], meshDis)` via `Managers._serviceDic` walk + `LayerDistanceCulling.Instance.enabled=false` (the `ObserverPanel.SetHomeland` recipe); per-frame budgets scale with the cap (`max/500` clamped 3–10, `max/125` clamped 20–40) instead of the game's flat 3/frame, which meant ~28 s of pop-in at cap 5000; revert re-reads `RenderLoadConfig` getters (`RevertBuildLoader` recipe) and re-enables the culler |
| Mesh quality | LOD-bias boost toggle + slider ×1–×4 | `AreaPriorityManager.UpdateGlobalLodBias` — re-asserted because the low-FPS governor in SignificanceManager drops the bias to 0.2. **A "Force max mesh detail (BRG LOD0)" toggle was removed 2026-07-27**: `BrgManager.ForeceLOD0` is read in exactly one place in the game — native `_BrgRenderSystem._Add` — and when true it discards the per-instance override material array and rebuilds the batch from the shared prefab material. UGC textures live only on per-instance clones of that material, so the flag blanked every photo frame, jigsaw puzzle, drawing board and display shelf. Not fixable from the mod (the array is dropped inside IL2CPP native code) and redundant — LOD bias reaches the same visual goal via `lodDist / bias` without touching materials |
| Vegetation, rocks & islands | toggle + absolute detail value (10–1000, default 300) + "Also apply while the world loads" + "Rebake now" | writes PlayerPrefs `PC_LODBIAS` = **the slider value verbatim** — a QUALITY factor: `TreeLoad` computes `num = pref/10` and divides its baked thresholds by it, and those thresholds behave like `screenRelativeTransitionHeight` (bigger = swap sooner), so **higher pref = high-poly held further** (proven live: 30→3 made the swap closer, 30→300 gave the wanted distance). The game's own value is captured **once** at config load and **persisted** (`gameLodVegetationBaselinePref`) purely so the toggle can restore it; it is sanity-capped at 100, since anything higher is the mod's own output rather than a game setting. **Terrain and island chunks bake this value at chunk-load time**, so a post-load rebake (which only reaches instance blocks under `QualityLoader`) can never fix the chunks that loaded behind the splash screen — hence the explicit "Also apply while the world loads" checkbox: on = full terrain detail everywhere but slower loading, off (default) = fast loading with coarser chunks near spawn. Applied by rebaking `TreeLoad.SetAllDynamicInstanceBlockEnable(false→true)` + `HomeLoad.Inst` OnDisable/OnEnable (fails loudly when the scene has no `QualityLoader` root); re-asserted + auto-rebaked when the game's settings UI overwrites the key. **This is the lever for big baked scenery** (islands, cliffs, rocks): BRG geometry has no `Renderer` and no collider, so it never appears in physics or renderer scans |
| Landscape (HLOD + scene chunks) | toggle + distance multiplier ×1–×4 | **IL2CPP interop, not AuraMono**, two subsystems under one toggle: (a) `Unity.HLODSystem.Streaming.HLODController` public fields `hlod1/2LoadAndVisDistance`; (b) **`SceneLoader.SceneLoaderRoot.configs[]`** — the base-scene chunk streamer that owns rock/island low-poly→high-poly swaps: multiplies `loadDistance`/`unloadDistance` and every `hlodDistances[]` element (element writes hit the live array the LoadLayer holds). Both found via `FindObjectsOfType` + `FindObjectsOfTypeAll` fallback; originals per instance, restored on revert; applies live |
| Props (XDLod) | force-max-detail toggle | walk `XDLodManager.Instance.xdlodgroupmap.Keys` (AuraMono, pinned, budget 300 + rotation) → `XDLodGroupComponent.ForceLOD(0)`; only groups the mod forced (tracked by netId) are `ForceLOD(-1)`-reverted — game-forced NPC groups untouched; skips groups already forced by the game |
| Characters & NPCs | full-character-detail toggle | `SignificanceManager.Enable=false` (DataModule instance; exactly what photo mode does) — re-asserted because mode exits set it back |
| Live entities | toggle + range multiplier ×1–×5 | 3 s walk over `Entities.GetComponents<LevelEntityComponent>` (pinned), boosts registered nine-cell ranges via public `SetForceNineCell(short)`; originals remembered per netId and restored on revert. Capped by the server AOI — the server must have synced the entity |
| Shadows | toggle + distance 50–800 m | URP asset `shadowDistance` via `RenderingSettings.Instance.GetCurrentURPAsset()` (the `ObserverPanel.SetShadowDistance` path); original captured and restored |

Unity's own LODGroup bias/max-level stays in Settings → Main → Performance (`LodSettingsFeature.cs`);
its Custom bias cap was raised 4 → 16 (2026-07-25) because scenery LODGroups still swapped visibly at 4.

**Load-time behaviour:** the heavy sections (Furniture & buildings, Landscape, and the vegetation
rebake) are **deferred until the world settles**. The gate is the game's own post-warmup signal —
**`LoaderManager.IsRun`** (public static bool, read through AuraMono): `XDTwonScene_ShaderWarmup` sets
it `false` at scene init and `true` only once `ShaderWarmupControllerExport.GetLoadPercent() >= 1f`,
which is exactly when the game itself allows furniture streaming. On top of that we wait 8 s after a
local player position appears (45 s hard fallback); an unreadable flag counts as "not ready". Scene
changes reset the timer, drop stale per-instance baselines, and **clear any pending vegetation
rebake** — a freshly loaded scene already built its instance blocks from the current `PC_LODBIAS`
(`TreeLoad` reads it in `OnEnable`), so rebaking there is both redundant and expensive (it re-creates
every material and re-triggers shader-variant compilation mid-load). Reverts are never deferred.

**Verbose logging** is a normal session-only flag in **Settings → Logging → "Game LOD"** (off by
default). Turning it on re-arms the diagnostics: the dedup set and the "already reported" latches are
cleared, so the read-only resolve probe (every class/method/field this feature touches) and the
first-walk lines are reproduced on demand rather than swallowed as duplicates.

**Diagnostics** (`Dump nearby LOD objects to log` button): scene + live `lodBias`/`maxLODLevel`/`PC_LODBIAS`
(with the mod's baseline/target) + `QualityLoader` child count, every `SceneLoaderRoot` layer's live
distances, the FARTHEST Unity `LODGroup`s within 250 m, a renderer cone (>40 m, ≤12° off view centre)
and a camera raycast. Reading it: object listed with a `LODGroup` ⇒ `QualitySettings.lodBias` owns it;
listed without ⇒ streamed geometry; **not listed at all while facing big scenery ⇒ BRG/InstanceBlock
(no `Renderer`, no collider) ⇒ `PC_LODBIAS` owns it**.

---

## Resource Gathering

### Foraging (Teleport Farm)

Classic **radar-driven teleport farm**:

1. Requires **Radar enabled** with at least one loot category selected.
2. Teleports player to radar markers for mushrooms, berries, stones, etc.
3. Clicks interact / collects resources (including meteors via F-key auto-interact when **Aura Farm is off** and meteor radar category is active).
4. Configurable:
   - Area load delay after teleport
   - Resource click duration
   - Teleport cooldown between targets
   - Auto-repair pause during farm
   - Patrol point list (saved JSON)
   - Loot priority weights (fiddlehead, mustard, burdock, etc.)

Status strings: `IDLE`, `TELEPORTING...`, `GATHERING...`, etc.

The Foraging page has its own "Stop when private town ends" switch, default on and forgotten on restart (not in config); turning it off leaves foraging running when the private town ends.

#### Stealth Foraging

Optional companion toggle in **Foraging → SETTINGS** (persisted, default off, `StealthForagingFeature.cs`).
It only does anything **while the farm is actually running** — configuring it on an idle farm changes nothing.
The row is **hidden while Walk to Nodes is on** (the two are mutually exclusive — each clears the
other), and carries a red **!** while it is on; Walk to Nodes carries one while it is *off*,
since the farm then teleports between nodes.

While engaged:

- **Noclip is force-enabled** so the player holds position under the terrain instead of falling out of
  it (the hover drives the game's own `PlayerMoveComponent` every frame). The runtime flag only —
  noclip is not persisted, and a noclip the user already had on is left alone on stop.
- **The client-side OOB rescue is suppressed** for the duration of the run (it borrows the
  `OutOfBoundsGuardFeature` hooks through `IsOutOfBoundsGuardRequested()`; the persisted
  *Disable OOB Teleport* toggle in Self → Main is never written). The scene detect box has a floor
  as well as a ceiling (e.g. Star Town `y >= 9`), so under-terrain hops would otherwise be rescued
  mid-collect.
- **Resource hops land below the node:** every non-contamination resource **−1.5 m**.
  Contamination splits by anchor class (`TryGetContaminatedAnchorClass`, SeaCleanQteFeature.cs):
  **hosted −3 m** (permanent, stuck to a coral on the ground) vs **point-anchored +4 m**
  (temporary, spawned at a sub-area point and floating in open water — diving under one of those
  is what pushed the player back to the surface). Unknown class falls back to the hosted dive.
  **With Stealth Foraging off, only a tree hop moves** (Rare Tree, Apple Tree, Mandarin Tree):
  beside the trunk (**1.1 m** Rare Tree, **0.25 m** Apple/Mandarin) and **0.3 m** above the pivot
  (Tree-trunk landing, below). Every other
  node lands on the pivot.
  Contamination used to take a +7 m lift on the node hop; that lift is only the cleansing-coral hop.
  **Area/zone arrivals dive too** (−1.5 m,
  `ApplyForagingAreaTeleportOffset`): the farm-location waypoints, the priority-area anchors and the
  startup routing hop. They used to keep their exact Y, which left the player standing in the open
  for the whole area-load + node-scan window — the most visible moment of a run. Streaming is
  position-driven, not Y-gated, so the lower arrival loads the same cells. The cleansing-coral hop
  still keeps its exact Y (it has to land on the coral to work).
- **Stopping surfaces first.** Every stop path — the Stop Foraging button, the auto-stop timer,
  Disable All, the friend-join stop, and the radar/aura guards — calls `SurfaceFromStealthForaging`
  **before** clearing `autoFarmActive`, warping back to the true `lastNodePosition`. Order is
  load-bearing: `StealthForagingActive` is gated on `autoFarmActive`, and the noclip restore rides
  the next frame, so gravity only returns once the player is already above ground.

The offset applies to the **teleport argument only**: `lastNodePosition` and every marker / cooldown /
dwell check keep the true node position, so radar matching and the collect confirmation are unchanged.
The +7 m sea-floor lift (`SeaCleanTeleportYOffset`) is only the cleansing-coral hop. It is not applied
by `ApplyForagingNodeTeleportOffset`.

#### Tree-trunk landing

With Stealth Foraging off, a **Rare Tree**, **Apple Tree** or **Mandarin Tree** hop does not land on
the entity pivot. That pivot sits inside the trunk, and landing on it leaves the player stuck in the
trunk collider. The teleport argument is moved out horizontally — **1.1 m** for Rare Tree
(`FarmWalkCollectStandoff`), **0.25 m** for the thinner Apple/Mandarin trunk (`FruitTreeTrunkStandoff`),
both inside the 1.5 m aura — and **0.3 m** above the pivot. Eight candidates fan
from the side the player is approaching; the first side that is clearly clearer of other scanned
gatherables wins, and a tie within 0.05 m stays on the approach side. 0.5 m is the radius, measured from the pivot, that
picks out the tree's own scan point; it is not the landing distance, so the 0.25 m fruit-tree landing
sitting inside it does not affect the score. Every other node keeps the pivot landing. `lastNodePosition`, marker matching, cooldown stamping, and the collect wait keep the
true tree position. Stealth Foraging does not use this offset; that hop still dives under the node.

#### Stealth Block

Two independent toggles in **Foraging → SETTINGS**, both persisted and default off.

**Hide from radar** (`StealthBlockFeature.cs`) mass-blocks the town so nobody can watch the run.
Blocking is *mutual* invisibility in this game — the server mirrors our block back to the target as
`BeBlockComponent`, so their client hides us too.

Like Stealth Foraging, the checkbox is a **setting, not the trigger**: blocking begins when
**Start Foraging** is pressed and every block it issued is released when the run ends — by the
button, the auto-stop timer, Disable All, or the friend-join stop. An idle farm blocks nobody.

It is a state machine, not a switch, and the farm **holds** until it reaches `Armed`:

| Phase | Meaning |
|---|---|
| `Arming` | walking the room roster, sending blocks, waiting for confirmation |
| `Armed` | no friend present **and** every stranger confirmed blocked — the farm may dive |
| `Blocked` | cannot arm: a friend is in town, the block list is full, or the game API did not resolve |

- **Confirmation is server state**, never "we sent the command": `BlockListProtocolManager.IsPlayerInBlockList(shortId)`.
- **Friends are excluded unconditionally.** Blocking a friend *deletes the friendship* server-side and
  unblocking does not restore it — the game's own dialog calls it "Delete and block". A friend in the
  room therefore holds the farm instead of being blocked. The friend test is fail-closed: if the game
  counts more friends in the room than the mod could identify, it assumes a friend is present.
- **Unblock on roster leave** (with a ~45 s grace period that absorbs town↔home bouncing), not on
  stream unspawn — the latter fires whenever anyone walks out of range and would storm the server.
  Keeping the list bounded matters: the town holds 12 (24 in Sea World) and the block list has a
  server cap (`ErrorCode.BlockMaxNum`).
- **The blocks we issued are persisted** (`stealthBlockOwnedShortIds`). That registry is the only
  record of which entries are ours vs the user's own manual blocks, so a crash mid-run can still be
  cleaned up: at the next world entry the registry is pruned against the live block list, and turning
  the toggle off releases everything still in it.

**Stop When Friend Joins** — independent of *Hide from radar*: it drives the same roster scan but
issues no block commands, so it works as a plain safety net with no blocking at all. When a friend
enters the town the player is teleported back up to the true node position (`lastNodePosition`) and
*then* the farm stops — that order matters, because the noclip restore rides the next frame, so
gravity returns only after the player is already above ground. Edge-triggered: it fires once per
friend arrival, not on every roster pass.

#### Show Blocked On Map

**Features → Main**, next to *Player Avatars (all)* / *Player Names (all)* — same "who can I see"
group, and useful on its own rather than only alongside Stealth Block.

`MapRevealBlockedFeature.cs` puts blocked players' dots back on the big map
and the minimap, so mass-blocking does not blind the map. Two Mono `NativeDetour`s, both opt-in:
`BlockingSystem.GetBlockStateByNetId` → `BlockState.none` (covers the minimap entirely and the big map
on open/add/filter refresh) and `MapSpotWidget.SetBlocked` → forced `false` (covers a block landing
while the big map is already open). Side effect: blocked players render in the world again at their
next stream-in — which does **not** make us visible to them. Not covered: floating name/head bubbles,
which filter through a different path (`IsPlayerInBlockList`), so the dot returns but the nameplate
does not.

### Aura Farm

Server-command style farming **without teleporting** to each node:

- Resolves game types at runtime via reflection (`ResourceProtocolManager`, `InteractSystem`, `EntityHelper`, `Entities`, etc.). Details: [TYPE_RESOLUTION.md](./TYPE_RESOLUTION.md).
- Primary target discovery: **AxeChecker** (`HandholdCylinderChecker.PhysicalSelect`) → level-object shapes with `ownerNetId`.
- Sends protocol commands in range:
  - **Bushes** — `SendPickBushCommand`
  - **Trees** — `SendAttackTreeCommand`
  - **Stones** — `SendHitStoneCommand`
  - **Dog poop** — while the aura runs, `PetPoopFeature.cs` picks up droppings within 2 m
    (`ThrowableProtocolManager.Pickup`); details under Pet Care → Dog poop pickup.
- Throttled scan (80 ms tick, 20 ms per-owner cooldown); merged target cap (32).
- Toggle independent of teleport foraging; both can conflict — UI warns when radar/foraging preconditions fail.
- **Foraging + Aura Farm node-hop wait:** when START FORAGING teleports to a radar node with Aura Farm on,
  the hop to the next node waits for **confirmation of the collect** instead of a fixed 3 s dwell
  (long teleports need world-streaming time before the aura can even see the target).
  - **Fast path (`CollectColdEvent`):** the game dispatches
    `ScriptsRefactory.DataAndProtocol.Events.CollectColdEvent` per resource; multi-charge bushes
    (3 charges on a ~2.5 s server timer) emit decrementing `availableNum` while being drained and
    ONE final event with a real `endUnixTimeMs` when they flip to cooldown — that final event is
    the collect confirmation. The node's bush is bound by the charge-decrement pattern (captured
    aura owner ids are often aggregate level-object ids that never appear in events). On confirm
    the real cooldown is stamped into the radar (`ApplyLiveResourceCooldownByPosition`) so the
    ESP marker flips on the next 2 s rescan; the hop follows 0.25 s later. No aura-quiet gating —
    the aura re-spams every in-radius bush continuously, so quiet never happens in berry fields.
    `CollectObjectShowEvent(show=false)` covers despawn-style gathers.
  - **Authoritative live layer:** the map feature's mono collectable scan (position + `inCold` +
    `coldEndTime`) runs every ~2 s while the radar or foraging is active and is synced into the
    radar's local cooldown dicts (`SyncLiveResourceColdStates`) — markers/ESP show REAL server
    cooldowns shortly after radar enable, already-cold nodes are skipped before teleporting, and
    after a long teleport the wait resolves the node's true state as soon as its entity streams
    in (cold → immediate skip; warm → event flow; not streamed yet → keep waiting).
  - **Radar fallback:** node's marker flips to `[CD]` or is hidden by the cooldown stamp after the
    aura actually sent a command, with the aura idle ≥1.25 s (covers meteors and captures that
    never happened). Managed entity probing (`inCold`/`coldEndTime` reflection) is registered but
    dead on this build — XDT* entity resolution is Mono-only.
  - Bounded by the **Collect Wait Max** slider (4–30 s, default 12, `auraCollectWaitTimeout`);
    priority-anchor dwells keep the old fixed delay.

#### Meteorites (starfall rocks)

When live meteor props (`p_rock_meteorite*`) are near the player, Aura Farm treats matching AxeChecker targets as meteorites:

1. Scans scene for meteor GameObject positions (~1 s interval, 3 m match radius).
2. **Auto-equips axe** (hand tool id **1**) before mining.
3. Resolves **logic parent** `netId` from the view `ownerNetId` (`CollectableMeteoriteViewComponent` → `CollectableMeteoriteLogic` / `MeteoriteLogic`). `HitStone` must target the **parent**, not the view entity.
4. Sends `SendHitStoneCommand(parentNetId)` — same server path as `PlayerAxeAttackStoneAction`, not bush pick or F-key interact.
5. Refreshes target list and invalidates stale caches when moving between meteors (no toggle restart needed).

**Interaction with teleport foraging:** While Aura Farm is enabled, **meteor auto-interact** (F + UI click during START FORAGING) is disabled — meteors are handled only via Aura Farm API. Enabling Aura Farm also stops any in-progress meteor interact sequence.

**Requirements:** Player within axe range of the meteor; `ResourceProtocolManager.SendHitStoneCommand` (managed or Mono) must resolve. Debug: set `MasterLogAuraFarm = true` in `HeartopiaComplete.cs` and rebuild.

### Chop & Mine

Tree/stone **patrol automation**:

- Records patrol points with position **and** facing rotation.
- Walks route, chops trees / mines stones via game interaction pipeline.
- Separate saved patrol file: `tree_farm_patrol_points.json` (via unified config).
- Can integrate auto-repair pause like foraging.

### Fishing (`AutoFishingFarm`)

**This is the active fishing system on `main`.** (The legacy `AutoFishLogic` / `AutoFishFarm` input-simulation orphans were deleted.)

Behavior:

1. Ensures the fishing rod is equipped while enabled. Stopping leaves the rod in hand. Player-tool restore is only `FarmToolBroker.Release` when the combined-farm coordinator stops and no farm is still enabled.
2. Scans for fish shadows within detect range (15–200 m, default 60 m).
3. Resolves targets via server/netId-aware game APIs on `HeartopiaComplete`.
4. Casts, waits for bite, handles hook and **reel minigame** via `TrySetFishingPressed` (not legacy Input patches).
5. Tension-aware reel: emergency release below 0.15, resume pull above 0.35.
6. State machine with grace timers for stale states, post-catch recast, lost bait recovery.
7. **Instant Catch** (optional): spoof buoy `successLength` via AuraMono Reliable `SendCommand` — no avatar teleport. See [TYPE_RESOLUTION.md](./TYPE_RESOLUTION.md) § 2b.

**Bait / Fish Attractor throws** (Use Bait / Use Attractor hotkeys and Auto Bait — all through
`TryThrowFishBaitItemFromBag`, `HeartopiaComplete.AutoEatRepair.cs`):

- **Landing spot = the game's own.** Every throw first asks `FishHelper.CanThrowAutoBait(out Vector3)`
  over AuraMono — the call the game's bag handlers (`BackpackCmdThrowBait` / `BackpackFishingLureBall`)
  make before casting. It walks the self entity's forward from `FishGearMinLength` and returns the first
  point on the **water surface** in a legal fishing area, in line of sight and clear of the keep-away
  cylinder (measured: 3.6 m ahead, 0.99 m below the feet on a river bank). "No water ahead" stops the
  throw on both paths — the item is kept, the game shows its own tip, the hotkey toasts
  *No water ahead to throw at* and Auto Bait backs off.
- **Skip Bait Animation** ON → direct `CmdScatterBait` / `CmdUseFishTrapDevice` at that target: no clip,
  no `PlayerState.Free` gate, fires mid-fishing. It used to send `playerPos + forward*4` at the
  player's height, which hung the item in the air from a bank and landed it on the shore when the
  water was further than 4 m.
- **Trim Bait Throw Animation** (default **on**; greyed while Skip Bait Animation is on) — the game's
  own item function (103 / 108) with the animation cut, `buddy/BaitThrowAnimationTrimFeature.cs`.
  Attractor: `ThrowBall()` at `_state == Start`, `_lureBallComponent.StartShoot(target, 0.01f)` once,
  `EndCasting()` at `_state == SendCommand` (~0.09 s instead of ~2 s). Bait: `ActionClipBait` sends from
  `OnBehaveFinish`, which `OnDestroy` runs once `_tPhase == Action`, so a single `EndCasting()` is the
  send (one frame). Only runs in a 3 s window opened by the mod's own throw; gated on the action
  context being `PlayerFishingLureBallParaBase` / `PlayerBaitParaBase`. The item function's own gates
  (Free state, not on a moving platform) still apply — when they refuse, no clip appears and the
  window expires with a log line.

UI displays user-friendly status:

- Scanning for fish, Waiting for bite, Fish hooked, Reeling, Catch secured, Fish escaped, etc.

Optional hotkeys: toggle auto fish.

**Don't Wait for Regrowth** (Foraging settings, off by default): a mushroom spot picked during the
run is not targeted again for 20 minutes. Mushrooms regrow as new entities 90–120 s after a pick, so
a field never empties and Auto Farm would otherwise stay in it for the whole run; with the option
on the scan runs dry once every spot is picked and the farm relocates to the next area, the way it
already does for truffles (whose regrowth takes hours).

### Gather Locations (`GatherLocationsFeature`)

**Menu:** Resource Gathering → **Locations** sub-tab (`HeartopiaComplete.UguiLocationsContent.cs`).

Replaces the old **Fishing Locations** route that lived on the Fishing tab. The Fishing sub-tab no
longer exposes start/stop, category lists, or custom-spot save controls — only the fish farm itself.

**What it does**

- Builds one flattened route from every **enabled** category, in list order. Categories can be
  created, renamed, deleted, reordered (↑/↓), and toggled on/off for the route. Spot order within a
  category is editable the same way. Reorder controls are **hidden while the route is running**.
- **Start at nearest spot** (toggle, default on): Start opens at the nearest flattened spot to the
  player; off starts at index 0 (first spot of the first enabled category).
- The Gather Locations page has its own "Stop when private town ends" switch, default on and forgotten on restart (not in config); turning it off leaves Gather Locations running when the private town ends.
- **Start Locations** does not flip Fish / Insect / Bird on — those farms must already be enabled.
  At each stop the already-running farms work the area; when every **currently scanning** farm
  (Combined Farm skips suspended slices) has gone through an empty scan for **Empty wait** seconds
  (slider, 0–120 s, default 10; 0 hops on the first empty tick), the route hops to the next spot.
  **Arrive settle** (slider, 0–10 s, default 3) pauses empty counting right after arrival so farms
  can spin up. **Arrive distance** (slider, 0–8 m, default 2.5, step 0.1) is the flat distance at
  which the route stops the walker and counts the spot reached. The walker itself stops around
  1.1 m, inside the 1.5 m gather aura; 2.5 m cuts the walk off before that. 0 leaves the finish to
  the walker. **Accept walk end** (slider, 1.5–12 m, default 6) is how far a walk the walker
  already ended may still count. It does not pull the character closer. The floor is 1.5 m so a
  normal 1.1 m finish is still accepted. Insects have no busy flag — a hop is held by a fishing
  session, pending bird confirms, or fresh in-range Fish or Bird targets.
- **Walk to Nodes** travel is unchanged from the old fishing route: hops are walked (and driven via
  Foraging vehicle settings) when the walker is available; Combined Farm allows hops on whichever
  enabled Fish/Insect/Bird slice owns the tool. Unreachable spots are skipped; teleport is fallback
  when walking is unavailable. While walking between spots, an enabled Fish or Bird farm pauses that
  hop in place until its in-range targets are gone.
- Status line shows category/spot index, empty-range timer, and travel state (`RouteTravelHelper`).
- Each spot row has a **Go** button: one walk/teleport to that spot (`RouteTravelHelper.GoOnce`)
  without starting the route cycle. An active route pauses its hop loop until Go finishes.

**Default data / migration**

- Fresh installs get a built-in **Fishing** category with the measured world fishing spots.
- Legacy configs migrate into **Fishing** plus **Custom Fishing** (user spots that were separate).
  After that migrate flag is set, deleting every category stays empty across reloads.

**Export / import**

- **Export Selected** writes every category currently enabled on the route to the clipboard **and**
  `%LocalLow%\Bugtopia\location-categories-export.json` (warns if only one channel succeeds).
- **Import** prefers a valid versioned JSON payload on the clipboard; otherwise it reads that file.
  Categories merge by id (replace or add). **Save Current Location** adds a spot to the selected
  category.

**Note:** Startup log explicitly states `AutoFish subsystem disabled` — refers to the **old** `AutoFishLogic` pipeline, not `AutoFishingFarm`.

### Insects (`InsectNetFarm`)

- Auto equips the insect net while enabled. Stopping leaves the net in hand. Player-tool restore is only `FarmToolBroker.Release` when the combined-farm coordinator stops and no farm is still enabled.
- Scans catchable insects in range (slider 1–200 m, default 12). The catch list is loaded insects inside that radius, not the net highlight sphere.
- Batch catch (default 3 per tick).
- **Extend catch range** (default off) — `CatchingInsectCommand.Positions` is the point 3 m in front of the body, at body height, for every insect in the batch. Target selection still uses the real positions and the scan-range slider. Measured 2026-11-17: with the toggle on, the server confirms the catch (`NetCaughtInsectEvent`) at any real distance of the insect. The distance check follows that client vector. `ServerInsectComponent` still only replicates species id and stay-point id; `InsectFly` / `InsectMove` do not publish a position.
- Cooldown between catch attempts (default 1.5 s).
- **Ignore insect alert** — when on, calls `InsectAIClientService.SetInsectIgnoreAlert(true)` so insects do not progress alert stages into escape. Local client flag only.
- **Insect magnet** (default off) — active only while Auto Insect Farm is on. Mono `NativeDetour` on `InsectProtocolManager` spawn/move publishers rewrites the client-chosen `Vector3` to a point 3 m in front of the player, at body height (same placement as Bird Vacuum), and clears the habitat point id. The insect view otherwise ignores that vector and snaps onto the level object (`InsectComponent.GetTargetPos`). A non-empty radar insect filter rewrites only those species (`InsectStaticId`); an empty filter rewrites every insect. The same loaded-insect scan the farm uses (`GetComponents<InsectComponent>`) calls `InsectFly` once for each allowed insect farther than 12 m (not Scan Range — a large scan left map markers unpulled), with the habitat point cleared. Fish shadows are unaffected. `BirdFly` (no position) is not hooked.

### Birds (`BirdNetFarm`)

- Auto equips the bird scanner while enabled. Stopping leaves the scanner in hand. Multi-catch support (1–10, default 1).
- Capture modes: **Safe Capture** vs **Spam Capture**. Spam Capture photographs birds in Fly; Safe Capture waits until Fly ends. The scanner-lock path already sends Fly birds with no state gate.
- Perfect photo / auto-scare options.
- **Ignore bird alert** — when on, calls `BirdAIClientService.SetBirdIgnoreAlert(true)` so proximity/sound/photo/dog alert no longer frightens birds into escape. Local client flag only.
- Safety stop after 90 s continuous run; 60 s re-enable cooldown.
- Stationary throttling reduces multi-catch when player barely moves.
- Pending server ACK tracking for burst catches.
- Client-local birds (pendant long-tailed tit and any other netId `>= 4000000000`) are photographed with command `BirdNetId = 0` and the real static id. The farm still tracks the entity netId for cooldown and the capture count. A stand netId still forces command `BirdNetId = 0`, matching manual `SavePhotoData`.
- Species id for the farm, Combined Farm census, and radar is `BirdComponent._componentData.staticId`, then the entity walk, then `LevelEntity` res id. DOTS GameObject names (`p_bird_bird502_dots_t`) are mesh labels and can belong to a different species (`staticId` 61501, table prefab `p_bird_bird501`).
- Photo send, radar, and Combined Farm census skip a bird whose entity is dead or whose `BirdComponent._levelEntityComponent` is null after despawn. The leftover entity can still carry `LevelEntityComponent`, a scannable, and a bird `staticId`. Pendant birds stay photographable while that field is bound. A species-only census would otherwise keep Combined Farm on Birds.
- `TakingBirdPhotoResultEvent` with `BirdErrorCode.BirdNotExist` (1) blacklists the attempted netId for 60 s, including in Spam Capture. The 12 h MaxPhoto exhaust TTL is not used for this reject.
- Optional crash trace logging to file when verbose flags enabled in source.
- **Bird magnet** (default off) — active only while Auto Bird Farm is on. Same 3 m in-front placement as insects. Hooks `BirdProtocolManager.SpawnBird`, `BirdMove`, and `ReportBirdPosToServer` only (`BirdFly` has no `Vector3`). A non-empty radar bird filter rewrites only those species (`BirdId`); an empty filter rewrites every bird.
- **Bird Vacuum (Client Side)** — pulls `p_bird` objects to 3 m in front of the player at body height. When the radar bird species filter is non-empty, only prefabs whose item id is in that set are moved (same rule as the radar: an empty filter moves every bird). Flag only (no save). Hotkey still toggles it. DISABLE ALL on Features → Main clears it.

---

## Features Tab

### Main

| Feature | Description |
|---------|-------------|
| Hide UI + Player | Client-side visibility hiding |
| Fast Bubble Gen | Spawns activity bubbles at the player on a custom rate while inside an allowed ActivityEvent (Fish Tide, Glowworm Party, Bird Watching Party, Pollutant Cleanup). Leaving the event turns the toggle off so the next join does not resume generation. |
| Stop Bubble Gen If Others In Event | Default **on**. While Fast Bubble Gen is on, sends stay held until `ActivityEventInfo.ParticipantPlayers` is exact (`CurNum` matches, self present). Any other participant — already in the event on join, or joining later — turns Fast Bubble Gen off, unless **Keep Active If Starred Friends Only** is also on and every other participant is a starred friend. |
| Keep Active If Starred Friends Only | Default **off**. Applies only while **Stop Bubble Gen If Others In Event** is on. Starred friends (`FriendComponent.IsStarred`) among the other participants do not count as others; any participant who is not a starred friend still turns Fast Bubble Gen off. If the starred-friend list or a participant ShortId cannot be read exactly, sends stay held and Fast Bubble Gen stays on. If Stop is off, this option does nothing and generation continues with any other participant. |
| Player Avatars (all) | Real avatar photos on map player markers + the in-world pointer for every player, not just friends (default **off**; opt-in detours — see [RADAR_GAME_MAP.md](RADAR_GAME_MAP.md)) |
| Player Names (all) | Real names for non-friends instead of the Title the game shows strangers — over-head nameplate, map label, chat (default **off**; opt-in detours, no force-friend) |
| Custom Camera FOV | Overrides main camera FOV while enabled |
| FPS bypass | Raises target FPS cap |
| Bypass UI | Skips certain UI blocking |
| Auto click start / close announcement | Login flow helpers |
| Join public / friend / my town | Room join automation |
| Inspect player / move | Debug-style player inspection |
| Hide ID / custom display ID | Social name display tweaks |
| Block game UI when menu open | Input focus helper |
| Stranger Chat Bypass | Full text for strangers' nearby chat (log + head bubbles) — detour on the game's friend-visibility check; toggling off restores vanilla filtering for the next message |
| Stranger chat logging | Optional (master log flag off by default) |

### Food & Repair

**Auto Repair**

- Opens bag UI programmatically, finds repair kit (standard or crafty), clicks Use, closes bag.
- Trigger modes: manual hotkey, toast notification, **durability percentage threshold** (default 10%).
- Equipped-tool wear follows `DataUpdated<ToolComponent>` for the id selected by `DataUpdated<TakenToolComponent>` (cleared by `DataRemoved<TakenToolComponent>`). One `TryGetCurrentToolDurability` seeds the world, and another runs only when a newly equipped id has no stored cap. The timed read and the empty `HandHoldUpdatedEvent` flag remain while those hooks are not installed.
- **Never throws while the player's own kit is still standing** (since 2026-11-03). The server caps how
  many repair-kit devices one player may have placed at once: another throw answers the CanPut check
  with "no" and the game pops **"Unable to place more! Clear existing Repair Kits and place new
  ones?"** (localization id 81). A thrown kit keeps counting at the server even after its aura buff
  ends — the buff ends the moment the player steps out of the 5 m circle, the device stays. Auto
  Repair now probes for a placed restorer entity owned by the local player
  (`Entities.GetComponents<ToolRestorerComponent>`, owner filter) before every trigger and before
  every throw inside the machine, and skips instead of throwing against the cap — covering kits the
  player placed by hand too. The Repair Status row shows `Ready · own kit standing` while that skip
  is in effect, and the log gets one throttled `[AutoRepair] … skipped: own repair kit still placed (device=… kitStaticId=…)`
  line per half-minute.
- **Limits of that skip.** The probe only sees `ToolRestorerComponent` instances the client has streamed in. A kit left in another region is invisible, so one "Unable to place more!" dialog can still show on the trigger that follows the 30 s latch re-arm; later triggers skip once the device is in view. The mod does not press the dialog's clear-and-replace confirm. Nothing listens for despawn — the next trigger or USE probe is what notices the device is gone. If the scan cannot run (class missing, pinning off, exception, or every returned component unreadable), one `[AutoRepair] own-kit probe unavailable (<kind>): …` line is logged on that transition and throws are allowed, which is the behavior from before the skip existed. The sea-cleaner contamination retry (`FarmWalkFeature.TryRetryContaminationRepairThrow`) uses the same probe: a standing own kit is not one of the four failed throws, and the farm throws again once the device is gone.
- Optional teleport backward before repair (configurable distance).
- **The primary path is the trimmed game throw** (since 2026-08-06). Configs written before that
  are migrated once on load (`repairThrowPathTrimMigrated`), otherwise the switch would be invisible
  to existing installs; a later manual change sticks.
- **Instant Direct Throw** (default **off**) — sends `PutRecoverToolCommand` straight through
  `ToolRestorerProtocolManager.NotifyThrowToolRestorer`, skipping the CanPut round-trip, the
  `PlayerState.Free` gate and the whole throw clip, so a kit can go down mid-fishing/mid-farm. The
  cost is placement: it has to pick the spot geometrically (see below). Turn it on when a repair
  must land without an idle window; leave it off to let the game resolve the spot.
- **Drop Repair Kit At Feet** (default off, only meaningful while the above is on) — places the kit
  at the player's own position, bypassing the offset sliders below entirely. Since the player is
  standing on the ground this is ground level by construction, so it is the mode to use on slopes,
  ledges, jetties and mid-jump; it also leaves the whole 5 m aura as margin.
- **Throw X (right) / Throw Y (up) / Throw Z (forward)** (±5 m each, 0.1 m steps; defaults
  0 / 0 / 3, i.e. the fixed "3 m straight ahead" this used to hard-code) — the direct throw's landing
  point as an XYZ offset in the **player's own frame**, Unity's local axes: X right, Y up,
  Z forward. Player-frame, not world — a tuned spot stays where you put it relative to the
  character however they turn. Applied at the player's height plus Y, then sunk by the game's 0.3 m
  `toolRestoreSinkHeight`. The three rows sit **directly under the *Instant Direct Throw* / *Drop
  Repair Kit At Feet* pair** and are **hidden**, not greyed, unless the first is on **and** the
  second is off — the only state that reads them. Hiding collapses the block, so every row below
  it (both Auto Eat toggles, the three int sliders, both dropdowns and the food picker) is placed
  by the relayout at `constant + 84` rather than at its build-time constant. The bound is the
  repair aura radius (`TableBuffConfig.range` = 5 for the tool-restore buffs 701–706, the same field
  `ToolRestorerComponent` feeds into its sphere): beyond it the player standing where they threw is
  outside the aura and nothing is repaired. It is a **per-axis** bound, not a magnitude one — 5/5/5
  still reaches 8.7 m of slant range, so the sliders will happily throw a kit out of its own aura if
  asked. All three at zero resolves to the same spot as at-feet. There is still no ground raycast
  (see below), so any horizontal offset over a ledge, a slope, water or mid-jump hangs in the air at
  the player's height — that has not changed, it is now just adjustable.
- **Trim Repair Throw Animation** (default **on**; applies only while *Instant Direct Throw* is
  OFF, i.e. on the default path) — keeps the game's own throw, and therefore its own correct placement (`TryFindThrowPoint`
  raycasts the real ground **and** resolves `parentNetId`, so on a ship the device rides the ship),
  while cutting almost all of the ~2 s animation. Source: `buddy/RepairThrowAnimationTrimFeature.cs`.
  The send is driven *by* the animation — the clip's "throw" signal calls `ThrowSomething()`, and
  only then does the Shoot tick reach `NoticeThrowSomething` — so the wind-up cannot be cancelled,
  only short-circuited. Three cuts, all public API + private-field reads over AuraMono, no native
  detour: invoke `ThrowSomething()` as soon as `_state == Start`; re-invoke
  `StartShoot(pos, 0.01f)` so the cosmetic 0.65 s hop finishes on the next tick (the command sends
  `_arg.targetPos`, never the hop's end point); `EndCasting()` once `_state == SendCommand` to drop
  the remaining ~1.2 s + idle wait. Gated throughout on `actionGraph.actionContext` being the
  tool-restorer arg. The CanPut round-trip and the `PlayerState.Free` gate remain — they run before
  any animation exists, which is why the direct send stays the right choice mid-fishing.
- **The direct throw cannot ground-snap, and this is not fixable with Unity APIs.** `XDT.Physics` is
  a self-contained physics engine — its `XDRaycastHit` carries an `int xdCollider` resolved through
  `XDCollider.GetColliderFromIndex`, not a Unity `Collider` — so there are no Unity colliders in the
  scene and `Physics.Raycast`/`Linecast`/`RaycastAll` from the mod hit nothing at all (measured
  2026-08-06: every distance, straight down under a standing player, 40 m reach, mask `~(1<<2)`).
  Real ground queries would have to AuraMono-invoke `MonoGame.ScriptFramework.PhysicsExtension`,
  whose `out XDRaycastHit` overloads are struct-outs (stack corruption via raw `mono_runtime_invoke`)
  — leaving the bool-only `Raycast(Vector3,Vector3,float,int)` plus a bisection on `maxDistance`.
  Not built. **Note this also means the ESP ground-ring raycasts have always silently fallen back to
  their anchor position.**
- The **Repair Status** row appends the placement the last direct throw resolved to
  (`Ready · z 3m`, `Ready · x -1.5m + z 3m`, `Ready · at feet`, and `Ready · at player` when all
  three sliders sit at zero — only non-zero axes are listed), and every throw logs one
  `[AutoRepair] throw target` line with the resolved position, player position and facing. While a
  placed own kit is blocking throws, `Ready · own kit standing` replaces the placement tier.

**Auto Eat**

- Default food option: Bad Food (`food_badfood`; configurable type / custom name).
- **Custom Food picker** lists edible backpack stacks without opening the game bag. It uses the Bag/Warehouse `GetAllItem` scan (storage type 1), keeps one grid tile per dish, and saves that tile's sprite key into `autoEatCustomFoodName`. The grid is 6 columns and grows to its full height inside the Food & Repair page scroll. The saved sprite key is shown by its localized item name (`GetBackPackName` via the icon-index static id), including on the first open of the menu. Auto Eat still resolves a live stack from the backpack at eat time. Warehouse stacks are not listed.
- Among stacks that match the selected food, eats the lowest `TableEntity.rarity` first (`RewardUtility.GetQuality`). Ties go to the stack whose `Eatable.restore` value is lower at that stack's star (`restore[starRate == 0 ? 0 : starRate - 1]`), then to the earlier backpack slot. The star is the backpack item's `_starRate` field (`get_starRate` returns 0 while the pictorial hides food stars). A rarity that cannot be read is used only after every known rarity; a restore value that cannot be read is used only after known restores of the same rarity. The shared backpack list is not reordered.
- **"Normal Food"** (appended to the food dropdown, so saved option indices never shift): the "Any Food" candidate set (cooking/food descriptors only — raw `p_fruit_*` fruit and `p_dynamicbush_*` mushrooms never match, they are a separate category), then two pick-time filters. A dish whose cooking star is **confirmed 5★** (the per-netId `QualityComponent` star the picker already reads) is kept for the player; so are **time-limited event/season dishes**, identified from the game's own tags: `TableData.GetEntity(staticId).tags` → `EntityTagType` whose `typeName` ends in `Food`/`Sweets` or whose zh `_description` contains 食物/料理/甜点 (SummerSweets 221, HalloweenFood 222, ChinesenewyearFood 223, AnimalFood 226 and the festival-tag family; verified live 2026-11-02, 309 tagged dishes). Star unknown (read failure) and a failed tag read both **fail open** — the dish stays eatable rather than starving the character — with one FeatureLog line per skipped staticId (`Normal Food: keeping …`) and one failure log per session.
- **"Eat food set until 1/4"** (`autoEatSkipLastPortionEnabled`, default off, directly under "Eat Without Animation"): while on, a stack that already passed the food filter is skipped when `TableEatable.eatCount > 1` and the remaining eats are exactly 1. That is both `1/4` (eatCount 4) and `1/3` (eatCount 3). Single-bite food (`eatCount == 1`), a fresh multi-eat stack (no `UsedCountComponent`, so left == eatCount), and any stack with 2 or more eats left stay eligible. The skip is per netId inside `TryPickBestAutoEatFood`, so the same pass continues to the next matching stack, and `TryUseCachedFood` clears a cached stack that is on its last portion instead of eating it; it does not blacklist the dish. The count is `CookingSharedUtility.GetFoodEatCountData` on the boxed entity from `AnimalProtocolManager.GetNetworkEntity` — not `TryGetFoodDetailData`, and not the share-mode `ShareIndex`. A failed read leaves the stack eligible. If every match is on its last bite, the existing "No usable food" path runs.
- Eats until energy full or max attempts reached.
- Trigger: hotkey, toast, or energy % threshold (default 20%).

Both use hard-coded UI hierarchy paths under `GameApp/startup_root(Clone)/XDUIRoot/...` — **game updates can break these paths**.

Throttled background checks (`AutoEatTriggerCheckInterval`, `AutoRepairTriggerCheckInterval`) with slower intervals while farms active.

### Snow Sculpting

**Tab:** Hobby → **Snow Sculpting** (`UguiShellHobbySnowSubIndex`). Source: `buddy/SnowSculptureFeature.cs` (partial `HeartopiaComplete`); UI in `buddy/HeartopiaComplete.UguiFeaturesPuzzleSnowContent.cs`.

#### Auto Snow Sculpture

- Fixed report interval **1 s** (~vanilla 20 QTEs / 20 s). Start reject clears cached base, backs off, skips that netId until a confirmed start elsewhere; **4** consecutive rejects auto-disable (logged).
- **Self-starting, pure protocol (no interact / no `ExecuteHasTargetCommand`).** When no sculpture is active it resolves the snow base net id by, in order: (1) the cached base from a prior cycle this session, (2) the current interact target's level object → `ownerNetId` (when standing next to it), (3) a **50 m scan** of loaded entities — distance-filtered, then `EntityUtil.GetEntityResId` + `TableData.GetSnowbase(staticId)` to confirm it's a base, nearest wins. It then finds a snowball in the bag (`BackPackSystem.GetItemNetId(5100)`) and sends `PutSnowBall` + `StartSculpting`. A base needs exactly one snowball (`Idle→Prepared→Started`). Pure-protocol start does not open the panel or set the client `TargetNetId`, so the just-started base is treated as the active target **optimistically** and rounds begin; premature/redundant fills/starts are harmlessly rejected by the server. Base state is never read (avoids an unsafe struct-out component read). The old **Auto Click Icon** toggle (whose `ExecuteHasTargetCommand` spammed mono `icall.c` warnings) and the whole interact path were **removed**.
- **Pure API, no UI/panel interaction.** Per interval it resolves the active snow base (`SnowSculptureStatus.TargetNetId` via AuraMono / player status) and sends a perfect-round score with `SnowSculptureProtocolManager.ReportSculptingScore(baseNetId, score)` (AuraMono first, managed `ReportSculptingScore` / `SendCommand` fallback). The QTE panel's `OnPressDown` / `_lightButtons` path was **removed**.
- Round counter resets when the target base changes. After the **QTE successes** round target (slider below; hard-capped by `SnowSculptureMaxRound` 20) it finalizes: `StopSculpting(baseNetId)` (`StopSnowSculptingNetworkCommand`) so the server computes the sculpture from the accumulated score, then `GatherSnowSculpture(baseNetId)` (`SnowSculptingTakeNetworkCommand`) to take it. **Gather timing is event-driven**: on first enable the mod registers a per-netId EventHook for `S2C_SnowSculptingFinishEvent` (dispatched by `SnowSculptureProtocolManager.UpdateSnowSculpture` when the server's `SnowSculptingFinishComponent` syncs, payload = `SnowSculptingFinishedKind` int32) and gathers within one ~50 ms poll of the event (`SnowApiFinalizeEventPollSeconds`), with a **4 s** missed-event ceiling (`SnowApiFinalizeTimeoutSeconds`); while the hook isn't installed the legacy blind **2 s** wait (`SnowApiFinalizeDelaySeconds`) applies unchanged. The handler only records events matching the active target (a neighbour's finish can't mask ours), and a finish event arriving mid-rounds (server-side early cap) skips the remaining reports straight to finalize. After the take the cycle toasts and continues on the next sculpture (the toggle stays on; it only self-disables when the bag runs out of snowballs). Both calls are AuraMono-first with managed fallback and are fire-and-forget. The on-screen `SnowSculpturePanel` is **not** closed by the mod (no UI interaction); it dismisses on its own timer.
- **Start confirmation** (fixes the "Expired. Please place again" void cycles): the optimistic fill+start is verified before any reports are spent — per-netId `S2C_SnowSculptingStartEvent` (base synced to Started) confirms; a `S2C_StartSculptingResultEvent` with `isSucceed=false` (the direct ack of our start — e.g. the placed ball expired in `Prepared`) resets to the resolve path, whose fresh `PutSnowBall` replaces the expired fill (recovery = one 0.5 s backoff instead of 20 dead reports + the finalize ceiling). Silent 1.5 s timeout (`SnowStartConfirmTimeoutSeconds`) proceeds optimistically (missed-event escape hatch); 8 explicit rejections in a row (`SnowStartMaxConsecFails`) self-disable. Status/panel-resolved targets skip the gate (session already live). Hook-not-installed runs keep the legacy optimistic behavior.
- Status box: round progress `n/20` + cumulative count, last API status line, and `Balls used: X / limit` (or `(no limit)`).
- **Pacing sliders** (persisted, 0.05 s snap): **Start delay** (`snowStartDelaySeconds`, 0–1 s, default **0.3** — fill+start → first report pause) and **Next-cycle delay** (`snowNextCycleDelaySeconds`, 0–1.5 s, default **0.5** — gather → next fill pause). The reliable channel is ordered, so 0 is safe — premature sends are rejected harmlessly and retried.
- **QTE successes slider** (`snowQteSuccessCount`, whole 0–20, default **20**, persisted): how many perfect reports (rating id 2, `singleScore` 100) are sent per sculpture before `StopSculpting`; **0** = confirmed start → immediate stop (zero-score outcome). Table facts (`SnowParameter`): the legit session is **20 QTEs** (waves `1+2+2+15`, `totalTime` 20 s), so the default 20 = max score = the original behavior; lower values trade quality for variety (rating id 1 = miss/0; `SnowSculptingServer` value 0.2 suggests <4 perfects ⇒ Fail kind).
- **Snowballs in bag** counter — `BackPackSystem.GetUsableItemCount(5100, inSelfField:false)` via AuraMono, 1 s read throttle (refresh forced right after each gather and after the warehouse move); shows `?` pre-login (gated by `AuraMonoStaticFieldReadsAllowed`).
- **Snowball limit** field (persisted, default **0 = all**): auto-disables with a toast after N gathered sculptures (1 ball each); the used counter resets on every enable.

#### Auto collect snowballs

- Toggle **Auto collect snowballs** on the same tab, **persisted** (`autoSnowCollectEnabled`) and **independent** of Auto Snow Sculpture — the collector runs with the sculptor off, and the sculptor runs with the collector off.
- **Sends follow `DataUpdated<SnowMachineComponentData>`** (by-netId; the uint is the ECS writer's `entityData.entityId.value`, which matched the machine netId in the in-world proof). Owner, table row and radius are still read from the view, because the event does not carry them. One seed scan covers machines already present. The 2 s scan remains only while that hook is not installed. Entering the player's own yard (`RefreshInHomelandEvent` when `inHomeland` becomes true) scans machines whose live state or ball count differs from the stored snapshot, and repeats while an owned machine is still outside the radius. Leaving the yard stops that repeat. A collector enabled outside the yard still gathers after the walk home. See [GAME_EVENTS.md](GAME_EVENTS.md) per-component section.
- **State-read gated, never optimistic.** Each scan reads every own snow machine's ECS view data first and only then sends; a machine whose `_data` cannot be read gets nothing. Scan of `SnowMachineComponent` views (`TryAuraMonoGetComponentObjects`, pinned `List<uint>` + `FreeAuraMonoPins` in `finally`) → filter: netId < 4 000 000 000 (local-predicted views have an empty `_data`/`_furnitureBase`) → `_furnitureBase` → `get_OwnerId` == self → `TableData.GetSnowmachine(staticId) != null` (**the table row is the filter** — staticId is never hard-coded) → within the radius → nearest first, max **8** machines per scan.
- **State read:** the boxed `_data` (`SnowMachineComponentData { state, ballCount, capacity, startTimestamp, duration }`, `state`: 0 Closed / 1 Making / 2 Idle) via `AuraMonoPinNew` + `mono_class_get_field_from_name` / `mono_field_get_offset` and `Marshal.ReadInt32` with the 2-pointer box header subtracted. `DataCenter.TryGetComponentData<T>` (a 28-byte struct out-param slot) is never used.
- **What it sends** (AuraMono `TryAuraInvoke` on `SnowSculptureProtocolManager` statics, machine netId as the only argument — the same calls the in-game machine UI makes): `GatherSnowBall(netId)` whenever `ballCount > 0`, in **any** state (live: a harvested machine stays `Making` with `ballCount` 0 → the next ball is another harvest, never a restart); `OnSnowMachine(netId)` only when `state == Closed && ballCount == 0`. **Nothing** is sent on `Making`/`Idle` with `ballCount == 0` (a machine that is producing is left alone), and `OffSnowMachine` is neither resolved nor sent. A send happens once per observed transition (first sight of a machine counts); the same `ballCount` and the same Closed+empty state are not sent again on the 1.5 s cooldown. Leaving build mode (`LocalPlayerBuildModeChangeEvent` with `enterOrExit` false) forgets that memory so the next scan can send again; the game tip is not suppressed. The mod has no proximity check of its own beyond `snowMachineScanRadius`; the live harvest at 2.28 m was **inside** the vanilla 10 m interact-icon radius, so it does not show whether the server accepts the command from farther out (the plan's open item, §9.3). No animation, no panel.
- **No bag cap.** The collector keeps harvesting and restarting closed machines however many snowballs are already in the bag. Confirmation is the machine, not the bag: on a gather the mod remembers that machine's `ballCount`; a later scan showing a lower `ballCount` adds the difference to the collected counter. An unchanged count does not drop that entry and does not send again. No bag-count delta, no result-callback detour (`OnSnowMachineResult` / `GatherSnowBallResult` only receive an `ErrorCode`, never a netId).
- **No send cooldown.** `SnowAutoCollectSendCooldownSeconds` (1.5 s) does not gate a send. It only releases an unconfirmed gather snapshot for a machine that has left the filtered set, and those cooldown entries are pruned with it (so a machine the player walked away from cannot hold a stale snapshot). The per-netId seen map is pruned the same way. Scan interval is the user slider (1–10 s, default **2**), scan radius is the user slider (10–60 m whole metres, default **30**; the live-verified gather worked at 2.28 m, the server-side interact ceiling is not confirmed past 10 m — see the plan's open item). Both are persisted and clamped on load.
- **Live status line** `Snow machines: kept | bag current | collected this run` plus the internal status (`no machine in 30m (views=… local=… other=… table=… far=… unreadable=… first=…)`, `scan kept=… confirmed=… gather=… start=… wait=… fail=… pending=… (views=… firstFail=…)`, `no player position`, …). A `get_OwnerId` that fails to read reports `owner getter …` (counted as unreadable), while an unowned machine reports `owner 0 (unowned)` and a foreign owner reports `not owner` — a broken getter cannot look like an empty owner filter. The collected counter resets when the toggle is re-enabled; a world-epoch change clears the per-machine maps. On the tab the collector block (toggle, status, scan interval, scan radius) sits above **Auto Snow Sculpture**; the sculpture controls (bag count, snowball limit, delays, QTE, status box) start directly under that toggle.
- **Interaction with Auto Snow Sculpture:** its "no snowballs in bag" **self-disable becomes a backoff** while the collector is on — the sculptor's next attempt moves to `max(SnowApiRetryBackoffSeconds, scan interval + 0.5 s)` instead of the sculptor switching itself off; the **Snowball limit** self-disable is unchanged. The sculptor sculpts whenever the bag has a snowball, and the collector keeps refilling it.
- **Out of scope:** warehouse → bag transfer (the **Move snowballs to backpack** button already does it; live behavior is that a harvest lands in the **bag**, not the warehouse). Auto-collect also does not persist or imply `autoSnowEnabled`.

#### Auto Click Icon

- Configurable interval (default 50 ms).
- Replaces UI clicks on the tracking interact icon with the game interact pipeline:
  1. Collect interact targets (`InteractSystem` via AuraMono + static helper).
  2. `ConfirmExecuteHasTargetCommand` for snow commands **15** (start sculpt) and **14** (put snowball) — skip if confirm dialog required. Gather (**16**) is intentionally excluded: Auto Snow owns the take (StopSculpting → GatherSnowSculpture via protocol), so running it here would be a redundant gather (and an extra mono `icall.c` burst).
  3. `PlayerInteraction.ExecuteHasTargetCommand(levelObjectId, commandId)` (managed + AuraMono).
- Skips while the snow sculpture QTE panel is already open.
- Decompiled reference: `InteractTrackCellModel.TriggerOnClickByView` → same `ExecuteHasTargetCommand` call.

#### Move snowballs to backpack

- Button **Move snowballs to backpack** on the same tab.
- Scans **warehouse only** (`EStorageType` **2**), filters stacks with **`staticId == 5100`** (Snowball). Locked stacks are skipped.
- Sends `BackpackProtocolManager.MoveBatchBackpackItems` → bag (`targetStorageType` **1**), chunked at 256 stacks per batch (same as Bag/Warehouse transfer). See [BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md).

#### Debug

- `MasterLogSnowSculpture` in `SnowSculptureFeature.cs` (default **false**) — `[SnowSculpture]` lines in `bugtopia.log`.
- `MasterLogSnowAutoCollect` in `SnowSculptureFeature.cs` (default **false**, Settings → Logging row **Snow Auto Collect**) — `[SnowAutoCollect]` lines: the resolved handle list once the world-ready gate resolves (plus a one-time `resolve incomplete` line naming the missing handles), one line per accepted send (`GatherSnowBall sent netId=…`), each rejected send, and the per-scan status line. The gate itself logs `[WorldReady] snowball-autocollect …` when a resolve attempt fails or sleeps until the next world load.

### Sand Sculpting

**Tab:** Hobby → **Sand Sculpture** (`UguiShellHobbySandSubIndex`). Source: `buddy/SandSculptureFeature.cs` (partial `HeartopiaComplete`); UI in `buddy/HeartopiaComplete.UguiSandSculptureContent.cs`.

#### Auto Sand Sculpture

- **Pure protocol, AuraMono-only** (the vanilla swing QTE is fully client-simulated in `SandSwingTrackCellModel` and only reports totals). FSM per cycle:
  1. **FindBase** — scan streamed `SandSculpturesComponent` views (`TryAuraMonoGetComponentObjects`), nearest base within **60 m**; reads `_componentData { baseStaticId, roughStaticId }` from the boxed struct via field offsets. If none is found and **Auto-place base** is on, goes to **PlaceBase** (below) instead of just re-scanning.
  2. **StartSculpt** — rounds = `TableData.GetSandrough(roughStaticId).interval.Length`; quality gate `FeatureOpenSystem.IsFeatureOpen(SandSculptingQuality=300041)`; sends `StartMakingSandSculpture` only. **`CanStartSandSculpture` (PreStart) is never sent** — its `PreStartSandSculptureEvent(Ok)` reply makes the vanilla client *join* the sculpt mode (`GameSandMode` → `TrackModule` opens the swing-QTE track) and the player FSM sends a duplicate Start → in-game "Error" tip + a stuck QTE track. The server accepts Start+Finish without the handshake, so the whole PreStart path (and its `TrackModule.EndSand` cleanup) was removed.
  3. **SendFinish** — after the configurable **Finish delay** slider (default 3 s) sends `FinishMakingSandSculpture(base, successCount, perfectCount)`: all-perfect `(0, rounds)` when quality is open, else the vanilla-max `(1, 0)`.
  4. **WaitRough** — polls (0.5 s, 12 s timeout) for the own `SandSculptureRoughComponent` (`ownerNetId == self`), reads `options[]` from its component data, then `ChooseSandSculptureProduct(roughNetId, productId)` (**rough** netId, not the base). **Never spoils, and prioritizes the collection:** the 14 real sculptures are `SandfinishedItem` ids **1–14**, decoys are **>14** (incl. name-trap duplicates 17/25/26) and picking a decoy yields `sandfinished 600299` = a **spoiled** sculpture. A draft carries **one or more** valid ids (≤14) + decoy fillers. When only one is valid there is no choice; when 2–3 are valid and **Prefer rare / uncollected models** is on, the mod ranks the valid ids by `(collectValue DESC, rarity DESC, id ASC)` — when several valid ids share the top collect value and rarity, successful chooses cycle that id set in ascending order (smallest id the first time that set is chosen); the cursor is `sandModelTieCursor` and is written only after `ChooseSandSculptureProduct` succeeds. A Pictorial miss in that band keeps the smallest id. The toggle off still picks the smallest valid id. collectValue comes from the Pictorial (`PictorialSystem.TryGetPictorialData` → `_state`/`_starRate`: 2 = entry not collected, 1 = star below the current hobby-level cap, 0 = done), rarity from `Entity._rarity`, star cap from `HobbySystem.GetHobbyLevel(140)` (L1-2→3★, L3-4→4★, L5→5★). Fully **fail-closed** to smallest-valid-id. Map `SandfinishedItem 1..14 → Sandfinished 600100..600113` is a verified hardcoded array (`.research-record/sand-5star-priority.md`). Clears `PlayerDataComponent.SetSandRoughData(0)` afterwards. **Model-fit gate before Choose:** the chosen model is a Putitem too (`600100..600113`, burden 4..10; a forced decoy fills as the spoiled `600299`, burden 6) and spawns into the field as a build, so before `ChooseSandSculptureProduct` the mod asks the vanilla gate itself — `BuildModule.CheckCanPut(modelStaticId, out ErrorCode, 1)` (the Load bucket is resolved game-side, the mod passes no key); a refusal skips the choose with the game's toast text + a status line (the rounds are already spent, the rough expires server-side) and **blacklists the base on the first refusal** — the Load verdict is deterministic for the field's current state, so restarting Start+Finish on the same base only spends stamina; "Reset base blacklist" undoes it; no feature stop, clearing the Load makes the next cycle work. Only genuine capacity refusals gate (140 / config-missing codes are inconclusive, as in the place gate). The server's exact Load rules for sculpt output are not pinned down (no network-result recording is wired for `SelectSandSculptureEvent`), so the gate mirrors the client-side furniture rule. On the 12 s timeout the status line also reports the field's current burden and cap (`… stamina? field load N/M`; `BuildModule.GetCurrentCapacity()`/`GetMaxCapacity()` on the resolved module, best-effort — the numbers the vanilla Load widget shows) — finished sculptures are build entities that count against the field Load cap, so the number makes a load-saturated field visible right here instead of leaving the user to work it out by hand (the server's exact Load rules for sculpt output are not pinned down).
  5. **CloseDialog** — the rough spawns next to the player, so the vanilla FSM opens the `DialogueSimplePanel` "choose model" dialog; our protocol Choose bypassed its callback, so nothing closes it. Polls (0.25 s, 3 s timeout) `UIManager.GetView(DialogueSimplePanel)` (Type from the class pointer — never `Type.GetType`) and invokes its protected `CloseSelf()`.
- **Auto-place base from backpack** (toggle, **off by default**): when FindBase finds nothing, place a fresh base ~0.8 m in front of the player via the game's generic build-placement command directly (no build-mode UI / camera), then rescan. **Out of sand bases in the bag stops the whole feature** (`autoSandEnabled = false`, not just auto-place) — no base can appear by retrying and the loop has nothing to sculpt. Other (non-terminal) failures disable just auto-place after 3 attempts. Path (`.research-record/sand-base-placement-helper.md`): scan bag for a `TableSandbase` item (`TableData.GetSandbase(staticId) != null`) → build a boxed `BuildPlaceData { BuildType=0, TransformData { LevelObjectNetId = putZoneId, LocalPos = root-local target, Angle, VirtualLinkLevelObjectNetId=[putZoneId] } }` where `buildRootNetId = LocalPlayerComponent.inFieldNetId` and `putZoneId = (ulong)root | (1<<32)` → `HomelandProtocolManager.SendBuildBatchOperation(bagItemNetId, buildRootNetId, IBuildData)` (the 3-param one-shot). No dedicated sand-place command exists; base placement goes through the generic build system. **No server position check** (build-overlap is bypassable). **Field Load gate:** a placed base is a Putitem (`600000`, burden 7) and consumes the field's Load budget like any furniture, so before sending the mod calls the vanilla gate itself — `BuildModule.CheckCanPut(staticId, out ErrorCode, 1)` on the resolved `BuildModule` module (the very method the vanilla build UI calls before a furniture put, `BuildModule.cs:2515`): outside a homeland it reports `Success` (`IsPlayerInHomeLand` gate is inside it), otherwise it consults `CraftBank.OverLoadData` — the OverLoadData the module keys per `BakeUtility.GetMyHomeNetId()` (`NormalModeCraftBank.cs:25`), the same bucket the Load widget reads (`BuildBurdenSystem.cs:348`) and the one the 312 tip is computed against. The call takes no Load key, so the mod cannot pick a wrong bucket — and one must be avoided: `inFieldNetId` (the field entity's netId, the parent the place command targets) is **not** the Load key; the bucket lives under `BakeUtility.GetMyHomeNetId()` = `PlayerDataCenter.homeNetId` = the build root (`BakeUtility.cs:107`, `HomelandSyncSystem.cs:2497`), and querying the wrong key only ever yields an empty bucket (burden 0) — never a false block, but a full field invisible too. `CheckCanPut` is `void`: the out `ErrorCode` is the whole verdict — `OverLoadData.CheckCanAddBurden` assigns it on every branch and `ErrorCode.Success == 0` only on the pass path (`OverLoadData.cs:260-313`). On refusal the mod surfaces the game's own TipConfig text in the player's language (`ErrorCode` is the tip id; 312 = "Insufficient Load. Unable to place.") as a toast, the status-box `Place:` line and a log line — no mod-side phrase to localize. The direct command used to bypass the client-side check, so on a near-full field the place was rejected server-side with **no message anywhere** and the loop just kept reporting "no base". Fail-open: an unresolvable check **or a game error that gives no Load verdict** (81000 `OverloadConfigNotFound` — staticId absent from the `BurdenConfig` scriptable, 92874 `WrongStaticId`, 140 `TypeCapacityError` — the per-type 300+ bookkeeping cap; `Putitem.limit` is 0 for the sand items, so the type counter, not Load) keeps the old send-anyway behaviour; only a genuine capacity refusal (312) or another real refusal code blocks the place (after 3 attempts auto-place turns off and the toast names the reason). (The mod no longer queries `BuildBurdenSystem.GetOverloadData` with any mod-chosen key: the direct `StructureItemEvent`/`RootNetId` chain it used to rely on books builds under the **build root**, not under `inFieldNetId` — the reviewer-confirmed `FurnitureBaseData.homeNetId = rootNetId` at `HomelandClientService.cs:1118` is `CreateBuildItem`'s build-root argument, and `HomelandSyncSystem.cs:2492-2497` sets `fieldNetId` and `homeNetId` from two different sources. The gate now sidesteps the whole question by calling the game's own accessor.) The burden/cap quoted in the gate status and the WaitRough timeout hint are `BuildModule.GetCurrentCapacity()`/`GetMaxCapacity()` — the numbers the vanilla Load widget shows.
- **Auto-collect finished sculptures** (toggle, **off by default**): independently of the sculpt FSM, scan `SandFinishComponent` views, and for each own freshly-made one (`SandFinishComponentData.onNewMake == true`) take it into the backpack via `CharacterProtocolManager.PoseDeleteBuild(entityNetId)` (→ `TakeItemNetworkCommand`, exactly what vanilla `GardenSandCommand`/interact 85 does). One at a time (`PoseDeleteBuild` gates on a single in-flight build option cleared by the server's `BuildOptionRespondEvent`), throttled ~1.5 s between takes. **Off by default** because a continuous every-tick scan caught a mono teardown window and AV'd (2026-07-09); the pre-flight `BackPackSystem.GetBlankCount()` check that faulted was removed — a full bag now just gets a harmless server-side reject.
- A base failing 3 times (start/finish rejected → rough timeout) is **blacklisted** for the session; a model-fit Load refusal blacklists it on the **first** refusal (retrying only spends stamina — the Load verdict cannot change between attempts). "Reset base blacklist" button clears both. "Close stuck dialog" button force-closes a stray model dialog.
- **Move sand bases to backpack** button (the refill row under those two): scans **warehouse only** (`EStorageType` **2**), keeps stacks whose staticId has a `TableData.GetSandbase` row (Sand Sculpture Base **600000** — the same filter auto-place uses; the recipe item is not moved), skips locked stacks, and sends the rest to the bag through the shared chunked `MoveBatchBackpackItems` sender (256 stacks/batch, same as Bag/Warehouse transfer; the command is not homeland-gated, so it works anywhere). The pinned enumeration path (`TryEnumerateAuraMonoCollectionItems` + `FreeAuraMonoPins`) is used deliberately — the snow original enumerates unpinned. Outcome string shows under the button and in `bugtopia.log`.
- **Hotkey:** Settings → Keybinds → **Auto Sand Sculpture** (rebindable, default unbound) toggles the main auto-sculpt on/off.
- UI (all localized — en/es/zh-CN/pt-BR/th): the auto-sculpt toggle, auto-place + auto-collect toggles, finish-delay slider, a compact status box (state / done / collected / last status / place / collect), and the three buttons (incl. **Move sand bases to backpack**). **Quality note:** the mod maxes the controllable QTE input (all-perfect), but the actual star cap is gated by the player's **Lepka/sand hobby level (theme 140, L1–5): 5★ only at L5** — see memory `sand-sculpting-qte-model`.

#### Debug

- `MasterLogSandSculpture` in `SandSculptureFeature.cs` (default **true** while the feature is fresh) — verbose `[SandSculpture]` lines; deduped status logging stays on regardless.

### Pumpkin Carving

**Tab:** Hobby → **Pumpkin Carving** (`UguiShellHobbyTabIndex` / `UguiShellHobbyPumpkinSubIndex`). Source: `buddy/PumpkinCarvingFeature.cs`; UI in `buddy/HeartopiaComplete.UguiHobbyContent.cs`.

- Needs a rough already placed on a pumpkin base (`EntityType.pumpkinrough = 802`). Cultivation and furniture placement are not part of this toggle.
- Sends `StartMakingPumpkinCarving(baseNetId, pumpkinNetId)` and, in the same tick, `FinishMakingPumpkinCarving` with the page's stage score on all four stages (0–100, default 100). The vanilla curve is 30–40 s; the report does not wait for it. Four stages for every rarity; 100 is rating id 5. The value is stored in Config.xml as `pumpkinStageScore`.
- **Help:** the mod does not send `Start` for a rough whose `BuildComponent.OwnerId` is not the local player. While Auto Pumpkin Carving is on, a rough within 60 m with `rotate == true` is cached. The interact button is the only way in. `JoinPumpkinCarvingEvent` for that net id is swallowed before `GamePumpkinCarvingMode` opens, then `FinishMakingPumpkinCarving` is sent once with that same stage score on all four stages. Expire and result stay suppressed for up to 45 s, or until the result event / the rough view disappears. `rotate == true` does not end the wait. Auto-collect and auto-place do not run for that rough. A menu notification ("Helped carve a pumpkin") shows when that Finish is sent. The host pumpkin can still be in the world. A click before the cache sees the rough opens the vanilla panel and is not finished by the mod. An own idle rough in range still takes the solo `Start` path first.
- **Auto-place pumpkin from backpack:** when no own rough is nearby, places a `TablePumpkinbase` item in front of the player if no own base is in range, otherwise places a `TablePumpkinrough` item as a child of the nearest own base, 0.5 m above the base pivot.
- **Move pumpkin seeds to backpack** button on the tab (the snow MoveSnowballs idiom): scans **warehouse only** (`EStorageType` **2**) and moves every pumpkin-hobby stack into the bag — Pumpkin Seeds (**767001**, read live from the `Pumpkinplanter` row's `pumpkinSeedId` field with a pinned row read, dumped constant as fallback), grow boxes (`TablePumpkinplanter` row **800300**), carving stands (`TablePumpkinbase` **800000**) and carvable pumpkins (`TablePumpkinrough` **800001–800010**) — skipping locked stacks, through the shared chunked `MoveBatchBackpackItems` sender. The carve loop itself consumes stands + pumpkins from the bag while seeds feed the vanilla grow box, so the button refills all four categories; the per-category outcome shows under the button and in `bugtopia.log`.
- While the session runs, `JoinPumpkinCarvingEvent`, `InformPumpkinCarvingExpireEvent` and `InformPumpkinCarvingResultEvent` are swallowed, so the carving mode, the QTE panel and the result toast do not open. A manual carve during that window is swallowed too.
- `InformPumpkinCarvingResultEvent` carries the finished entity id, not the rough (plain carve: rough `N`, result `N+1`/`N+2`; a result-effect carve can land much further, live `+9` through `+4633`). Any later id during the session counts, so collect is not held for the 8 s timeout. The spent rough id is ignored by the next scan so a lingering view cannot block placement. `[PumpkinCarving]` logs result (`match`/`near`), expire, and `rough gone <ms>`.
- **Auto-collect carved pumpkin** takes only the finished entity id from `InformPumpkinCarvingResultEvent` (`PumpkinFinishComponentData.createByCarving`, own build) with `CharacterProtocolManager.PoseDeleteBuild`. A different carved pumpkin is left alone. One take at a time. Hobby exp is server event `TakePumpkinCarving` (15007) on that take.
- **Hotkey:** Settings → Keybinds → **Auto Pumpkin Carving** (default unbound).
- `MasterLogPumpkinCarving` (default false) adds the join line. Result, expire, and the rough-gone timing line are always logged. Status changes are logged once either way.

### Auto Buy

- Teleport → open cooking store → buy configured items → return.
- Master log flag `MasterLogAutoBuy` / `MasterLogForceOpenShop` in source.

### Buy All (Coin) — Selected Shop

- **Menu:** **Features** tab → same dropdown as **Force Open Shop** → **BUY ALL (COIN)**.
- **File:** `buddy/ShopBuyAllFeature.cs` (partial `HeartopiaComplete`), grid in `HeartopiaComplete.UguiFeaturesAutoBuyContent.cs`.
- **Flow:** coroutine with 2-frame warmup → list goods → filter → buy loop (~100 ms between purchases). Status line under the button.
- **No UI clicks** — protocol only.
- **Grid:** coin items from `ShopSystem.GetStoreGoodsData` for the selected shop (not Face Shop, not Meteor). Click a cell to select it; the button label becomes **BUY SELECTED (COIN)** and only those rows are bought, each at the number typed on the cell. A shop stock below that number buys the remaining stock and stops that item; the rest of the selection continues. Unlimited rows (`TableStoreGroup.buyCount == 0`) ignore stock. Picks (`storeId + slotId + storeGroupId + count`) persist in `Config.xml`. An empty selection keeps **BUY ALL (COIN)** and the Max per item cap. Sold-out and already-owned rows stay visible. The list refreshes on `ShopItemUpdate`, and every 0.5 s while that hook is not installed.

#### What gets bought

Includes only items where all of the following hold:

| Field | Value |
|-------|--------|
| `storeMoneyType` | `StoreMoneyType.Currency` |
| `currencyType` | `CurrencyType.Coin` (1) |
| `isUnlock` | true |
| `leftCount` | > 0 |
| `price` | > 0 |

**Skips already owned** (not offered again):

- `boughtCount > 0` on limited-one slots
- `PlayerServiceSystem.GetItemCount(itemStaticId) > 0`
- managed path: `ShopItemData.isObtained`
- avatar rewards: `ShopSystem.CheckIfAvatarHasObtain` (AuraMono)

Coin balance is read via `PlayerServiceSystem.GetCurrencyCount(Coin)`; unaffordable items are skipped.

#### Purchase paths

| Store type | `storeId` | API |
|------------|-----------|-----|
| Normal NPC shops (cooking, garden, general, …) | per dropdown / resolved | `ShopShelfProtocolManager.BuyItem` (AuraMono); managed `ShopSystem.BuyItem(netId, count)` if types load |
| **Clothing Store** | **5** (`DressShopPanel`) | `ShopShelfProtocolManager.BuyClothes` (AuraMono `List<ClothesStoreEntry>`, `wear: false`) — **not** `BuyItem` |

Clothing buys **one piece per command** (game API), not stack count.

#### Listing goods

1. Managed: `ShopSystem.GetStoreGoodsData(storeId)` when `FindLoadedType` works.
2. Fallback AuraMono: same method on `DataModule<ShopSystem>` instance.

`ShopItemData` is read via **field-only** access in the Aura path (`_leftCount`, `rewardData.staticId`, …) — no property getters on structs (avoids crashes).

#### Unsupported shops

| Dropdown entry | Reason |
|----------------|--------|
| Face Shop | Not a Coin `ShopPanel` store |
| Meteor / Starfall Exchange | Item cost (shards), not Coin — `WeatherExchangeShopPanel` |

#### Store IDs (Force Open / buy-all)

Same mapping as `TryResolveForceOpenShopStoreId` in `HeartopiaComplete.cs` (e.g. cooking **53**, garden **51**, clothing **5**, general store resolved at runtime). See **Force Open Shop** below.

#### Debug

- Errors always logged: `[ShopBuyAll] …`
- Verbose steps: set `MasterLogAutoBuy = true` in source (shared with Auto Buy).

### Force Open Shop

- Menu: **Features** tab → dropdown of hardcoded shops → **OPEN SELECTED SHOP**.
- Normal NPC stores: `ShopPanel.OpenShopPanel(storeId)` via AuraMono (`TryOpenShopPanelByStoreId`).
- Fortune rainbow/rain (wish stars): storeId **86** / **87** — still `ShopPanel`, not exchange.
- **Meteor / Starfall exchange** (Doris, starfall shards): `WeatherExchangeShopPanel.OpenWeatherExchangePanel` — storeId **140** (`MeteorStarfallExchangeStoreId`).
- How to add or debug similar panels (IL2CPP vs mono hooks, `storeId` discovery): **[TYPE_RESOLUTION.md § UI panels, hooks, and IL2CPP](./TYPE_RESOLUTION.md#ui-panels-hooks-and-il2cpp-worked-example-weather-exchange-shop)**.

### Auto Sell

- **Scan source:** Bag only, Warehouse only, or **Both** (dropdown).
- **Obtain:** `BackPackSystem.GetAllItem` per storage (managed + AuraMono); optional runtime snapshot when scanning warehouse-only.
- **Filter:** configured item key (descriptor substring / `p_` photo prefix); **star filter** (0 = any, 1–5 = exact star); **skip 5★**; reserve count per group; max per stack; sell full stack.
- **Sort:** none — all matching `netId` stacks are aggregated and sold.
- Interval-based loop; can hide bag items from normal UI while running.
- **Icons:** item tiles (Auto Sell grid + Bag / Warehouse transfer grid + pet-feed food list) and
  the radar / Resource Visual ESP markers load icons **directly from the game**, always-on:
  staticId → `RewardUtility.GetIconName` → `ResManager.LoadSpriteAsync("ui_item_normal_…")`,
  copied into the shared in-memory texture cache on arrival (confirmed in-game July 2026). The
  legacy `CACHE ICONS` open-bag harvest and the entire disk PNG cache
  (`…\Bugtopia\Cache\ItemIcons`) were removed; only the dll-embedded `tree`/`rare_tree` radar
  icons remain baked in. Details: [ITEM_ICON_PIPELINE.md](./ITEM_ICON_PIPELINE.md).

See [BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md#auto-sell-detail).

### Mass Cook (Net Cook)

- Patrol-based mass cooking at saved cooking patrol points (position + rotation per station).
- Scans radius for cook targets. Capture keeps every stove the scan accepted inside the radius, own-plot, and recipe-type filters; **Remember Stoves** does not control that count (it only skips distance and missing-position culls on restore). **Capture Own** applies to the interact-target fallback, the deferred expansion, and the start rebuild: if the filter empties the set, capture and start stop and toast the reason (`Capture Own: no stoves inside your own field` / `Capture Own: no own field here`) instead of cooking on one leftover stove. Capture keeps the packed putitem cooking `LevelObjectId` (`(scriptId<<32)|owner`) as the command `LevelObjectNetId`. The script id is stove-specific (`p_cooker_cooker_1` is 1; winter/bricks 2; gold-acorn / star 5; treehouse 7) and is not rewritten to 1. **Auto Cook Assist** is a separate toggle: while it is on, the mod watches the captured stoves and answers cooking mini-games (danger relief and collect) without preparing or starting a dish. Start Mass Cook stays available at the same time. **Friends Only** (on by default) narrows assist to stoves whose cook — the player identified by `UpdateCookingStatusEvent` (`data.OwnerNetId` @60, the cook, not the stove/plot owner) — is the local player or a friend; a stove whose cook is unknown (no event yet) or a failed friend-binding resolve are skipped entirely (assist nobody, self included).
- Config: scan radius, wait at spot, cooking speed. (The COOK DELAY interval setting was removed
  2026-11-01; the collect→next-prepare pacing runs on its 0.35 s floor permanently.)
- DISH LIMIT counts confirmed in-progress dishes (`Preparing`/`Cooking`/`Danger`/`Relief`). Leftover `Succeed`/`Failed` plates occupy the stove until collect and do not fill the next run's limit. A stove already in `Preparing` is sent `StartCooking`; poll-only attend is not enough. Anonymous `OnPrepareFail` releases only an unconfirmed send whose stove is still idle. A phase-1 stove is sent `StartCooking` as soon as it is `Preparing`; leftover idle stoves do not delay that start. Phase-1 still polls status and collects `Succeed`/`Failed`.
- Coroutine warmup on mod init (`NetCookCoroutineWarmupRoutine`).
- **Ingredient model (Move Ingredients / max-quantity):** a recipe is a flat list of material slots, **one slot = one unit** (a recipe needing 3 wheat has 3 slots). A slot is either a **specific item** (ingredient id ≥ 100) or an **"any &lt;category&gt;" slot** (id &lt; 100 = a `FoodMaterialType`, e.g. "any fish" = `Fish`). Category slots carry `materialId == 0` and only set `materialType`. Requirements track `IsCategory`/`MaterialType`; `BuildNetCookDemands` aggregates per-dish counts (specific items vs categories), and warehouse move + max-quantity match category slots via `NetCookItemMatchesCategory` → `CookingSystem.CheckFoodTypeSatisfied` (cached). Cooking itself relies on the game's `AutoFill` to fill slots from the bag, so the mod only needs to move enough matching items. See [cooking ingredient details](DECOMPILED_SOURCE_MAP.md#312-cooking-net-cook--mass-cook).

#### Universal Ingredient top-up (`Use Universal Ingredient` toggle)

Fills the material slots real ingredients could not cover with the **Universal Ingredient** (万能食材, item **46999**, `CookingSystem.MagicIngredientId`), which substitutes any slot — specific or "any &lt;category&gt;".

- **Real ingredients always go first.** Order per dish: warehouse move (real stacks, low-star-first) → the game's own `AutoFill` from the bag → universal top-up for the slots still empty. While a warehouse batch is still landing in the bag the top-up is held back entirely (it would otherwise win the race and burn a paid item on an ingredient that was one frame away); the deferred start makes one final attempt with it enabled.
- The game never fills 46999 itself (`AutoSelectMaterial` skips it) and it matches no `FoodMaterialType`, so the mod places it explicitly via `CookingSystem.FillMaterialInSlot`. Candidates come from the game's own `GetSlotMaterials`, which lists 46999 **only** while the `CookCanUseMagicIngredient` feature gate is open — a locked account simply gets the usual "Missing ingredients" stop.
- **The top-up is applied again immediately before the send.** `PrepareCooking` transmits `_recipeDetail`'s per-slot `filledMaterialNetId`, not the caller's material list, and the AuraMono send path re-runs `InitCookingRecipeDetail` (hence `AutoFill`) right before it — which wipes any earlier top-up and would put netId `0` on the wire for that slot. Both the material build and the send therefore go through one shared slot walk, and the send bails out rather than transmitting a half-filled payload the server can only reject.
- **Ingredients max** grows with the toggle: the universal stock is a shared shortfall budget (one unit covers one missing unit of any slot), not a per-ingredient limit. **Move Ingredients** also pulls universal stacks out of the warehouse, but only for the deficit real ingredients left behind.
- Off by default and **session-only** — the toggle is not saved to config, so spending a paid item is always a deliberate choice for that session. 46999 also cooks at its own (low) star rating, which drags dish quality down (confirmed in-world: a dish topped up this way came back `quality=1`). Usage is force-logged (`universal ingredient filled N of M slot(s)` / `universal fill slot=i skipped: …`, throttled to 5 s) so a "Missing ingredients" drain always has a reason in the log.

#### Dish stars: labels, "Cook Until 5-Star Dish", "Prefer Below-5 Ingredients"

Three quality features around Mass Cook (plan `plans/2026-10-31-mass-cook-dish-stars.md`). Star semantics first, because every one of them depends on it:

- **What a star on a recipe tile means:** the best star the ACCOUNT has ever achieved for that dish — the game's own Collection record (`PictorialBase`/`PictorialExtra.quality`, read the way the Radar filter reads it), with the mod's own ledger (`netCookQualityLedger`, persisted per-(recipe→star), fed by every OUR-dish collect) filling the dishes the Collection has never seen. It is a **record of what you achieved, never a prediction** of what the next cook rolls — dish quality is server-rolled pseudo-randomly and no UI may quote odds.
- **The record drives all three surfaces, record-first** (requester decision; the exact reading — `max(Collection, ledger)` — re-confirmed at the 2026-11-01 review): the tile label, the "Only Below 5 Stars" filter, and the visibility of the 5★-mode toggle all read the Collection record wherever it speaks — a recipe the Collection calls 5★ stays 5★ no matter what the inventory holds. The ledger answers only where the Collection is silent (the recipes it never covers): there the mod's own evidence counts, and that includes a 5★ stack currently held in the inventory — such a dish reads as achieved, its row is filtered, and its 5★-mode toggle stays hidden. Consequence accepted out loud: a dish the account mastered once at 5★ shows 5★ and hides the 5★-mode toggle even when the current stock is entirely 2–4★. Dishes with no record anywhere show no label and stay in the filter.
- **"Only Below 5 Stars"** (recipe-list filter, alongside "Only What I Can Cook"): hides recipes whose record already says 5★. Coverage caveat: 232 of 449 cooking recipes have a Collection entry on the test account; the rest become known to the mod only after this install has witnessed their collects.

An empty recipe list while this filter is on says "All listed recipes are already 5-star" only when the search and the cookable filter had already produced rows; otherwise the list keeps "No recipes match your search." The 5-star line means the combined record (`max(Collection, ledger)`), not the Collection page alone.

##### Cook Until 5-Star Dish (`netCookCookUntilFiveStarDish`, saved)

Keep cooking the selected recipe until a collected dish comes out 5★, then stop taking new dishes and only attend what is already on the stoves.

- Visible only while the record cannot vouch for a 5★ on the selected recipe; the saved flag never engages for a known-5★ recipe.
- **BATCH COUNT re-labels the DISH LIMIT field while the mode is on** (same input, mode-aware caption and value; DISH LIMIT is not in effect in this mode at all). Batch count = **maximum number of stoves cooking this run's dishes at once** (0 = every captured stove); default 4. The value is written to config when the normalized number changes and is restored on the next launch. DISH LIMIT stays session-only and still resets to 1. In-flight prepares count toward the cap — the first live pass proved an occupancy-only count releases a second prepare wave (5 → 10 stoves).
- **Stove memory:** the batch claims its stove SET at start; a stove that finishes re-cooks the run's next dish on itself instead of the loop picking another idle stove. A stove outside the set is admitted only as a replacement for a member stove lost mid-run. A seat is claimed by the successful prepare send, never by an attempt.
- **The 5★ trigger reads the backpack, not the stove.** The stove-side `FoodQuality`/`q=` value exists but no client code consumes it and it is not a quality signal. The authoritative path is the count diff on the recipe's (star → ΣCount) census right after our own collect (`CookResultEvent` TakeFood with the phase-4 gate proves the dish is OURS): the server merges collected dishes into existing same-identity stacks, so attribution is per (recipe, star), not per netId, and the settle window from Succeed to bag-visible is ~1–2 s. When a diff credits star 5 for the running recipe, `BeginNetCookDrain` ends the issuing phase.
- A 5★ run can also end on **ingredient exhaustion** before ever rolling a 5★ — the ordinary run-out drain closes it and the status line says so. That is a legitimate outcome, not a bug: the roll is server-side random.

##### Prefer Below-5 Ingredients (`netCookPreferUnderFiveIngredients`, saved; UGUI panel only)

With the toggle ON the mod **never spends a 5★ ingredient automatically** (strict semantics, requester live test 2026-11-01):

- Allowed slot fills, in order: a <5★ stack → the **Universal Ingredient** (only while its own toggle is on too) → nothing. If only 5★ stock fits, the cook is refused and the stacks stay untouched: "Ingredients max" counts <5★ stock only (pinned kinds exempt — the pin is the player spending them themselves), START refuses a zero-headroom recipe with an explicit reason, and the cook-time slot walk demotes or blocks per slot (`R3 demoted slot=N 5*static=… -> 2*static=…` / `R3 substituted … -> Universal Ingredient`, one "only 5-star stock fits" log per recipe).
- Manual pins override the policy; "Use All Ingredients" outranks it across the whole chain (start refusal, "Ingredients max", warehouse move and the slot-walk block all stand down while it is on — 5★ stacks ship to the bag and are spent, exactly what the instruction asked for). Toggle OFF restores the shipped behavior byte-for-byte.
- **Ingredient stars come from the ECS `QualityComponent` resolved by netId** (`TryResolveAutoSellMonoItemStar`, the canonical AutoSell chain), NOT from the item's `starRate` field — on this build the field reads 0 for quality stacks (live-proven 2026-11-01: an item-fields-only read made every 5★ stack look unstarred). Every NetCook star read — headroom aggregation, warehouse `starByNetId` (which drives the low-star-first move ordering), the demotion candidates, the picker's N★ labels — uses this resolver.
- Trade-off, stated honestly: low-star ingredients **lower** the odds of the cook landing high stars, and 46999 cooks at a low star, so R2 ("cook until 5★") and this preference pull in opposite directions. They stay independent by design; the sanctioned ways to cook with only 5★ stock are the Universal Ingredient, a manual pin, or switching the preference off.

#### Remote cooking (QTE at distance)

Cook commands (`PrepareCooking`/`StartCooking`/`InteractWithCooker`/`ContinueCooking`) are server-side and keyed only on the stable `LevelObjectNetId`, so they work at any distance. The blocker was **status visibility**: the QTE relief (`InteractWithCooker` on `Danger`) needs the live cooking status, but the mod read it from the **view** event `UpdateCookingStatusEvent`, which dies the moment the stove streams out (~17–85 m). Sending relief outside the Danger window instantly burns the dish, so blind relief is not an option — accurate remote status is mandatory.

- **Status source:** a MonoMod `NativeDetour` on the static `CookingProtocolManager.OnUpdateCookerStatus` — the ECS→data chokepoint the sync bridge calls for **every** server status update, independent of the streamed view. Confirmed in-world that `Danger`/`Cooking`/`Failed` arrive there at 85 m+ (Danger holds ~12 s, ample relief time). The detour body is allocation-free (records scalars into a ring + forwards via the trampoline); a main-thread drain feeds a **`levelObjectNetId`-keyed status cache** (`netCookStatusByLevelObject`). `TryGetNetCookTargetCookingStatus` reads this cache first (stable across stream-out/in, unlike the view `CookerNetId`). Installs whenever cooking is active; logging gated behind **Status Diagnostics**. When the cache leaves Danger/Relief into Idle, Preparing, or Cooking, the matching stove's `LastStatus` is closed on that same write: drain `ContinueCooking` does not poll, so a later Danger would otherwise look like the previous window and skip `InteractWithCooker`.
- **Remote completion:** the post-collect Idle reset travels via `ComponentRemoved<CookingStatusComponent>` (not `OnUpdateCookerStatus`), so the lo-cache never sees it at distance. The global `CookResultEvent` (`interaction == TakeFood`) is hooked as the remote "dish finished" signal → seeds the lo-cache to Idle and flags the stove collected so drain can remove it. Captured-but-never-cooked idle stoves (no status source at all at distance) are removed in drain once `Phase == 0`. Together these let a finite remote mass cook drain to zero and auto-stop.

#### "Same cooker" means "same menu" (capture grouping)

`IsCompatibleNetCookCooker` now groups the working set by the **recipe cooker type** (`TableCooker.cookerType`) whenever both sides resolve, instead of by cookware type or staticId. Two cookers sharing that value accept exactly the same dishes (`GetAllRecipes` keys on it), so they belong in one set. Both older rungs were wrong in opposite directions and are kept only as the fallback for cookers that cannot be classified:

- **by staticId** — splits a homogeneous kitchen: 灶台 `370001` and 简约灶台 `370002` are different ids with an identical 141-recipe menu. This was the live path on builds where the burner view reports cookware `0` (observed in-world: `Captured cookerStaticId=370001 cookerType=0`), so the minority style was silently dropped from every capture.
- **by cookware** — the same value is shared by cookers with different menus (the stove and the elephant food truck are both cookware Boil), and conversely one menu can span several cookware values, so it splits and merges in the wrong places both ways.

**`cookerType == 999` marks a cooker with no recipe menu on the global build**, and it is excluded from grouping entirely (no census entry, no merge, no pin). It is plain table data:

- The global client reads the **oversea** table variant (`oversea.bytes` in `<hash>_oversea.ab`; `TableData.dataPath`), where `TableCooker._cookerType` is a `UInt16` and the contiguous id range **370006-370023** carries `999` (sandshop cart, mall campfires, Halloween crucible, New Year stove, …). `370001-5 → 1`, `370024 → 11`, `370025 → 12` … `370033 → 1`. It is not "seasonal vs not": winter cookers `370024`/`370025` have menus, the autumn cooker `370022` does not.
- The China build reads `cn.bytes` instead, where the field is a `Byte` and those cookers carry their real types (`370006 → 2`, `370010 → 3`, `370014 → 5`, `370019 → 6` …). When this was first observed in-world (2026-09-02) the offline tables were decoded from `cn.ab`, so the live 999 looked like a runtime gate with no visible mechanism; comparing both variants on 2026-09-30 showed it is just the global data.
- `TableCookingRecipe` is identical in both variants: live `GetCookingRecipe` returns cookerType 2 / 3 / 5 / 6 / 15 for `45129` / `45216` / `45254` / `45274` / `45532`. So the menu buckets exist and are populated, while the cookers that would own them point at an empty `999` bucket — `GetAllRecipes` returns 0 for every one of them, i.e. the game itself will not serve their menu.

Two consequences the code depends on: 999 is a **shared** bucket across unrelated cookers, so grouping by it would merge a crucible, a grill and a food cart into one "type"; and re-deriving the real type from the offline table would not help, because the recipe list still comes from the client's own bucket lookup.

Unrelated but easy to confuse with the above: `CookingSystem._cookingRecipes` is keyed by `cookerType` yet filled from the **player's learned recipes** (`InitData` → `ICookingClientService.GetAllCookingRecipes`), so live list sizes are per-account (28 for the stove menu, 2 for the tidal cooker on the test account) and never match recipe-table row counts.

`EnsureNetCookTargetsForCurrentRecipe` (the start-time gate) and `IsSameNetCookCookerFamily` (recipe-cache invalidation) use the same menu key, so the start filter cannot prune the set the capture just merged and a style change under the player does not throw away an identical recipe cache.

#### Stove Type picker (mixed kitchens)

Capture used to settle the stove kind by **majority vote** and silently drop every other kind, so a plain stove + a hot pot + a grill standing side by side left two of the three unreachable. The **STOVE TYPE** dropdown appears above RECIPE whenever the capture saw **2+ kinds in range**; picking one re-targets Mass Cook onto it and swaps the recipe list to that kind's menu.

- **Grouping key is the recipe cooker type** (`TableCooker.cookerType`), not the cookware type the capture pipeline normally compares (`CookingComponent.cookerwareType`, the mod's `netCookCookerType`). `CookingSystem.GetAllRecipes(cookerStaticId)` resolves staticId → `TableCooker.cookerType` → `_cookingRecipes[cookerType]`, so the recipe list is a pure function of that value, and several cooker staticIds can share one menu (e.g. `370001` and `370002` both resolve to type 1). The two keys are **not** interchangeable: the ordinary stove and the elephant food truck are both cookware "Boil" with different menus. Cookers whose live `cookerType` is `999` are excluded (see below). Resolved over AuraMono (`TableData.GetCooker(id,false).cookerType`, pinned across the getter invoke); the pre-existing `TryGetCookerTypeForStaticId` reads the same field through managed reflection, which is dead on IL2CPP.
- **Census:** every candidate the scan resolves is snapshotted (`netCookScannedTargets`) **before** the desired-type prune, then filtered through the same range/own-plot culls the working set passes. ⚠️ Capture has several sources and two of them **return early**, so a snapshot taken only in the caller sees an already-filtered set. `TryResolveNetCookContextsFromCookBuildComponents` is the live route on a homeland ("Captured N stove(s) from cook-build registry") and it voted + pruned *inside* its pinned AuraMono block; its tail now runs after `FreeAuraMonoPins`, where the full `discoveredTargets` is snapshotted and the menu cache primed. Symptom when this was missing: 54 stoves + 5 clay stoves in range, census reported one type and the picker never appeared. Priming there is also what makes the same-menu merge work on the **first** capture — `IsCompatibleNetCookCooker` is cache-only, so an unprimed cache silently falls back to the staticId comparison. Cook-build owners the deferred expansion rejected on type are folded in as a lower-bound count (shown as `x~N`). A kind whose recipe cooker type cannot be resolved never enters the census — the picker only offers types it can actually pin.
- **Picking a type** rebuilds the working set from that snapshot (no re-scan, no server traffic), swaps the recipe cache, then kicks the normal deferred expansion for the new type. The recipe for the incoming menu is chosen in this order: **what the user last selected for that menu** (`netCookRecipeByCookerType`, session-only), then the current selection if it happens to be in the new list, then the list's first entry. The memory rung matters: the head of a menu is not necessarily cookable — field log showed the clay-stove menu defaulting to `45519` and the start dying on `Missing ingredients for Prickly Pear & Apple Juice` on *every* switch, forcing a manual re-pick of `45524`. `TrySelectDefaultNetCookRecipeForCooker` (the capture path) consults the same memory before falling back to the first entry. If the snapshot holds nothing live for that kind, it falls back to a full capture with the pick applied.
- While a pick is active, `IsCompatibleNetCookCooker` compares by recipe cooker type and both preferred-getters vote only inside the pinned group. A pick with **no** match in a given scan is suppressed for that scan (the capture behaves as before the feature) and cleared afterwards with a status line — a stale pin can never empty a capture.
- **Session-only** and not saved to config: a pinned special-cooker type surviving a relog would make the next homeland capture 0 stoves for no visible reason. **Reset Capture** forgets it. The picker stays available while Auto Cook Assist is on. It is disabled while Mass Cook is running (a mid-run retarget would abandon cooking stoves).
- **Auto Cook Assist watches every kind in the capture snapshot, and Mass Cook still cooks only the pinned menu.** The snapshot (`netCookScannedTargets`) is taken from the full cook-build scan before the menu prune. Assist keeps its own target objects, so turning assist on does not add clay stoves (or any other non-pinned kind) to `netCookTargets`. Relief and collect on a watched stove run only while Mass Cook does not own that dish (`PrepareInFlight`, `PrepareConfirmed`, phase 1/3/4, or phase 2 with a command stamp). An Idle stove in the mass-cook working set is free: Mass Cook may prepare on it. A non-Idle stove mass cook did not start is left to assist until it returns to Idle, including a dish started manually by the local player or by another player. There is no player filter; status is per burner.

#### Permanent Stove Memory (`Remember Stoves` toggle)

Reuse a captured stove set on every start **without re-scanning**, so you can run Mass Cook anywhere without standing in your homeland.

- Captured stoves live in the in-memory registry `netCookRegisteredTargets`. With the toggle **ON**, restore (`TryResolveNetCookContextsFromRegisteredCache`) bypasses the distance/position culls (`RemoveOutOfRangeNetCookTargets` skipped; missing world position no longer drops a stove) — cooking uses the stable `LevelObjectNetId`, not position. After a cook finishes, the cook context persists so the next start restores the **full** remembered set instead of cooking only the last stove.
- **Reset Capture** clears the registry (the "forget" action — use after switching homelands).
- The toggle is saved to config. The registry itself is **session-only**: view/lo netIds are reassigned across game restarts, so re-capture once per login.

### Puzzle

**Tab:** Features → **Puzzle** (`UguiShellFeaturesPuzzleSubIndex`). Source: `buddy/PuzzleNetFeature.cs`; UI in `buddy/HeartopiaComplete.UguiFeaturesPuzzleSnowContent.cs` (flat sand-sculpture-style layout: toggles, radius slider, status box, warehouse-move button).

#### Auto Puzzle

- **Toggle, off by default:** when on, scans unfinished jigsaw boards (`JigsawPuzzleComponent`) within the session **scan radius** (see below), picks the **nearest** to the local player, and runs the existing AuraMono join / lock / piece-move / bingo solver **one board at a time** (sequential — never two overlapping solves).
- After a board clears, **Auto Puzzle stays on** and looks for the next unfinished board in radius (status moves to a “looking for next” line instead of turning the toggle off).
- Piece lock / move / bingo are sent back-to-back with **no network settle delay** (one frame yield per piece only, so a large board does not hitch the player loop). Next-board / retry ticks are fixed (~0.15–0.25 s), not the old 0.12 s×N settle or 8 s retry.
- Fallback: if radius scan finds nothing, the mod can still capture from an already-open puzzle UI / interact focus (legacy path).
- Run-status line: `Solving...` / `Waiting for puzzle target...` / disabled, plus piece and send counts in the status box.

#### Auto-place puzzle from backpack

- **Independent toggle, off by default:** when there is **no** unfinished board within scan radius, places **one** unfinished puzzle box from the bag using the same generic `BuildPlaceData` + `SendBuildBatchOperation` path as sand base auto-place (`inFieldNetId`, put zone, local position **0.7 m** ahead of the player — shorter than sand’s 1.5 m). Only **EntityType 901** catalog boxes (`TableJigsawpuzzle` / `PuzzleIsUnfinishedBox`) — not finished display frames (902) or custom UGC (903).
- Throttled with attempt backoff like sand auto-place; pairs with Auto Puzzle so a placed board is picked up on the next solve tick.

#### Auto-collect finished puzzles

- **Independent toggle, off by default:** scans `JigsawPuzzleComponent` in radius; keeps **finished frames** (`isFinished == true` **or** `TableJigsawpuzzlefinisheds` / staticId 901xxx — EntityType **902** on the floor after solve) and the **mask-complete box** window (`IsJigsawPuzzleBoardFinished`). Skips only when `LevelEntityComponentData.ownerId` is readable and not self; unread owner still attempts the take. Takes via `CharacterProtocolManager.PoseDeleteBuild(boardNetId)` (same call vanilla `JigsawPuzzleGetCommand` uses). After Auto Puzzle clears a board: immediate `PoseDeleteBuild` on that netId (skipped if a prior take still owns `_optionType`), then a ~8 s pending poll that prefers it. If `PoseDeleteBuild` stays busy &gt;~2 s (missing `BuildOptionRespondEvent`), force-clears `CharacterProtocolManager._optionType` and retries. Auto Puzzle will not start the next board while a take is in flight / pending — otherwise Completed boards stack on the floor. Shows on the live status rail while on.

#### Suppress puzzle UI panels

- **Independent toggle, off by default:** swallows `JigsawPuzzleBeginEvent` and `JigsawPuzzleRewardShowEvent` (QuietPopups / EventCenter suppress-forward), so Join/complete do not open `JigsawPuzzleBeginStatusPanel` / `JigsawPuzzleRewardPanel`. Protocol Join/Lock/Move/Bingo still run. Session-only. Does not close a Reward panel that is already open — turn the toggle on **before** solving, or dismiss a stuck Reward with its exit button once.

#### Scan radius

- Slider **1–30 m**, default **3**, whole metres. Shared by solve / place / collect scans. **Session-only** — not written to `Config.xml` (resets on restart).

#### Move unfinished puzzles to backpack

- **Button** (not a toggle): scans **warehouse only** (`EStorageType` **2**), keeps stacks whose `staticId` is an unfinished **901** jigsaw box (`PuzzleIsUnfinishedBox`), skips locked stacks, sends to bag via chunked `BackpackProtocolManager.MoveBatchBackpackItems` (256 stacks/batch). Outcome string under the button and in `bugtopia.log`. Pinned warehouse enumeration (`TryEnumerateAuraMonoCollectionItems` + `FreeAuraMonoPins`).

#### Disable All

- Hotkey **Disable All** and turning **Auto Puzzle** off abort the live session: unlock held pieces, `LeaveJigsawPuzzle` (mod board + player `JigsawPuzzleStatus`), and `Character.ExitMode` when `currMode` is `GameJigsawPuzzleMode` — otherwise a mid-solve stop left Join active and blocked re-entry. `ForceStopPuzzleAuto` also clears Auto-place / Auto-collect.

### Pet Care

**Claim pet gifts** (`PetGiftFeature.cs`)

- One click claims the loaded owned pets that `TakePetGiftCommand` would offer right now, through `PetModule.TakeGift`, then stops.

**Pet Feed (`PetFeedFeature`)**

- Feed all visible cats or dogs in sequence.
- **Scan radius** slider (1-50 m, default **50** = old behaviour). Culls the world entity walk
  against `TryGetLocalPlayerPosition` **before** the per-entity component walk, so it is also a
  scan-cost win, and **before** the `seenPetNetIds` dedupe — which makes the rule *the radius
  culls strangers*: a culled owned pet is re-added by the `PetSystem.GetPetComponentDatas` pass
  (that source carries no position at all), a culled stranger's pet is in no such list and stays
  gone. Persisted (`petFeedScanRadiusMeters`); scan log reports `radius= outOfRange= noPos=`.
  With no player anchor the radius is not applied and the log says so.
- Cooldown between bulk feed runs.
- Per-pet single feed from UI list.
- Food list from `PetSystem.InitFoods` + `GetFoods()` (not a full-bag scan). `InitDogFoods` keeps rows with `TableDogfood.dogfood`; `InitCatFoods` keeps rows with `TableCatfood.catFood`. The picker shows only the open pet's species, so a dog does not see fish. With no per-pet choice, sorts by favorite rank, then **lowest fullness**, then **lowest star**, then `staticId`.
- Each owned pet remembers a food **type** (`staticId`), keyed by `breedId:eyeId:whiteId:sex` from the saved pet record. The choice does not pin a backpack stack. At feed time the mod takes that type's lowest-star stack. **Skip 5 star food** drops `starRate == 5` with no fallback. **Skip Rare Food** (persisted, default on) drops the same fish staticIds as animal troughs, and any item whose `TableEntity.rarity` is 5 (`TableData.GetEntity`). A pet with no choice still uses the favorite ranking, under both filters.

See [BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md#pet-feed-detail).

**Pet Play (`PetPlayFeature`)**

- **Auto Cat Play:** answers cat QTE prompts automatically.
- **Auto Dog Train:** handles dog training QTE flow.
- Independent toggles + hotkeys.

**Dog poop pickup (`PetPoopFeature.cs`) — part of Aura Farm, no switch of its own**

- Active whenever **Aura Farm** or the **foraging farm** is running: the aura already means
  "collect everything in reach", so droppings ride along. Pickup radius is fixed at **2 m**: the
  server only honours `Pickup` right next to the dropping (user-measured; a wider radius just burns
  the send budget).
- What a dropping is: Entity **7100 "Dog Poop"** (EntityType 44 `pickable`, ids 7100-7199,
  prefab `p_dogpoop_dogpoop001`). A networked ECS entity with `PickableComponent`
  (`XDT.Scene.Shared.Modules.Throwable`) that `ThrowableSyncSystem` turns into a DataCenter entity
  (`DynamicComponentData{staticId}` + `PickableComponentData{enablePick}`) rendered through BRG —
  so there is **no GameObject to find by name**; the feature scans the VIEW components instead:
  `Entities.GetComponents<XDTLevelAndEntity.Gameplay.Component.Pickable.PickableComponent>` every
  1 s (a handful of objects) and qualifies each NEW netId once through
  `DynamicComponent.StaticId` (thrown dog toys, Throwable 7000, also carry `PickableComponentData`
  and must not be picked up).
- Pickup = the manual path minus the cast: `PickupShitCommand` (InteractId 22) →
  `player.Cast(SwitchFurnitureArg type=20)` → `ThrowableProtocolManager.Pickup(netId)` →
  `PickupNetworkCommand`. The feature invokes the static `Pickup(uint)` directly (AuraMono,
  value-type arg by pointer), nearest dropping inside 2 m first, one send per 0.5 s, up to
  8 sends per netId 3 s apart (no minimum age: the first sends are ignored by the server for
  8-15 s, the dense retries land right after); a dropping that vanishes after a send counts as collected
  (verified live 2026-09-11: 18/18 collected on the first send in one session).
- `UITipEvent` 93683 (`PickupResult.BagNotEnough`) right after one of our sends pauses the
  feature for 60 s; tip 266 = a dropping expired (`PetPoopDisappearNetworkEvent`).
- Measured 2026-09-11: one send at 5.0 m went through, but in practice the server only honours
  `Pickup` within ~2 m (hence the fixed radius); a fresh dropping is **ignored for the first
  8-15 s** (sends at +0/+4/+8 s did nothing, +15 s collected) — covered by the 3 s retries; droppings appeared **every 5-15 min** with two pets on a walk, sometimes two
  within a minute when both dogs go (the server checks every `DogConst.DefaultCheckCooldown` =
  300 s, but not every check produces one). Unknown: whether another player's dog's poop is
  pickable (`AllowedNetId`) — six refused sends and the netId is left alone, with a `[PetPoop]` log line.
- No targeted event exists for "a pickable appeared" (`DataCreated<T>` is a nested generic,
  `EntityCreateEvent` fires for everything) — hence the throttled scan.
- **Walk to Nodes targets droppings first, when Dog Poop is selected on the radar.** A dropping the
  scan can see is the walker's next target — ahead of every priority row (`node:poop`, dwell label
  `Dog Poop`) — only while Radar → Misc → Dog Poop (`showPetPoopRadar`) is on. The dwell ends when the dropping's netId leaves the scan (25 s cap for the server's 8-15 s
  grace); an unreachable or stubborn dropping is parked for 5 minutes and never teleported to. See
  [WALK_TO_NODES_RULES.md](./WALK_TO_NODES_RULES.md) 0.4-poop and [FARM_WALK_TO_NODE.md](./FARM_WALK_TO_NODE.md) §7b.
- Same scan feeds the **Radar → Misc → Dog Poop** category (below).

**My Pets (per-pet Play / Wash / Pet)**

- `Show My Pets` lists owned cats/dogs (PetFeed scan, `IsMine` only) with live energy (vitality) / food (fullness) / growth (chemistry) from `PetSystem.GetPetComponentData`; per-row message shows detailed session progress.
- **Play** — cat: protocol-only headless tease session (`MeowProtocolManager.BeginTease`, no game mode → no status panels; instant QTE answers via the event hook; `CatPlayExitForUiEvent`/`CatPlayPromoteForUiEvent` suppress-forwarded while active; Stop cancels silently via `CancelTease`); dog: headless training (`PrepareTease` → `BeginTease(learningId)`), picking the first **unfinished** learning motion, else the first unlocked one (`PetSystem.GetMotionDatas` + `TableDogLearningMotion.unlockGrowth`). Dog rounds are answered ONLY after the per-netId `TeaseDogPlayEvent` (+0.5 s) — the same answer-window signal `DogPlayStatusPanel` uses; the performance motion syncs seconds earlier, so motion-based timing bounces off the closed window. Choice = shared resolver core `TryResolveDogQteChoiceForLearning` (dog motion vs table motion / requireLearningId), also used by Auto Dog Train. `[PetPlay][dog]` trace lines log every server event / motion change / send while a dog session runs.
- **Energy** — per-row button feeding ONE energy snack. These are **not foods**: `PetSystem` sorts hobby-tool items (`TableDogfooditem.isHobbyTool` / `TableCatfooditem.catHobbyTool` — Energy Dog Food / Energy Fish Jerky) into a separate `_toolItems` list behind `GetTools()`, which neither Feed All nor the food dropdown ever sees; `InitFoods(entityType)` scans **backpack and warehouse**. Sends `PrepareFeed` → `BeginFeed(netId, [], toolNetId)` — empty foods list, item in the `HobbyToolNetId` slot — then waits for the `Energy increased` tip (259), with a 1 Hz vitality poll and an 18 s timeout as backstops. Picks the **weakest** available snack so stronger ones are conserved. Greyed out at full vitality (`baseMaxVitalityPoint` from `TableKittyThemes`/`TableDogThemes` — the same cap `CatFeedPanel` gates its tool slot on, toast 10133); the stats line shows `energy N/max` so a greyed button explains itself. Joins `TryGetPetCareBusyLabel` (so it blocks and is blocked by Play/Wash/train loop) but **not** `IsPetCareEntryActiveSession` — no `Stop` button, since the feed always ends on its own.
- **Wash** — headless bath loop: `PetBathinghBegin` → `PetBathingRoundStart` per round driven by `PetBathClickResultClientEvent` / `PetBathRoundEndClientEvent`; no `PetBathPanel`.
- **Pet** — headless `Pet(uint)` for that owned pet. One session at a time. No Stop. Hungry (fullness 0) blocks the send. The row waits for the end event.
- **Pet all dogs** / **Pet all cats** — walk the current My Pets list of that species, one `Pet(uint)` at a time. Hungry pets (fullness 0) are skipped and not sent. Stop only drops the pets not yet sent; the in-flight pet still runs until the server ends it.
- Pre-checks mirror the game's interact gates: hungry (fullness 0), dog energy (`vitality < TableDogThemes.teaseVitalityPointDecrease`); server rejections map to row messages ("already clean", "no stamina", "only at home", …).
- **Train until all learned (+energy food)** toggle: with it on, Play runs a loop — repeat headless sessions until every unlocked action is learned; when the pet is hungry/out of energy it auto-feeds the ENERGY item (the feed "hobby tool": `TableDogfooditem.isHobbyTool` / `TableCatfooditem.catHobbyTool` — Energy Dog Food / Energy Fish Jerky) via `BeginFeed`'s `HobbyToolNetId` slot, then continues. Stops when done, when energy food runs out, after 3 fruitless feeds/failed sessions, or via the row `Stop`.
- **Keep training while energy food remains** (session-only, directly under that toggle): Play arms the same loop while this checkbox is on, even when "Train until all learned" is off. The loop keeps starting headless sessions until the energy-snack scan finds none left in the backpack or warehouse. Turning the checkbox off lets the current headless session run to its server end and then stops the loop without starting another.
- One headless session at a time; the active pet's row shows `Stop`. `PetTeaseBeginResultEvent` is suppressed during dog sessions so `TrackingDogPlay` never opens the result panel.

---

## Radar Tab

### Core radar

- Scans world for configured resource prefabs / markers.
- Categories: mushrooms (incl. truffle), berries, stones, ores, trees (apple, mandarin, rare), fish shadows, meteors, misc event resources.
- **Events** discovers festival gather nodes from the live tables instead of a fixed pair of toggles.
  A node is a candidate when `Dynamicbush` joins `AdvCollect` with `itemTypeId > 1042` (that drops the
  permanent mushrooms `130001–130018`). It is shown while its battle-pass `unlockDateId` window contains
  the game clock. Tasks loaded for that window also stay up when their own `DuringPeriod` is still open:
  loot bushes (`CollectItem` joined to the gather prefab stem, puzzle `_dynamicBushType == 4` dropped)
  and the hollow-tree shape (`treehole` / `perch` plus a task description that mentions 空心 or 翻找).
  When the window ends the row disappears and Aura Farm stops treating it as a bush. Enabled rows
  are saved in `RadarConfigData.eventGatherRadarEnabledIds` and restored on launch.
  Honey Mushroom and Hollow Tree keep those English labels so foraging filters still match them.
  Implementation: `HeartopiaComplete.EventGatherProvider.cs`.
- **Events → Roly-Poly Acorn** (`showRolyPolyAcornRadar`) — while Date **10444** is live, marks every
  unphotographed, currently photographable Roly-Poly (entities **303088–303103**). A color stays
  marked only when that day's unlock period is live and `GetTaskState(1106501+i) == Accepted`.
  Positions come from a pinned `FurnitureBaseComponent` scan (`OwnerId` 0), then the session cache,
  then `MapEntityPointsAsset` `mapPosId` **10573–10588**. ESP label **Roly-Poly Acorn**; on the game
  map each color is a **Furniture**-route track with that entity staticId, ignoring radar distance
  and the nearest-N cap. The row hides when Date 10444 ends. Saved in
  `RadarConfigData.showRolyPolyAcornRadar`. Source: `RolyPolyPhotoMarkerFeature.cs`.
- **Events → Santa's Trail** (`showSantaTrailRadar`) — while Date **50284** is live and activity
  **1160** is alive, marks the current unphotographed Wall-Climbing Santa (entities **520830–520832**).
  The marker stays only when `TryGetPhotoCheckinTarget(1160)` succeeds and
  `CompletedCount <= CurrentTargetIndex`. Positions come from `ClientLocalEntityManager`
  `_entityNetIdDic[mapResourceId]` (**11446–11453**), then the session cache, then
  `MapEntityPointsAsset` `mapPosId` **10604–10611**. ESP label **Santa's Trail**; on the game map
  the Santa is a **Furniture**-route track with that entity staticId, ignoring radar distance and
  the nearest-N cap. The row hides when Date 50284 ends or 1160 is no longer alive. Saved in
  `RadarConfigData.showSantaTrailRadar`. Source: `SantaPhotoMarkerFeature.cs`.
- **Misc → Dog Poop** — pet droppings (Entity 7100). Not a prefab scan: markers come from the
  `PickableComponent` view scan in `PetPoopFeature.cs` (see Pet Care → Dog poop pickup),
  keyed by netId, named `PetPoopMarker_<netId>` so the radar's per-scan child sweep keeps them.
  ESP label "Dog Poop" (code DP, brown), icon `ui_item_normal_p_dogpoop_dogpoop001`; on the game
  map it is a pinned NormalItem (Furniture-route) marker with the same icon, big map included.
- **Misc → Repair Kits** (`showRepairKitRadar`) — all streamed **ToolRestorer** view entities
  (Entity **1750** / **1751** / **1752**). Not a prefab scan: one pinned
  `GetComponents<ToolRestorerComponent>` pass when the toggle turns on, then rescan on
  `ToolRestorerEvent` and `ToolRestoreDestroyEvent`; a **`CmdRemoveRestorer`** Mono
  `NativeDetour` drops the marker as soon as the server removes the entity (no extra
  EventCenter hook for despawn). Markers are keyed by netId (`RepairKitMarker_<netId>`).
  ESP label **Repair Kit** (code RK, cyan); on the game map each kit is a **Furniture**-route
  track with that kit's **staticId** (NormalItem icon). Saved in `RadarConfigData.showRepairKitRadar`.
  **Stream-limited** — only kits loaded
  around the player appear. Source: `RepairKitRadarFeature.cs`.
- **Misc → Repair Kit Aura** (`showRepairKitAuraRadius`) — world **`LineRenderer`** ground ring
  at **r = 5 m** (matches in-game **Tool Restore** buff range, ids **701–706** /
  `BuffConfig.range`). Independent of radar **Markers** and of the resource-farm **Ground
  Ring**; can stay on without **Repair Kits** (the snapshot scan still runs while either
  toggle is on). Saved in `RadarConfigData.showRepairKitAuraRadius`. Source: `RepairKitRadarFeature.cs`.
- **Daily** group — **Oak-Oak** and **Flawless Fluorite**, the two daily-roaming advanced
  collectables (their own group: single objects that move every game day at 06:00, not a resource
  family). The server picks the spot and the client has no data that predicts it, so they are found
  by scanning the live advanced-collectable view components as soon as the object streams in; a
  marker that reads as on-cooldown means today's harvest is already done. Once found, the position
  is remembered for the session and its marker ignores the Max-distance slider, so walking away
  does not hide it. One "located" toast per world session. Range cannot be extended — see
  [DECOMPILED_SOURCE_MAP.md](DECOMPILED_SOURCE_MAP.md).
- **Daily → Gift Animals** — visiting wild animals that carry a gift (`WildAnimalVisitGiftFeature.cs`).
  `GetComponents<WildAnimalComponent>` every 2 s, and an animal counts only while the game's own
  `WildAnimalProtocolManager.HaveGift(EcsEntity)` says so, so the per-day (3) and per-animal (1)
  visit-gift limits are already applied. Markers are keyed by netId (`WildGiftAnimalMarker_<netId>`)
  and move with the animal. Icon = the game's own animal paw `ui_dynamic_hud_map_mark_animalgroup`
  (Map atlas): on the game map a `TrackType.Animal` (23) track draws it natively (big map via the
  `IsSameType` widening), and the ESP tag (code GA, pink) crops it out of the loaded `SpriteAtlas`
  (`TryGetRadarIconFromSpriteAtlas`). Only animals streamed in around the player can be seen.
- Toggle per category; select all / clear all. Main-tab category checkboxes (all `show*Radar` flags)
  persist in `RadarConfigData` through the same debounced save as Settings / Filter.
- **Filter** sub-tab — icon grids of known insects and birds. An empty selection shows and
  collects every species. A selection is an allow-list: Radar markers for that category, and
  Insect Farm / Bird Farm (including Combined Farm), keep only those species. A pendant prefab
  (`p_bird_bird119_pendant`) resolves to the same species as the plain prefab, so a selected
  long-tailed tit still gets a marker. Saved in
  `RadarConfigData` (`insectSpeciesFilter`, `birdSpeciesFilter`). Settings → Reset Defaults
  does not clear it. While a list is non-empty the status overlay shows `Birds` / `Insects`
  with `N filtered`; each row has a checkbox on Settings → Status Overlay.
  Insects and Birds each have their own row of three secondary buttons under the search box:
  **Unopened**, **Under 5 Stars**, and either **Not Catching Master** or **Not Photo Master**.
  The bird label is the photography rank (`拍摄精通`), not the insect rank. A click replaces that
  tab's allow-list. Clear still means show all. Search only filters the grid. Unopened is
  pictorial state NotGet. Under 5 Stars is Got and `GetStarRate() < 5` (birds use
  `PictorialBird.GetStarRate`, which reads `maxScore`; the bird `_starRate` field stays 0).
  Not master is an open certification whose `GetCount()` is below the rank-4 threshold
  (insect types 8001/8002 = 1200, 8003 = 720, 8004 = 480, 8005 = 300; bird types 7001/7002 = 2400,
  7003 = 1440, 7004 = 1080, 7005 = 600). Species with `openCertification = 0` have no master
  rank, so Not Master always selects them.
  Hidden book ids 51305, 51406, 51503 and 63001 are excluded from the quick sets. A predicate
  that matches nothing is stored as the sentinel id 1 in the existing list, so the allow-list
  stays restrictive and the summary shows `0 selected`.
  **Under 5 Stars** and **Not Catching Master** / **Not Photo Master** stay live after a click:
  each pictorial change triggers a full re-sync of that tab's allow-list (adds and removes species)
  until the user hits Clear, **Unopened**, or toggles an individual species card — those actions
  drop live mode. The active mode is persisted in `RadarConfigData` and resumes on restart without
  another click; the matching quick button stays lit. **Unopened** remains one-shot (no live mode).
  An empty live re-sync keeps the sentinel id 1 and `0 selected`. Main-tab Insect/Bird radar
  toggles are never auto-cleared by live mode.
  Species whose **spawn window is currently closed** do not appear in the grid: the calendar
  month mask (`appearMonth`) and the festival window — read as the game's own verdict
  (`PictorialBase` season type: not-open / past / resurface-weeks via the encyclopedia unlock
  condition). The in-day schedule does not hide cells. Quick buttons never select month-closed
  or festival-closed ids. The saved allow-list is never rewritten by this: a selected but
  currently closed species stays in the settings and in `N filtered`, only its cell is hidden,
  and it reappears highlighted when the window opens again. Everything fails open — if the game
  tables or the season verdict cannot be read, the list shows every species as before.
  Implementation: `HeartopiaComplete.RadarSpawnGate.cs`, plan
  [2026-11-01-radar-filter-spawn-expiry.md](plans/2026-11-01-radar-filter-spawn-expiry.md).
  **Day period (not applied; later feature).** `TableBird` / `TableInsect.timePeriod` is still
  stored on each catalog entry as `TimePeriodMask` (`1 << periodId`, ids 1..4). The current
  period is the game clock hour against `GameConfig.dayTimePeriods` (the `TimeExtension.GetTimePeriod`
  ring). Live config 2026-11-16: id 1 begins at hour 6, id 2 at 12, id 3 at 18, id 4 at 0, each
  running until the next begin (id 4 is 0–6). Example: Mother-of-Pearl `51119` has mask `18`
  (periods 1 and 4 only) and used to disappear from the grid during period 2 while the summary
  still counted it.
- Max distance slider (25–1000 m, default 75 m).
- Marker styles: **Default** (icon markers) or **Simple Text**.
- Force refresh scan button.

### Resource Visual ESP

Overlay drawn on top of game view for radar markers:

| Setting | Description |
|---------|-------------|
| Enable/disable | Tied to radar config |
| Style | Beacon, Card, Minimal |
| Show distance | On-screen distance label |
| Connector line | Line from marker to screen edge |
| Offscreen indicators | Arrows for off-camera targets |
| Scale / opacity | Visual tuning |
| Max markers | Cap (default 120) |

Uses embedded tree icons for some marker types.

### Game map display ("Game" mode)

Native in-game markers instead of (or alongside) the ESP overlay — see [RADAR_GAME_MAP.md](RADAR_GAME_MAP.md).

| Setting | Description |
|---------|-------------|
| ESP Overlay / Game Map | Route selected resources to the screen overlay or to the native map |
| Map Markers (nearest) | Cap on how many nearest resources are tracked (1–30, default 5) |
| Show on big map | Also place markers on the big map (default **off**; on adds the game's tracked rectangle frame) |

Settings UI: under **Resource Display**, **ESP Overlay** and **Game Map** are mutually exclusive cards — Game Map mode hides the Visual ESP card and shows a Game Map card (Map Markers + Show on big map); ESP Overlay mode does the reverse.

The former **Player Avatars (all)** row moved to Features → Main on 2026-07-30 and was split there into
independent **Player Avatars (all)** and **Player Names (all)** toggles. Radar → Settings' **Reset Defaults**
no longer touches either.

- Per-resource native icons (timber/stone/bamboo/fruit/mushroom), rare tiers (e.g. Rare Timber), players' native pin, Bird/Fish/Insect category icons.
- Shows on the minimap + in-world tracking pointers; big map is opt-in.
- **Meteors** reach the big map too (with their Starfall Shard icon). They have no collectable-atlas sprite,
  so this needs a detour that lets their item-icon track drive a map spot — see
  [RADAR_GAME_MAP.md](RADAR_GAME_MAP.md#meteors-on-the-big-map--the-issametype-widening).
- Cooldown/depleted resources are hidden (authoritative via `CollectableObjectComponent.inCold`).

### Priority locations

Weighted preference for specific forage types when multiple markers compete (fiddlehead, tall mustard, burdock, mustard greens).

---

## Teleport Tab

- **Preset lists:** home, animal care, NPCs (runtime cache), fast travel, events, houses.
- **Custom teleports:** add current position, name entry, persist to unified config.
- **Use Game Teleport** (Self → Main, default on, `ModTeleportFeature.cs`, red `!` while off): on uses the game warp (`EntityHelper.AutoMoveTransfer` / `TransferAndLookAtForEditor`) plus the short skeleton settle. Off skips those methods and pins the local player with two embedded-Mono `NativeDetour`s. Foot noclip keeps hovering from the destination: the entity is written before the hover reseeds, and there is no settle and no pin while foot noclip is on and the instant-teleport field hold is off. The field-load hold is the only time the pin freezes noclip — foot integration is suspended while the hold is active, and the frame the hold ends clears the hover seed.
- **Interpolate Teleport Jumps** (Self → Main, directly under Use Game Teleport, hidden while that switch is on, default off, red `!` while on): when it is on, a foot teleport whose straight-line distance is longer than the jump slider is a sequence of hops. Each hop is at most the slider length, the first hop is immediate, and the delay slider is the pause between hops. **Teleport Jump** is 1–45 m in whole metres (default 15). **Teleport Jump Delay** is 0.1–5 s in tenths (default 0.5). A hop is capped at 45 m because a faster move of about 50 m makes the server delete the player. Off keeps a single warp.
- NPC list rebuilt from game data when available.

---

## Bag / Warehouse

- Scans **Bag** or **Warehouse** through `BackPackSystem.GetAllItem` (AuraMono), one row per `netId` stack.
- Grid sorted by **display name** (A→Z); user picks stacks (no auto “cheapest” picker).
- Transfer sends `BackpackProtocolManager.MoveBatchBackpackItems` (`BatchMoveNetworkCommand`, max 256 stacks per request; mod chunks larger batches).
- Direction: Bag → Warehouse (`targetStorageType = 2`), Warehouse → Bag (`targetStorageType = 1`).
- Does **not** require opening the in-game bag, warehouse tab, or multi-select UI.
- Optional **Multi** mode: click stacks to build a batch, set quantity, then **Transfer**.
- Locked stacks are shown but skipped on send.
- **Warehouse Anywhere:** while the game bag UI is open, unlocks the **full** bag/warehouse page away from home: warehouse tab, single-item move, long-press multi-select and the multi-select panel with the full-stack toggle (scoped `IsPlayerInHomeLand` spoof active only while the bag is open and visible; does not move items by itself). Open and close follow the bag panel events; the tab unlock runs once when the bag reaches Opened. The first click uses the refreshed `ViewData.inHomeland` cache written after the spoof turns on.

Full pipeline: [BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md#bag--warehouse-transfer-detail).

---

## New Features — Animal Care & Daily Quests

### Wild animal feed (`WildAnimalFeedFeature`)

- Scans **backpack** via `GetAllItem`; matches food allowed for the animal **group** (fullness table per `staticId` + star).
- **Skip 5 Star Food** (default on): never uses 5★ food. This, Skip Rare Food, Skip Egg and Prefer Simple Food are saved in the config.
- **Skip Rare Food** (default on): never uses the 31 fish that cannot be caught in sunny weather (rain/snow and/or rainbow only) — `WildAnimalFeedRareFishStaticIds`, generated with `tools/HeartopiaTables/conditional_spawns.py --weather-not 1` — and never uses an item whose `TableEntity.rarity` is 5.
- **Prefer Simple Food** (default on): feeds the group's first remaining `TableAnimalGroup.favoriteFood` after Skip filters, then the next favorite, and so on. If Prefer Favorite Food is off, favorite foods are used only when no other allowed food remains.
- With Prefer Simple Food off, picks food with highest score: bond EXP (favorites weighted) + fullness contribution.
- Manual **Feed**; separate from daily quests.

### Wild animal gifts (`WildAnimalGiftFeature`)

- **Claim All Wild Gifts** (Animal Care tab): collects pending gift `netId`s from loaded ECS entities, then calls `AnimalProtocolManager.TakeGift` per target (~0.45 s between claims).
- **Pending count:** `WildAnimalProtocolManager.HaveGift()` → `IWildAnimalService.HaveGift()` (AuraMono) returns `AnimalGroup` ids with red-dot gifts.
- **Target discovery (AuraMono only):** entity scan over `TryEnumerateAuraMonoLoadedEntityObjects` — for each `netId`, `AnimalProtocolManager.GetNetworkEntity`, then:
  - **Gift boxes:** `AnimalUtil.IsGiftBox` + `AnimalUtil.GetGroup` must match a pending group.
  - **Animal-carried gifts:** `WildAnimalProtocolManager.HaveGift(EcsEntity)` + `AnimalUtil.GetGroup` in pending groups.
- **Claim:** `AnimalProtocolManager.TakeGift(uint)` → `AnimalGiftTakeNetworkCommand`.
- Does **not** use managed `EcsService.TryGet<IWildAnimalService>`, `DataCenter.TryGetComponentData`, or level-object scan (those paths fail or are redundant under BepInEx).
- Details, logs, troubleshooting: [BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md#wild-animal-gifts-detail).
- ⚠️ **Visit gifts are not gift boxes.** A visiting animal carries `AnimalGiftComponent{Type=Visit}` on
  its own entity with no gift-box entity at all, and `HaveGift()` (the gift-box group list) does not
  list it — so **Claim All** stops at "no wild gifts available" and never reaches it (live, 2026-09-14).

### Auto-claim visiting animal gifts (`WildAnimalVisitGiftFeature`)

- Checkbox under **Claim All Wild Gifts** (Animal Care), available to everyone (out of beta 2026-09-17); saved in
  Config.xml (`wildAnimalAutoClaimVisitGifts`).
- Shares the Gift Animals radar scan; for each animal with a claimable gift it calls
  `AnimalProtocolManager.TakeGift(netId)` — up to 3 sends per animal, 10 s apart, 0.5 s between sends,
  never while Claim All is running. No distance limit of its own: the command carries no position, and a
  claim from **36.7 m** was accepted in the live test (the gift flag cleared and the reward reached the
  bag). Whether the server records the distance is unknown.
- Log tag `[WildVisitGift]`: `+ gift animal`, `TakeGift(netId) attempt N dist=…`, `claimed netId=…`,
  session totals on disable. Live status row "Auto-claim Animal Gifts".

### Daily Quests

| Control | Purpose |
|---------|---------|
| **Auto submit items** | For orders in **CanSubmit** state, builds `List<ItemNetPair>` on game Mono and calls `ClientSubmitTaskItem` / `ClientSubmitNpcTaskItem`. |
| **Skip 5 Star Items** | Excludes 5★ stacks from submission (saved in config). |
| **Skip Furniture** | Auto submit leaves furniture requests alone — orders whose target is `ItemTag[20]` (EntityTag "Furniture"; daily orders 8010911–8010951 / 8020611–8020651). Saved in config, default off. |
| **Submit Furniture...** | Opens the game's own item-selection panel (`NewSubmitItemPanel.Open`, NpcSubmit mode) for the furniture order in CanSubmit state, so the player picks which pieces to hand over. Shown only while such an order exists: re-checked on `TaskStateChanged` for a furniture task, after any submit, on world change, and every 30 s while the page is open (the daily reset removes orders without a state event). |

**Submit Furniture... — how the confirm is completed** (`DailyQuestFurnitureSubmitFeature.cs`): opened
outside the NPC dialogue, the panel's Submit only dispatches `SubmitItemDialogueEvent { callback }` and
nobody runs the callback. The mod hooks that event (lazily, on first use — one hook slot), treats a
non-null callback as "Submit pressed" (Cancel sends it null), reads the selection off the pinned panel
(`_slotDisplayDatas[].submitItem`, netId → count) and sends it through the same validated
`ClientSubmitTaskItem` path auto submit uses. Log tag `[DailyFurniture]`.

**Item selection (auto submit):**

1. Enumerate **backpack + warehouse** (`EStorageType` 1 and 2).
2. Match targets via `CheckSubmitItems` (all targets) and `CheckSubmitItem`; honor `quality` on target rows.
3. Sort matches: **lowest sell price**, then **lowest star**.
4. Fill `needNum` from cheapest stacks; skip locked and (optional) 5★.

Does **not** use `AutoSubmitNpcTaskItem` success alone — that only opens NPC dialogue in vanilla UI.

**Puzzle sign** (the activity-center panel `LittlePonySignWidget`, including Little Pony 2026): **Claim Puzzle Sign**
on the Daily Claims card, **Claim All Daily**, and **Auto-Claim Rewards**. The click on a covered piece is
`OperationActivityProtocolMananger.UncoverPuzzle(activityId, index)` while `PuzzleCheckinComponent.RemainCount > 0`
and bit `index` of `PictureStatusBits` is clear. Piece count is the `TablePuzzlePiecess` row count for that
activity. The reward line is `ReceiveReward`, sent for `WaitClaim` nodes after the uncovers; auto-claim
re-arms the sign-in sweep on `PuzzleCheckinChangedEvent` so those nodes are taken once the server writes them.

**Friendship Fire** (Little Pony Harmony Restored panel `ActivityLittlePonyFriendShipFlamePanel`,
activity 1154): commission + duo gift boxes on **Claim All Daily** and **Auto-Claim Rewards**. The panel
sends `ClaimFriendshipFireCommissionRewardNetworkCommand{ActivityId, IsDuoActionReward}`; auto-claim
arms on `DataUpdated`/`DataCreated` of `FriendshipFireActivityComponent` and walks lit
`RedPointEnum.ChildActivity` nodes whose id is in `TableFriendshipFireConfigs`. Contribution milestones
on the bottom bar stay on the normal `ReceiveReward` / WaitClaim activity sweep.

**Harvest of Gratitude** (PaidResource grouped progress bar, live/table id 1156): **Auto-Claim Rewards**
takes Open-stage nodes that are `WaitClaim` and not `IsRequestPending`. Discovery walks
`TableActivityInfos` rows whose `activityTypeEnum` is `ActiveMissionActivity` and `activityWidget` is
`PaidResourceActivityWidget` (`PaidResourceGroupedTableSource.IsConfiguredEntry`); 1156 is the fallback
if that table walk fails. The claim is `IPaidResourceStageSource.TryRequestNodeReward(stageIndex, nodeIndex)`
on the live `PaidResourceStageSystem` source — the same path as the panel click, which fills
`GroupedMissionClaimCommand` internally. `ReceiveReward` is not sent for these entries. Auto-claim arms
on world-ready, on `RefreshActivityTasks`, and on `Event<GroupedMissionSnapshotEvent>`. **Claim All Daily**
is unchanged. Phase quests 7000700–7000717 stay on the existing CanSubmit activity-mission submit.

**Santa's Trail** (SequentialPhotoCheckin, activity 1160): photographing the current Santa is automatic
(`CompletePhotoCheckinCommand` on the vanilla photo path). Progress rewards **237–244** stay `WaitClaim`
until claimed on the event page. **Auto-Claim Rewards** takes those nodes through
`DailyClaimsAutoClaimActivity(1160)` → `ReceiveReward`. Auto-claim arms on world-ready, on
`UpdateActivityNodesProgress` when `activityId` is 1160, and on `UpdateActivityNodesState` (payload 0;
the drain still filters 1160). **Claim All Daily** already ReceiveRewards WaitClaim on alive ids,
including 1160.

When **Auto-Claim Rewards** is on, every CanSubmit Whimsy Resort Business Goal (`TaskSystem.IsSimulationGoalTask`, `SimulationTaskChain` category 0) is submitted through `SubmitGameTaskNetworkCommand.GameTaskId`.

Details and troubleshooting: [BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md#daily-quests-detail).

---

## New Features — Pictures (ScreenCapture)

Decrypts `persistentDataPath/ScreenCapture` to `%LocalLow%/Bugtopia/ScreenCaptureDecrypted` (AES, same as game `EncryptUtil`). A folder left at `persistentDataPath/ScreenCaptureDecrypted` is moved there on the first open. **Encrypt changed** re-imports only files whose plain SHA256 differs from `.bugtopia-manifest.json`.

**Draw** files are palette index maps (`TextureFormat.R8`), not normal photos. On decrypt:

- `Draw/{id}_{w}_{h}.png` — colored RGBA preview (editable)
- `Draw/.index/{id}_{w}_{h}.png` — original index PNG for lossless roundtrip

Palette comes from the in-game `drawing_lut` texture (128 colors; cached as `ScreenCaptureDecrypted/.drawing_color_lut.png`). Edited colors outside the palette are quantized to the nearest entry on re-encrypt.

**Upload edited drawing to the server** (open the drawing at your easel first): **Extract open drawing** dumps the live canvas to `ScreenCaptureDecrypted/drawing.png`; **Show drawing.png** selects that file in Explorer; edit it; **Upload drawing.png** pushes the pixels to the server (DrawBoard protocol) and refreshes the in-game preview/thumbnail. This is server-authoritative — editing the local cache alone does **not** change the drawing in-game. A drawing with more than 256 colour runs goes out in chunks of 256 runs, one command per second (fixed values — the budget and delay sliders were removed 2026-09-29).

**Album photo** (open the photo in the album detail view first): **Extract open photo** writes `ScreenCaptureDecrypted/photo.png` from the largest encrypted cache file for that id (`1920×1080` when the local capture saved it, otherwise `1564×880`) and records the id and size in `photo.id`. **Show photo.png** selects that file in Explorer. **Upload photo.png** rebuilds the encrypted album jpgs from that PNG — `1920×1080` only when the edit is already that size, plus `1564×880`, `512×288` (the album grid) and `256×144` — then calls `PhotoSystem.SetFavourite`. The server image is still the one 1564×880 PNG. Upload refuses an already-liked photo, because that call deletes it. A 1564 source is never upscaled to 1920. `photo.png` is not part of the Pictures decrypt manifest. The open album grid keeps its decoded texture until the album is opened again.

CLI parity: `tools/screen_capture_crypto.py` (`decrypt` / `encrypt-changed` / `decode-draw` / `encode-draw`; `pip install pycryptodome pillow`). Palette files: `tools/gen_drawing_palette.py`.

**Full technical reference (types, AuraMono access, protocol): [DRAW_TECHNICAL.md](./DRAW_TECHNICAL.md).**

### UGC Texture Cache (Self → Game LOD, under Furniture & Buildings)

Fixes photo frames / movie screens / custom-photo furniture (jigsaw puzzles, display shelves, decals — anything carrying a UGC photo from another player) rendering **blank/white**. Root cause chain: every one of those surfaces routes through one chokepoint — `XDTViewBase.Loader.DownLoadTexture2dAdvancedLoader` (confirmed call sites: `PhotoFrameComponent`, `MovieScreenComponent`, `UGCPhotoComponent`, `BrgDisplayComponent`) — which checks `XDTBaseService.Services.Cache.LocalTextureCacheService`'s on-disk LRU cache before falling back to an OBS cloud download. Three of its pools (`Limit/`, `Announcement/`, `Draw/`) are hardcoded to **100 entries** (`LocalTextureCacheService.OnCreate() → Init(100)`; `Photo/`/`Head/`/`NoBgPhoto/` are effectively unbounded at 100000) — evicting the LRU tail **deletes the file on disk**, so a town with 100+ distinct UGC photos churns through re-downloads, and any hiccup during that leaves a permanently blank texture until the next successful fetch. This is a real, confirmed bug, but **not the whole story** — see below.

| Control | Mechanism |
|---------|-----------|
| **Purge Texture Cache** | Deletes every file under `ScreenCapture`'s `Photo/`, `Head/`, `Limit/`, `Announcement/`, `NoBgPhoto/` (pure re-downloadable caches of other players' content — clears corrupted/stuck files). Coroutine-driven, yields every 200 files. Deliberately excludes `Draw/` (owned by the Pictures decrypt/upload workflow) and `ScreenCaptureDecrypted` |
| **Raise cache capacity** toggle + slider (100–2000, default 500) | AuraMono field write: `LRUPool<T,T1>.capacity` is a plain private `int` compared against `size` in `Put()` — not baked into a fixed-size array — so raising it is one field write via `Managers`-independent static fields `LocalTextureCacheService._texture2dCacheManagerForLimited/Announcement/Draw` → `._lruPool` → `.capacity`. **Verified every ~5s**, not fire-and-forget; reverts to the game's own default (100) when switched off |

**This card lives next to "Extend furniture draw distance" because that setting is what actually caused the blank textures** — and the real mechanism turned out to have nothing to do with this cache at all:

> **`PhotoFrameComponent.PhotoLodDis` is a hardcoded `{100f, 100f, 100f}`**, and `Tick()` calls `DownLoadTexture2dAdvancedLoader.Create(...)` **only** while the player is within that radius (`_lodDisSqr`, cached per-spawn in `OnSpawned`). Vanilla furniture streaming (`RenderLoadConfig.LoadDis = [80,30,30,24]`; photo frames/screens/display items are ordinary furniture = tier 2/3) spawns them only within **24-30 m** — far inside that 100 m gate, so it never binds. The game's design silently assumes *furniture-spawn-radius ≪ photo-request-radius*. Extending furniture draw distance **inverts** that: one distance for all four tiers with the slider clamped 100..9999, and the voxel streamer expands in square *rings* (Chebyshev), so box corners reach ≈`dist × √2` while the photo gate stays a 100 m *sphere*. Every frame spawned in that shell is visible but **never requests its texture** → renders white. No slider value avoids it (minimum 100 ≥ gate 100), which is exactly why only switching the feature off worked.

This also explains why purge, raising the LRU to 2000, and un-scaling the per-frame load pacing all failed: the request was never even issued, so it was never a cache-capacity or throughput problem. Fixed in `TryGameLodSetPhotoRequestDistance` (`GameLodFeature.cs`): `PhotoLodDis` is `public static readonly float[]` — the *reference* is readonly, the *contents* are not — so the mod writes its elements via `mono_array_addr_with_size` (pinned; resolved by fully-qualified name, since an unrelated empty-bodied `PhotoFrameComponent` stub also exists under `...Component.GuiChar`). Apply writes `furnitureDistance × 1.75` (ring-corner margin so the request sphere always contains the spawn box); revert restores 100. Because `_lodDisSqr` is cached at `OnSpawned`, it affects frames spawned *after* the write — precisely the distant ones that were blank.

Two related facts found in the same investigation, worth knowing when tuning this page: **"Max objects" counts *distinct* `staticId`s, not instances** (`LoaderManager.furniturenNumMap` is keyed by staticId, `currentNum = .Count`, and tier-0 bypasses the cap), so lowering it barely reduces how much furniture is resident — distance is the real lever. And the game's UGC photo pipeline has **no retry and no timeout** for world furniture (`OnLoadFailed` only logs; every world-furniture `Create` uses the default `timeout = -1f`, which skips the timeout check entirely), so any load that does fail stays blank until that object respawns.

A third control — a `NativeDetour` on `DownLoadTexture2dAdvancedLoader.OnDownLoadFailed` that logged each failing load — was tried and **retired 2026-07-26** after it crashed the game on three separate live hits (WER dumps), each immediately after its own log line printed. This matches a documented prior failure mode for this exact technique (detouring a `mono_compile_method` JIT entry — see `auramono-native-hook-and-settings-gotchas` project memory: the same approach already hard-crashed `InstrumentPanel.OnStart/OnStop` and `ActivityEventModule.CreateActivityBubble` on this build).

Implementation: `UgcTextureCacheFeature.cs` (backend) + the "UGC TEXTURE CACHE" section in `HeartopiaComplete.UguiGameLodContent.cs` (UI, no IMGUI twin).

---

## New Features — Homeland Farm

Crop-box (planter) farming inside your homeland. Operations are **radius-based** around the player unless Whole plot is on, and they send real server commands. Implemented in `HomelandFarmFeature.cs` (resolved via reflection + **AuraMono** native path — managed component types are absent under BepInEx).

Tab layout (top → bottom):

1. **Auto Farming** — Capture planters + Reset capture + Start / Stop. **Privacy Pause** (0–100 m, **0 = off**, default off, **persisted to config**) is a row inside this block, under Start / Stop, with no separate card. **Harvest delay** (1–5 s, default 3) is a row under that, shown only while auto farm is running.
2. **Farm Radius** — slider (1–80 m) driving every operation below, plus a **Whole plot** checkbox (`homelandFarmWholePlot`, **persisted to config**, default off). The radius slider stays enabled while the checkbox is on.
3. **Crops** — seed source (Backpack / Warehouse / Both), Refresh seeds, seed selector.
4. **Fertilizer** — fertilizer source, Refresh fertilizers, fertilizer selector.
5. **Operations** — buttons: Water in radius · **Force water flowers** · Harvest · Weed · Collect seeds · **Sow** · **Fertilize** · Log diagnostics.
6. Status panel + **Stop** (cancels the running operation).

### Manual operations (radius)

On your own field with Whole plot on, capture and the actions below include every loaded own crop box and flower and ignore the slider. Off your field, while visiting, or when the owner cannot be read, the slider still applies. Only entities already loaded around the player are included, so a second distant field of the same homeland stays out until it streams in.

| Button | Action | Owner filter |
|--------|--------|--------------|
| Water in radius | Waters crop boxes + plants (batch = watering hobby-skill cell count) | any |
| Force water flowers | Sends `WaterPlant` for every flower in radius, including ones the client already counts as fully watered. Crop boxes stay on Water in radius. Same sprinkler batch size | any |
| Weed | Removes the `hasWeed` flag on crops | any |
| Harvest | Collects ripe crops (`stage == 4`) | **own only** |
| Collect seeds | Collects ready plant seeds | any |
| Sow | Fills empty planter slots with the **selected seed** (batch = sprinkler/hobby cell count) | own |
| Fertilize | Applies the **selected fertilizer** to own crops | own |

Item names in the seed/fertilizer selectors resolve through the same game-table path as the Bag / Auto Sell tabs (`TableData.GetBackPackName` first), so labels match across the mod.

### Auto Farming

**Capture planters** snapshots the crop boxes in radius (like Mass Cook "Capture Stoves") and pins the working-zone center. **Reset capture** undoes that snapshot without any world scan: it stops a running auto farm / operation first, then clears the captured planters, sow points, crop and field caches and the field-owner gate — a stale "Captured N planter(s)" from another field or world can therefore be dropped explicitly. The button appears only while a capture exists (hidden when there is nothing to reset) and never touches settings: radius, seed/fertilizer selection and keybinds survive a reset. A capture left idle across a **world change** (entering or leaving any level) is cleared automatically too — netIds are per world instance, and re-entering the same farm regenerates every planter's netId, so the old snapshot is provably dead ids; the status card then reads "Capture cleared — the world changed". A *running* auto farm is exempt and keeps its snapshot until it ends on its own (remote weed/harvest from another world is a deliberate feature). **Start auto farm** then runs an autonomous loop (disabled until seeds are selected):

1. **Discovery first** — one radius scan builds a crop-netId cache (so it never re-sows already-occupied planters on restart).
2. **Poll** — on each wake the cached crops are read directly (no re-scan): remove weeds and read **`stage`**. Crossing ripe does not trigger harvest or sow on that same wake.
3. **Ripe burst** — the first time any tracked crop reads **`stage >= 4`**, harvest and sow **do not** run yet; the loop sleeps the **Harvest delay** (1–5 s, default 3; persisted as `homelandFarmAutoSyncDelaySeconds`, slider **Harvest delay** inside Auto Farming, shown only while auto farm is running). When the delay elapses, every tracked crop that is **then** `stage >= 4` is harvested in one burst, harvested crops drop from the cache, and the usual sow pass fills whichever planter boxes were freed (subject to the post-sow cooldown that prevents re-sowing boxes the server hasn't registered yet — `MaxPlantCountLimit`). A crop still growing when the burst runs stays tracked for its own later burst; plots sown hours apart are not held for each other.
4. **Time-scheduled weeding** — sleep is driven by the crops' exact maturity (`mature = sowTime + ripeGrowTime − growTime`, read from `CropItemData`; "now" via the game clock `GameTimeUtility.GetUnixTime()`). Coarse weeding while far from ripe; **weed every second in the final minute** before harvest.

**Stop:** manual (Stop button / Stop auto farm), or automatic once the selected seed runs out **and** the last harvest is collected.

Enable `MasterLogHomelandFarm` for per-tick logs (`Auto crop timing`, `Auto poll`, `next ripe in …`).

### Privacy Pause

The slider is a row inside **Auto Farming**, directly under Start / Stop, with no card of its own.

Holds auto farming while **another player stands within N metres of your home plot**. The distance is
measured to the nearest **edge of the plot rectangle**, not to a point, so it means the same thing at
every side and corner of the field. The rectangle is the game's own — `FieldComponent.minCorner` /
`maxCorner` (what `OutOfBoundsTesting` uses to validate building placement), read in the plot's local
frame, so a rotated plot measures correctly.

- Slider **0–100 m**; **0 = off**, which is the default — nothing changes until you set a distance.
- Both send paths are held: the auto loop *and* the event-driven weeder, which runs off the crop
  detour independently of the loop.
- Hysteresis of 5 m on resume, so someone loitering on the boundary cannot flap the farm.
- **Inert while you are away from the field** — ECS entities stream around the player, not around the
  plot, so at distance the scan cannot see who is at home. It says so once in the log; remote weeding
  and sowing keep running.
- Manual tab buttons and the water+weed / force-water-flowers hotkeys are **not** gated — they are an explicit user action.
- Resolution failures fail **open** (farm keeps running) and are always logged under
  `[HomelandFarmPrivacy]`; pause/resume transitions log one line each.

Implemented in `HomelandFarmPrivacyPauseFeature.cs`.

### Entity discovery — the scan funnel

Every farm operation (manual button, hotkey, auto-farm, capture) resolves its target net-ids through one funnel, `TryHomelandFarmCollectFarmEntityNetIds` in `HomelandFarmFeature.cs`. Sources are tried in order; cheap/cached ones first, the expensive native walk last:

| # | Source | Notes |
|---|--------|-------|
| 1 | RegisteredCache | Persisted targets from earlier discovery. Skipped for capture (`useAutoFarmCollectShortcuts:false`) and skips zero-position entries in spatial scans. |
| 2 | InteractSeeds | Current interact-target seeds. |
| 3 | **ComponentRadius (direct ECS)** | `Entities.GetComponents<CropBoxComponent/CropComponent/PlantComponent>` via the AuraMono generic-invoke path. **This is now the primary source** and returns the authoritative crop-box + crop + plant set. |
| 4 | SphereQuery / Cylinder | Entity spatial queries — return 0 on this build. |
| 5 | LevelObjectCache | In-memory level-object position cache (crop boxes are level objects). |
| 6 | AuraProximity | Walks the nearby-entity list and classifies each — the native, crash-prone path. |
| 7 | AuraEntities | Full recursive loaded-entity graph walk — the most crash-prone path. |

**Key change (June 2026):** the direct-ECS source (#3) used to be considered unsafe and was gated off, so discovery fell back to the crash-prone proximity / graph walk (#6/#7), which randomly hit uncatchable native access-violations on **visiting other players' fields** (shared local coordinates, streaming entities). The AuraMono `GetComponents<T>` path was brought up and now works reliably (see [TYPE_RESOLUTION.md → AuraMono generic `GetComponents<T>`](./TYPE_RESOLUTION.md#auramono-generic-getcomponentst-direct-ecs-query)). When #3 succeeds, a `componentRadiusSucceeded` flag now **skips both #6 and #7 on every path**, removing the native-AV exposure. The proximity / graph walk only runs as a fallback if the direct query returns nothing (e.g. a field with no crop boxes, crops, or plants).

Caps still apply as a safety bound on the fallback walk: the inspect cap and global entity/level-object enumeration caps are raised to 8192 for dense homelands.

---

## New Features — Extras (Ice Skating)

The **Ice Skating** sub-tab (`UguiShellIceSkatingSubIndex`) hosts two independent ice-skating tools, laid out top → bottom in `buddy/HeartopiaComplete.UguiIceSkatingContent.cs`: the network-sequence buttons first, then the auto-skating controls underneath. Backends are `IceSkatingSequenceFeature.cs` and `AutoIceSkatingFeature.cs`:

1. **Perfect Ice Skating** (network sequences) — `IceSkatingSequenceFeature.cs`.
2. **Auto Ice Skating** (real-time bot) — `AutoIceSkatingFeature.cs`.

### Perfect Ice Skating (network sequences)

Server-command driven runs that don't require you to be skating in real time:

| Button | Action |
|--------|--------|
| Challenge (5 perfect, 1500) | Runs a scripted challenge sequence aiming for a perfect score (~1500). `Runs` field sets repetitions. |
| Perfect Drill | Repeated perfect-action drill. `Runs` field sets repetitions. |

A run count field (`DrawIceSkatingRunCountField`, clamped to `IceSkatingSequenceMaxRunCount`) sits beside each button. Only one sequence runs at a time (`iceSkatingSequenceCoroutine` gate). Loader log tag: `[IceSkatingSeq]`.

### Auto Ice Skating (real-time bot)

`AutoIceSkatingFeature.cs` — a `partial class HeartopiaComplete` split. Watches the local player's `GameSkateMode` each frame and **chains skate tricks automatically while you still control movement**. Toggle it on the Extras tab or via the **Auto Ice Skating** hotkey (Settings → Keybinds → PLAYER, default unbound).

**Type resolution.** **AuraMono only** (`mono_runtime_invoke`). A managed-reflection twin used to run first and be kept at parity; `GameSkateMode` / `LocalPlayerComponent` / `TableData` are `XDT*` types that never reach the BepInEx interop, so it could not resolve on this build and was removed in the 2026-08-13 purge. Resolved surfaces: `LocalPlayerComponent.GetGameMode<GameSkateMode>` (or `Character.GetMode<…>`), `GameSkateMode` (`SkillTrigger`, `CanTriggerUltimate`, `CalculateSpeedRate`, `IsReceiver`, `GetRatioInConfiguredPhase`, `actived`, `Energy`, `SkateSkills`, `UltimateSkill`, `_currentCastAction`, `_skateActions`, `ChallengeInfo`), and `TableData` (`GetSkateAction`, `GetSkateActionType`, `GetSkateActionState`, `GetPairSkateUltimate`). Resolution retries every 5 s until the player enters the rink; a circuit breaker disables the tick after repeated exceptions.

**Decision logic per frame** (`TickAutoIceSkating` / `TickAutoIceSkatingAura`):

1. **Not skating / inactive / pair-receiver** → idle. Pair *receiver* is manual-only (the partner drives). After entering the ice there is a short warm-up, and at challenge start a 3 s countdown is skipped.
2. **Performing an action** → first try an ultimate (see below); otherwise honour the **Perfect move** setting.
3. **Idle (no action playing)** → try an ultimate, else pick and trigger the next simple move.

**Simple-move selection** (`PickAutoIceSkatingBestSkill`): for each skill in the current tree it reads whether the action is **new** (challenge novelty bonus, `ChallengeData.IsNewAction`) and its **duration** (sum of phase spans from `TableSkateActionState.phase`). Ranking:

- **Prefer new move** on (default): new actions outrank used ones; ties broken by shortest duration.
- **Prefer new move** off: ranked purely by shortest duration.

**Perfect-move timing** (`TryAutoIceSkatingTryPerfectInterrupt*`):

- **Perfect move** on (default): the next move is triggered inside the perfect window (`GetRatioInConfiguredPhase` over the action's `prefectPhase`), so each chained trick scores its perfect bonus.
- **Perfect move** off: the next move is chained **as soon as the game allows an interrupt** (the game's `SkillTrigger` still gates blend time / non-interruptible phases) — faster chaining, no waiting for perfect.

**Ultimate selection** (`TryAutoIceSkatingSelectUltimate*`): scans the skill tree, resolves each branch's ultimate via `GetSkateActionType(actionType).ultimateActionId`, scores it, and picks the **shortest ultimate whose final score ≥ the Ultimate-cost slider**. Energy gate:

- **Only x2 ultimate** on (default): an ultimate is cast only at energy tier ≥ x2 (≥ 200 energy).
- **Only x2 ultimate** off: tier x1 (≥ 100) is allowed.
- **Last 30s ultimate** on (default): when the challenge timer drops below 30 s, the gate falls to x1 regardless of the above — spend stored energy before it's wasted at time-up. The score floor (slider) still applies.

Ultimate scoring mirrors the game's `GameSkateMode.SettleActionEnergy` / `CalculateBaseScore`: `final = (score + bonus·if-new) × (1 + prefectScoreRatio) × speedRate × repeat-decay`, where `speedRate` is 0.5–2.0 from `CalculateSpeedRate()` (your real speed) and pair skates override score/bonus via `TablePairSkateUltimate`. Keep your speed high for the ×2 multiplier. The scan result is cached briefly (≈0.35 s) keyed by the skill-set hash.

**Controls** (Extras tab, under the network buttons):

| Control | Default | Meaning |
|---------|---------|---------|
| Auto Ice Skating (toggle) | off | Master enable. |
| Ultimate cost (min score) — slider | 900 | Minimum final score an ultimate must reach to be cast. Range 0–2000, step 50. |
| Only x2 ultimate (skip x1) | on | Require energy tier x2 for ultimates. |
| Last 30s ultimate | on | Allow x1 ultimate when challenge timer < 30 s. |
| Perfect move | on | Off → chain moves as soon as available, not waiting for the perfect window. |
| Prefer new move | on | Off → pick simple moves purely by shortest duration. |

All controls and the hotkey are **persisted** in the keybind config (`KeybindConfigData`); defaults come from field initializers, so configs predating this feature upgrade to on / 900.

**Debug logging.** `MasterLogAutoIceSkating` (top of `HeartopiaComplete.cs`, default `false`). When enabled, every trigger and every ultimate skip logs the full property dump of the action(s) — `id type dur score bonus new prefScore energy prefEnergy iconTip pair ult` — and selection logs list each candidate the same way, so you can see exactly how moves differ (duration, score, bonuses) and why an ultimate was skipped (`below-min` / `ok`).

**Crash-hardening.** `GameSkateMode.ChallengeInfo` is a **struct** (`ChallengeData`) read raw into a stack buffer via `mono_field_get_value`. `mono_field_get_offset` is boxed-relative (includes the 16-byte object header), so the Aura path subtracts `2 * IntPtr.Size` for `UsedActions` / `Timestamp` / `Duration`; a missing subtraction read `Timestamp` as a fake pointer and hard-crashed mono at challenge start. Pointers read from the raw buffer are also alignment/`>= 0x10000` checked before any `mono_object_get_class` (native AVs are uncatchable). See `memory/auramono-struct-field-offsets.md`.

---

## New Features — Extra (Analog Move)

**Tab:** New Features → Extra. **Source:** `MovementInputFeature.cs`.

### Analog Move (gamepad stick)

Drives the local character from an analog axis "as if from the joystick", without teleport/noclip.
Heartopia is mobile-first: movement runs through the new **Input System** `Move` action
(`InputEvent.Move == 0`), **not** legacy `Input.GetAxis`. A connected gamepad's stick is **not bound**
in the action map, so the native stick does nothing — and legacy `Input.GetAxis("Horizontal"/"Vertical")`
returns 0 under "Input System (New)". This bridge fixes that.

- **Source:** Xbox left stick read directly via **Win32 XInput** (`XInputGetState`, `xinput1_4.dll` →
  `xinput9_1_0.dll` fallback; left-thumb radial deadzone 7849/32767, normalized 0..1). WASD/arrows also
  drive it. Raw joystick space (x = right, y = forward) — the game applies the camera-relative transform.
- **Injection:** the resolved axis is fed into `LocalPlayerComponent.OnLeftJoystickPerformed(Vector2)`
  (deterministic — the player's own tick consumes its `_joystickQueue` → `SetMoveJoystick` → real
  velocity + server sync). Fallback: `MonoInputManager.SendMoveValueToControl(Vector2)`.
- **Merge / safety:** yields to the on-screen touch joystick; respects the mod's menu movement block
  (`ShouldBlockGameplayInput` / the game's `IsInputDisabled(Move)`); per-frame tick guarded by a
  `FeatureBreakerState`. Movement uses the genuine move component at legitimate speed, so it passes the
  server `MovementAntiCheating` checks and leaves no `InputCheatManager` touch trace.

Pipeline details: **[TECHNICAL.md § Analog movement bridge](./TECHNICAL.md)**; resolver facts in
`memory/analog-move-injection.md`.

---

## New Features — Extra (Clear Missed Calls)

**Tab:** New Features → Extra. **Source:** `ClearMissedCallsFeature.cs`. Research:
[docs/plans/2026-09-07-clear-missed-calls.md](./plans/2026-09-07-clear-missed-calls.md).

One button that empties the missed-call list on the player's watch — the backlog the Auto-Decline
toggles leave behind. Everything lives in `DataModule<PhoneSystem>`
(`XDTLevelAndEntity.Game.Module.Phone`), which holds two lists that the watch's phone app shows as
one:

- **`_recallData` — missed invites** (`EventCallData`, `PartyCallData`, `SelfRoomInviteCallData`,
  `MultiBuildCallData`). Removed for real, one `PhoneSystem.RemoveInviteCall(entry)` per entry — the
  call the game itself makes from `PhoneEndAction()`. It matches on the entry's own `IsSameCall`,
  removes it and deactivates its red point through `RefreshReCallDataRedPoint`.
- **`_taskCallData` — quest calls.** Only **muted**, never removed: `InitUnAnswerCall()` rebuilds
  this list from `TaskSystem` on every `TaskUpdated` and whenever the phone app opens, and the rows
  are live quest hints. `ReadUnAnswerCall(entry)` parks the id in `readUnAnswerCallIds` so later
  rebuilds register the red point as inactive — exactly what `PhoneWatchAppWidget.RefreshRedPoint`
  does when the app closes.

A final `RefreshReCallDataRedPoint(null)` settles the tree. `WatchPanel.CheckItemDisplay` shows the
phone tile only while `GetRecallCount() > 0`, so a successful clear makes the tile — and the red dot
on the watch — disappear.

- **Refuses while the watch is open** (`IUIManager.GetView(typeof(WatchPanel)) != null`):
  `PhoneWatchAppWidget` keeps its own copy of the list, so clearing behind it would leave rows whose
  "call back" button answers a dead invite. The guard fails open if the UI manager cannot be
  resolved.
- **Nothing is sent to the server.** Red points are a client-side node tree; the list itself is
  never persisted. It is scoped to `GameLevel_Login`, the **root** of the level tree, so it survives
  Town ↔ MicroHome ↔ Craft and a clear holds until logout.
- **Never** `PhoneEndAction()` (that is the *accept* path — joins friend rooms, joins multi-builds,
  and calls `ClientAcceptTask` / `ClientSubmitTask`), never an invoke of `PhoneCallData`'s abstract
  members (`BadImageFormatException`), never `List<T>.Clear()` (generic inflation + stranded red
  points).

Zero detours, zero `.text` patches, zero event subscriptions, zero per-frame work. Every outcome —
including every refusal — goes to the log as Tier 1.

---

## New Features — Extra (Carpet Stamp)

**Tab:** New Features → Extra. **Source:** `CarpetStampFeature.cs`.

Research tool for the party **stampede carpets** — Slippery Rug `260242` (`p_mechanism_party_acceleratecarpet_1`, +20% move speed) and Slime Rug `260243` (−20%), plus the start/end point rugs `260240`/`260241` (listed scan-only).

- **Scan Carpets** — walks the static `UGCWorld._uActors` dictionary (one `UActor` per UGC mechanism on the map) via AuraMono with GC pins, reads each actor's `StaticId` / `UgcType` / entity position, and lists everything with `UgcType.StampedeInteraction` (1002) or a known carpet staticId, sorted by distance. Every actor found is logged (`[CarpetStamp]`), carpet or not.
- **Step On** (row button / **Step On Nearest**) — sends a single self-reported step-on: `UgcOperateCommand { Type = actor UgcType, NetId = carpet, OperateMethod = (UgcOperateMethod)enterSkillId }` through the AuraMono-inflated `WebRequestUtility.SendCommand<UgcOperateCommand>` (Reliable). The server runs the skill's `UgcServerAction` itself — Slippery Rug: **AddBuff 1003** (+20% speed, no expiry until removed).
- **Step Off** — completes the cycle like a real exit: both `PlayerExit` skills in `ugcSkills` order (AddBuff 1005, +20% for 3 s linger, then RemoveBuff 1003).
- **Logging** — always on, no toggle: resolution pointers, dictionary walk per-actor lines (netId/staticId/ugcType/pos/dist), full command payloads, invoke results/exceptions.

Skill ids are per-staticId constants recovered from the decrypted design tables (`oversea.bytes`) (`Mechanism.ugcSkills` → `Ugcskill` → `UgcServerAction`/`BuffConfig`); the game-side pipeline this replays is `UGCTriggerCase → LocalPlayerComponent.TriggerEnter → PhysInteractionSystem → PhysEventSkill → Action_Command_UgcOperate`. Research: `/ugc-mechanism-carpet-interaction.md`.

---

## New Features — Extra (Furniture Lights)

**Tab:** New Features → Extra. **Source:** `FurnitureLightRadiusFeature.cs`. Research:
[docs/plans/2026-11-04-furniture-light-radius.md](./plans/2026-11-04-furniture-light-radius.md).

A radius slider (3–60 m, default 15) and **Turn ON / Turn OFF** buttons: one press sets every
switchable light piece **you own** around you (campfires, braziers, lanterns) to that state.
Server-authoritative. Other clients see both the light and the campfire flame, and the
light state persists.

- **The two bits are different visuals**: `BatchEntity` applies `UgcSwitch` bit 0 (Light) to the
  model's lit tint + room lighting and bit 1 (Operate) to the operate material. The looping
  campfire flame is a separate clip: `BuildActionClipComponent.InitInteractActionClip` plays
  `config_interaction_{id}_on` via `PlayAnim` at spawn, and only the server's
  `ExecuteActionNetworkEvent` replaces it with `config_interaction_{id}_off` / `_on`.
  `SwitchState` alone leaves the loop running; a `quickCast` alone leaves the light.
  Confirmed on two clients, same press: `LocalPlayerComponent.Cast(PlayerActionSwitchInteractArg)`
  with `quickCast` set and `switchFlag` 1 (off clip) or 0 (on clip). The body pose is not
  played, but the clip still hides the left hand and switches the animator; after the casts
  the feature calls `UpdateMotionFocus(false)` then `true` so walk and jump come back.
  Then the absolute byte `0b11` / `0b00`. The timeline is not played locally. The byte is
  idempotent.
- **Send**: `HomelandProtocolManager.SwitchState(netId, get_HomeNetId, in UgcSwitch)` — the exact
  packet the campfire button (`SwitchInteractionCommand`) sends. There are **two 3-arg
  overloads** (single-bit toggle vs absolute); the feature enumerates the class's methods and
  picks the absolute overload: third param type name is `UgcSwitch` or `UgcSwitch&` (`in UgcSwitch`),
  never `UgcSwitch.Idx` (that overload XORs one bit). CorElementType is VALUETYPE for both;
  `mono_type_get_type` is required (offset 0 of MonoType is not the enum on this runtime).
- **Which pieces**: `TableData.DecodeTypeEntityData(staticId)` → `f_asLight` set **and** entity
  type `lighting` (`id 55`) or `outdoorlamp` (`id 221`). Resort hotel lamps are often typed
  `column` (`30303`) or `decoration` (`300120` string lights, `301014` Christmas tree), so the
  gate also accepts a piece whose putitem script data has an `enableSwitchLight` interact
  (tree / ceiling-lamp `708`, campfire `707xxx`) or a point light with `AsLight.defaultOpen`.
  Doors, windows, and any piece with `switchIdx==2` stay out: absolute `SwitchState` writes
  the Operate bit and would open them. Snack machines (`302391`) have a point light and
  `AsLight.defaultOpen`, and stay out because they carry repair interact `988`. Pumpkin
  Grimkin Surprise Box `302832` has neither a point light nor `enableSwitchLight`.
  `f_ugcSwitch` is not used: on decoration it is set for every row. Plain `f_asLight=1` still
  spans bed/chair/catnest/… and those stay excluded. `homeNetId` must be non-zero (the house
  instance; a visited home is included, a public-area prop is not). ≤ 64 sends per press,
  closest-first (a > 64 overflow names how many farther pieces were skipped). Verdicts are
  cached per staticId.
  Hotkeys **Furniture Lights ON** / **Furniture Lights OFF** (Settings → Keybinds, unbound by default)
  run the same action as the buttons.
- No per-frame scan, no detours, no state store — the scan runs only when a button or hotkey is pressed,
  with the standard pinned-enumeration discipline. Errors cool through the feature breaker and
  land in the log + status line, never toast-only.
- **Verification status**: confirmed in game on two clients. `switchFlag` 1 extinguishes the
  flame and 0 ignites it; `SwitchState` `0x00` / `0x03` is only the light. Same press, cast
  then byte. The body pose is not played.

---

## New Features — Extra (Resort Auto-Confirm)

**Tab:** New Features → Extra. **Source:** `ResortSimulationAutoConfirmFeature.cs`.

Two default-on toggles confirm finished Whimsy Resort construction: placed simulation objects,
and land/area unlock. Confirm sends `ConfirmBuildEndCommand` (`ItemNetId`) on the reliable
channel — the same command the in-game confirm buttons send. Placed jobs use
`BuildingStatusChangedEvent`; land jobs use `PlotUnlockingBuildStatusChangedEvent` and the
unlock **record** netId, never the land-anchor netId. After `buildEndUnixSeconds` the wait
coroutine keeps slicing until remainingSeconds==0 / `IsPendingConfirmation` — the unix
compare is not completion. Confirm runs only while
`SimulationSystem.CanManageCurrentHotel`. Placed confirm also requires
`SimulationConfirmBuildCommand.IsPendingConfirmation(netId, true)`. Homeland furniture is
ignored. Jobs already waiting when a toggle turns on, or when the resort world becomes ready,
are picked up by a catch-up scan.

---

## New Features — Extra (Resort Auto-Repair)

**Tab:** New Features → Extra. **Source:** `ResortSimulationAutoRepairFeature.cs`.

Default-on owner toggle repairs every eligible Whimsy Resort object in the current hotel
when `SimulationSystem.CanManageCurrentHotel`. A separate guest toggle, default off,
repairs the same eligible set while visiting another player's hotel
(`IsInResortSimulation` and not `CanManageCurrentHotel`).
Repair sends `HomelandProtocolManager.Repair(uint)` over AuraMono — the manager builds
`BuildItemRepairStartNetworkCommand` itself. The player is not occupied and
`PlayerStateRepair.StartRepair` is not called. Eligible means the same set that shows
repair@btn: `SimulationBuildEnd.IsCompleted`, not `IsBuilding`, objectType Revenue /
Recovery / Bed (1/2/4), `SimulationObjectDurabilityComponent` present,
`TableSimulationPutItem.maxDurability > 0`, durability `Value` at or below the Extra-tab
trigger percent of effective max (default 0 = durability zero only; 100 = any damage
below max), and
`HomelandSystem.CheckInteractPermission(InteractId.SimulationRepair=988)`. Pieces with
`SimulationObjectMaintainComponent`, squirrel maintain, reserved assistant maintenance,
a refused netId, or a child `MetaPointComponent` whose `OccupyNetId != 0` (someone
currently occupying a point on the object) are skipped. Work runs only while
`SimulationModeUtil.IsInResortSimulation` and the matching hotel-role toggle is on.
Interaction 988 has staminaCost 0. One Repair is in flight at a time.
`RepairResultEvent` with a non-zero `errorCode` (`RepairBuildItemFailed=91`) moves that
netId to refused. Heal is a later durability read with `Value >=` effective max.
`SimulationObjectStatusChangedEvent` re-reads that netId. Catch-up scans run on world-ready,
when either toggle turns on, and when the trigger percent changes while a toggle is on.
Homeland auto-repair skips resort-placed items while in the
resort so the same piece is not sent twice.

---

## New Features — Extra (Resort Shop Price Sort)

**Tab:** New Features → Extra. **Source:** `SimulationShopPriceSortFeature.cs`.

Default-off toggle reorders the Whimsy Resort build shop
(`SimulationBuildStatusPanel` / `SimulationCatalogPartLogic`). Unlocked items stay
above locked ones. Inside each group the list is sorted by the card price
(`SimulationShopModifiers.GetPurchasePrice`) ascending, then the vanilla
`orderIndex` / `itemStaticId` tie-break. A Mono `NativeDetour` on
`CompareShopItems` replaces the vanilla comparer used by `GetVisibleItems`. The paint
page and homeland `BuildStatusPanel` are unchanged. Turning the toggle flips the
open catalog through `RefreshUI`.

---

## Research / Order Tab

The sidebar entry is **Research / Order**: the order-machine card sits on top, the Research Institute
block below it.

**Order Machine** (`OrderShopFeature.cs` + `HeartopiaComplete.UguiOrderShopContent.cs`) — the game's
order machine ("Order Pickup", in-game system name *Subscription*): you order an out-of-catalog item
with order tickets, wait for it to arrive, then buy it at the machine.

| Element | What it does |
|---------|--------------|
| Item line | The ordered item under the game's own label (`ShopItemData(storeGroupId).name`, e.g. *Building Permit: Vibrant Adjustable Window*), or **No active order.** |
| Status line | **Arrives in 1d 22h 35m (around MM-dd HH:mm)** — remaining time on the game clock (`GameTimeUtility.ParseToUnixMs(RefreshTime) − GetUnixTimeMs()`, the same countdown the game's panel shows), ETA in the PC's local time. Turns green **Arrived — ready to collect.** once due. |
| OPEN ORDER PANEL | Opens, from anywhere, the panel the machine itself would open now: `OrderShopItemPanel` (no order → catalog), `ShowOrderedShopItemPanel` (in transit), `OrderShopBuyPanel` (arrived → Purchase). State from `ShopSystem.GeOrderShopMachineState()`; open = `UIManager.OpenView(Type, null)`, the vanilla path (no PanelLogic exists for these panels). Hides the mod menu so the full-screen game panel is usable. |

Data is read only while the page is on screen (every 15 s, immediately on page open and after the
button; the countdown is interpolated in between). Read path, all non-generic:
`PlayerDataCenter.GetSelfEcsEntity` → `StoreHelper.TryGetStoreEntity` → `NetworkEntityRef.get_Entity`
→ `EcsEntityExtensions.GetComponentValues` → the `SubscriptionComponent` box (`Id`, `RefreshTime`).
Reads only — the mod never places, cancels or buys an order.

**Research Institute** — a practical panel for the Research Institute (research store is StoreId **142**). Opening the tab auto-prepares everything: it polls the server-sync instrument cache immediately, arms the level spoof, and force-spawns the institute's client entities (all silent, main-town only) — so the list and buttons are ready without any setup. System map: `.research-record/RESEARCH_STORE_REPORT.md`.

**Instruments** (live from the server-sync cache — works from any location):

| Element | What it does |
|---------|--------------|
| Per-analyzer row | `Analyzer N · Lv L` + status: **idle**, **researching &lt;item&gt; · Xh Ym** (countdown interpolated from the last poll), or **DONE · &lt;item&gt;**. Item names via `TableData.GetEntity`. |
| SELECT ITEM (per row) | Opens that analyzer's `ResearchInstrumentPanel` (the research-item picker). **Greyed out while the analyzer is busy** (still researching). Full start needs the client instrument — the tab force-spawns it on open, so it works from anywhere in the main town; a busy/idle instrument opens fully, netId is the real server netId. |
| Completion alerts | Background poll (5 s, from OnUpdate) fires a menu notification the moment a running research crosses its completeTime (`Analyzer N finished researching <item> — ready to collect`). One-shot per completion; always on. |

**Panel shortcuts:**

| Button | What it does |
|--------|--------------|
| RESEARCH STORE | Opens `ResearchShopPanel` via `UIManager.OpenView`. The level spoof (auto-armed on open) makes it render from any location. |
| CONTROL CONSOLE | Opens `ResearchControlPanel` (the platform panel) the same way. |

Behind the scenes (no UI, automatic): the level spoof NativeDetours `ResearchSystem.GetResearchLevel()`/`GetResearchExp()` to return the server-sync values when the client read is 0 (so panels don't NRE off the building); force-spawn sets `DynamicMapItemService.creatResearchStuff=true` + dispatches `ShowHideResearchStuffEvent{isShow=true}` to materialise the client entities with their real server netIds. Reads only — research upgrades stay disabled. Session-only, world-gated, AuraMono-gated.

---

## Music Tab

Plays **RECM `.bin` note timelines** — the gramophone recording format (`tools/bgm_to_bin.py`
converts MIDI/sheet text into it; the game's own recordings use the same bytes).

| Control | Behavior |
|---------|----------|
| PLAY / STOP | Plays the selected track; stop releases all held notes |
| Loop | Restart after a 1 s gap when the clip duration elapses |
| Network mode (experimental) | Streams `PlayInstrumentNetworkCommand` batches via `MusicProtocolManager.PlayInstrument` (AuraMono) so others hear the notes at the player entity — no instrument needed. Local Wwise echo plays in both modes (`AkSoundEngine.PostEvent` on the player; the server never echoes your own notes back) |
| TEST NETWORK ECHO | Sends one press/release standing still and watches `InstrumentInfoFromServer` for our own `playerNetId` — echo proves the server relays standless notes (see `memory/instrument-play-protocol.md`) |
| Source | `%LocalLow%/Bugtopia/Music/*.bin` (drop converter output here) ⇄ game records `<persistentDataPath>/record/**` |
| Rescan / Open folder | Refresh the catalog / open the active source folder in Explorer |
| Track list | One row per `.bin`: `>` marks the selected track, the row label selects, the trailing Play/Stop button drives that track directly. Capped at 60 rows; any overflow is reported in the catalog line |

Scheduling is main-thread in `OnUpdate` (frame-quantized — same fidelity as the game's own
gramophone player); note-ons that come due >150 ms late (frame hitches) are dropped instead of
burst-played, note-offs always fire. On play the feature loads the Wwise instrument banks for the
track's instrument types itself (mono `AudioManager.LoadStaticBank`, unloaded on stop) and
registers/positions the player GameObject with the AK engine — raw `PostEvent` bypasses the game's
lazy bank loading, so without this the notes are silent (`playingId 0`). Verbose diagnostics via
`MasterLogMusicPlayer` (`[MusicPlayer]` log lines). Persisted: loop, mode, source, selected track.

The tab is its own top-level sidebar entry (display position 8, ahead of Settings) —
`HeartopiaComplete.UguiMusicContent.cs`; playback itself lives in `MusicPlayerFeature.cs`.

---

## Plugins Tab

Own sidebar entry, shown only while `%LocalLow%/Bugtopia/Plugins` contains at least one plugin dll.
A dll stays unloaded until Enabled is turned on; that choice is remembered, and the next launch
loads it at mod start, before a world. Inner tabs are
Installed (enable, reload, quarantine) plus one tab per page a plugin adds.

Shipped with the release. `buddy/build-all.bat` compiles them and copies the dlls into the Plugins folder:

| Dll | Page |
|-----|------|
| `BugtopiaMcp.dll` | **MCP Bridge** — agent bridge. Off until Enabled. Writes and unsafe stay off for the session. [MCP_BRIDGE.md](./MCP_BRIDGE.md) |
| `HelloBugtopia.dll` | Sample page |

Contract, folder layout, and `internal-plugins/`: [PLUGINS.md](./PLUGINS.md).

---

## Settings Tab

Sections typically include:

| Section | Contents |
|---------|----------|
| Keybinds | All hotkeys listed in BUILD doc + feature-specific binds |
| UI Theme | Accent, text, tab, window, panel colors; opacity; scale; HSV picker |
| Localization | Language: en, es, zh-CN, pt-BR |
| Notifications | Enable, screen position (9 positions) |
| Behavior | Auto start/close lobby flow, ID display, Block Input |
| Overlay | Status overlay toggle, scale, and a per-row show checkbox for every `StatusOverlayEntryLabels` entry |
| Performance | FPS bypass; **FPS Watchdog** (see below); LOD override (game default / better / performance / custom bias & max level) |
| Misc | Restore defaults, export-related options |

Config persisted to `%LocalLow%/Bugtopia/Config.xml` (XML serialized `UnifiedConfigData`). Persisted values include keybinds (incl. **Water + Weed Radius**), theme, radar, patrols, bird farm, the **Homeland Farm radius** (`homelandFarmWaterRadius`, clamped 1–80, default 30) and the **Homeland Farm privacy pause radius** (`homelandFarmPrivacyRadius`, clamped 0–100, default 0 = off).

Separate legacy-compatible JSON fragments still loaded line-by-line for some keys in older migration path.

### FPS Watchdog (Settings → Main → Performance)

Frame-time monitor. Writes a log line every time the frame rate degrades, so "it stutters sometimes"
becomes a timestamped number with context instead of a bisection session. **Default ON**;
implementation `FpsWatchdogFeature.cs`.

Two detectors, because the two failures look nothing alike:

| Detector | Fires when | Default |
|---|---|---|
| **Hitch** | one frame takes longer than the threshold — an asset load, a GC pause, a blocking IO call, a scan that walked too many entities in one tick | ≥ **120 ms** (slider 40–1000) |
| **Sustained drop** | the smoothed rate sits under a floor for ≥ 0.5 s — a crowded map, an automation loop that now costs real time every frame | below **max(30 fps, 60% of this machine's baseline)** (slider 10–120) |

The floor takes whichever of the two bars is *higher*: on a 144 fps rig a slide to 45 fps is a real
regression an absolute floor of 30 would never see, and on a 35 fps rig the relative test alone would
fire constantly. The baseline is a slow EMA that **excludes** hitch and in-drop frames, so an anomaly
can never quietly become the new normal.

A drop logs on **entry** as well as on recovery. That is deliberate: a drop that ends in a freeze or a
crash never reaches the recovery line, and the entry line is then the only evidence it happened.
Long drops also emit a "still ongoing" line every 10 s.

**Attribution — was it the mod?** Every line carries how many milliseconds of that frame `OnUpdate`
itself spent, and which stretch of it was the most expensive. The section boundaries are the
`Breadcrumbs.Phase()` markers `OnUpdate` already carries (`ou.lod`, `ou.uguishell`, `ou.dailyclaims`,
…), borrowed through `Breadcrumbs.PhaseObserver` — no new call sites, and one
`Stopwatch.GetTimestamp()` (~25 ns) per marker. Caveat when reading the output: a section is measured
from its own marker to the next one, so it includes that marker's breadcrumb file write.

```
[FpsWatch] hitch 214 ms (4.7 fps) [+3 more since the last line] | mod 3.21 ms (worst ou.uguishell 2.90 ms) | now 41.2 fps, baseline 59.7 | Town scene 1 | pos 123.4,12.0,-45.6
[FpsWatch] DROP START fps 22.4 (floor 35.8, baseline 59.7) | mod 1.10 ms | Town scene 1 | pos ...
[FpsWatch] DROP END (recovered) after 12.3 s | avg 21.8 fps, min 9.1 fps, worst frame 190 ms, 268 frames | mod avg 1.44 ms peak 11.20 ms (worst ou.hud 8.10 ms) | baseline 59.7 | ...
[FpsWatch] 60s window: avg 58.4 fps, 1% low 31.2 fps, worst frame 132 ms | 12 hitches, 1 drops (8.4 s) | mod avg 0.90 ms peak 14.10 ms (worst ou.dailyclaims 6.20 ms)
```

Other behaviour worth knowing:

- **Output goes to both sinks, always** — the mod log (what an agent tails live) and
  `%LocalLow%/Bugtopia/Logs/fps-watchdog.log`, which survives the loader log and is the file to
  attach to a stutter report. It appends across sessions and is reset once it passes 4 MB.
- **Rate limited**, and that is load-bearing: hitches arrive in bursts, and a line per hitch would
  turn a 200 ms stall into a 2 s one. At most one hitch line every 2 s; everything suppressed in
  between is counted and reported on the next line that gets through (`[+N more…]`).
- **Suppressed during loading screens, world transitions and the login level**, plus a 3 s grace
  while streaming settles — otherwise every zone change would report a "drop".
- **The 60 s summary only prints when there is something to say** (a hitch, a drop, or a 1% low under
  70% of the average); an otherwise clean session gets one anchor line every 5 minutes. The 1% low
  comes from a frame-time histogram, so there is no per-frame sample buffer and no sort.
- **`Settings → Logging → "FPS Watchdog (verbose)"`** adds the full per-section table on every hitch
  and every window. The event lines themselves are *never* gated on it.
- Changing either threshold re-arms the detector (the smoothing was filled under the old bar).
- Live reading is also on the MCP `env` payload as `runtime.fpsWatchdog` / `runtime.modFrameMs`.

Cost when enabled: a handful of float ops, one timestamp pair and one array clear per frame. When
disabled: two bool tests per frame, and the phase observer is unhooked.

---

## Keybind Reference

All default to **KeyCode.None** except menu toggle. Grouped as in Settings → Keybinds:

| Section | Keybinds |
|---------|----------|
| CORE | Toggle Menu (**Insert**), Toggle Radar, Bypass UI, Disable All, Inspect Player, Inspect Move |
| AUTOMATION | Auto Foraging, Aura Farm, Water + Weed Radius, Force Water Flowers, Auto Insect Farm, Auto Bird Farm, Fish Shadow Net, Mass Cook, Auto Puzzle, Auto Cat Play, Auto Dog Train, Auto Pet Wash, Feed All Cats, Feed All Dogs, Auto Snow Sculpture, Auto Sand Sculpture, Auto Pumpkin Carving, Bird Vacuum, Spawn Bubble, Auto Repair, Auto Eat |
| PLAYER | Noclip, Camera Toggle, Auto Ice Skating, Join My Town, Anti AFK, Bypass Overlap |
| SPEED & TOOLS | Game Speed 1×/2×/5×/10×, Equip Axe / Net / Rod / Sprinkler / Bird Scanner / Pad |

Rebind by clicking the button in Settings and pressing a new key. Mouse buttons are bindable too. Layout note: panel section heights are sized by row count (`BeginKeybindSection` rowCount) and the scroll height by `CalculateSettingsTabHeight` — both must be bumped when adding rows, or the new rows render outside the panel/scroll.

---

## Master Log Switches (Settings → Logging)

Verbose logging is controlled by `static bool MasterLog*` flags, declared next to the subsystems
they trace (most in `HeartopiaComplete.cs`, the rest in the feature file that uses them). **50 of
them have a checkbox** in **Settings → Logging**, driven from the single
`BuildUguiLoggingToggleBindings()` array in `HeartopiaComplete.UguiSettingsMainContent.cs` — adding a
new flag means adding one entry there, or it silently has no UI. (`LoggingTabRowCount` in
`HeartopiaComplete.Logging.cs` pins that count; a mismatch is logged when the tab is built.)

**All 50 are persisted** (`KeybindConfigData`, saved in `PopulateKeybindConfig`, restored in
`ApplyKeybindConfig` — field names match the flags 1:1, so the XML is greppable). Because the tab's
Set lambdas are bare field setters, the save is committed by the checkbox wrapper in
`BuildUguiShellSettingsLoggingContent`; a binding added without it changes the flag in memory and
reverts at the next launch.

**49 default to `false`; `MasterLogGatherScan` defaults `true`.** A config written before a flag
existed simply lacks the element, and XmlSerializer then leaves whatever the config field's own
initialiser set — which is why `KeybindConfigData.MasterLogGatherScan` carries `= true` as well.
That is the pattern to copy for any future default-ON setting; the missing element means "compiled
default", not "false".

Previously the whole set was session-only, so a flag you switched off came back on at the next
launch. That is fixed; the trade-off is the opposite one — a flag left on now stays on across
restarts and will keep writing to the log until you turn it off.

Flags that are **not** reachable from the tab and stay session-only:

| Flag | Why |
|---|---|
| `chatTranslateVerboseLog` | prints a line per chat message; explicitly skipped in `PopulateKeybindConfig` and forced `false` in `ApplyKeybindConfig` |
| nine `MasterLog*` flags with no row | never given a binding, so neither persisted nor switchable at runtime: `ActionPanel`, `AutoLearn`, `CraftAnimSkip`, `CraftDirectSend`, `EmoteUnlock`, `ForagingAnim`, `MusicPlayer`, `RepairThrowTrim`, `TutorialBlock` — the last still defaults `true` |

---

## Source Files Not in Build

Legacy / experimental files on disk but **excluded from `buddy.csproj`**:

| File(s) | Notes |
|---------|-------|
| `AutoFishLogic.cs`, `AutoFishFarm.cs`, `AutoFishGet*.cs` | Old fishing; replaced by `AutoFishingFarm` |
| `InsectFarm.cs` | Replaced by `InsectNetFarm` |
| `MonoEcs*.cs`, `RuntimeDump.cs`, `FishingAutoDump.cs` | Research / dump tooling (see `test` branch) |

Loader entry **`BepInExPlugin.cs`**, plus **`ModLogger.cs`** and **`ModCoroutines.cs`**, are compiled and required for every build.

---

## Safety and Fair Play

- Many features send **real server commands** (aura farm, bird/insect catch, fishing press state) — not purely client visual.
- Bird farm includes deliberate rate limits and safety stops.
- Use private sessions; automation may violate game Terms of Service.

See root [README.md](../README.md) disclaimer.

---

## Related Documentation

- [BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md) — inventory access, filters, sorting per feature
- [BUILD_AND_RUN.md](./BUILD_AND_RUN.md)
- [PLUGINS.md](./PLUGINS.md) — disk plugins, enable, build
- [MCP_BRIDGE.md](./MCP_BRIDGE.md) — agent bridge
- [TECHNICAL.md](./TECHNICAL.md)
- [TYPE_RESOLUTION.md](./TYPE_RESOLUTION.md)
