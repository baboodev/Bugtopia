# Decompiled Source Map and Mod Interaction Reference

Detailed guide to offline decompilation folders and **every game type** that **Bugtopia** touches:

| Folder | Runtime | ILSpy bodies? |
|--------|---------|---------------|
| **`ilspy-dumps/`** | Embedded **Mono** (`EcsClient`, `XDT*`, …) | Yes |
| **`gameassembly-dumps/`** | **IL2CPP** (`GameAssembly.dll`) | No — `[Address(RVA)]` stubs only |

See [GAME_ASSEMBLIES_AND_TOOLS.md](./GAME_ASSEMBLIES_AND_TOOLS.md) § [GameAssembly decompilation](./GAME_ASSEMBLIES_AND_TOOLS.md#gameassembly-decompilation-il2cpp) for regeneration steps.

See also: [ARCHITECTURE.md](./ARCHITECTURE.md), [TYPE_RESOLUTION.md](./TYPE_RESOLUTION.md), [GAME_TYPES_AND_SERVICES.md](./GAME_TYPES_AND_SERVICES.md), [BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md).

---

## Access method legend

| Code | Method | Description |
|------|--------|-------------|
| **I** | Interop | Direct reference in `buddy.csproj` (Unity, rarely game stubs). Harmony patches via `typeof(...)` |
| **R** | Reflection | `FindLoadedType` → `MethodInfo.Invoke` / fields / properties in loaded `AppDomain` |
| **N** | IL2CPP native | `TryFindIl2CppClass`, `IL2CPP.il2cpp_*`, `IL2CPP.GetIl2CppClass` — no managed stub |
| **A** | AuraMono | `mono_class_from_name`, `mono_runtime_invoke`, `FindAuraMonoImage("EcsClient")` |
| **H** | Harmony | Prefix/Postfix on a method after type resolve |
| **W** | Win32 / UI path | `SendInput`, `PostMessage`, `GameObject.Find`, uGUI clicks |
| **S** | SendCommand | `WebRequestUtility.SendCommand<T>` — generic invoke with command struct |
| **G** | GameObject scan | `FindObjectsOfType`, prefab name, radar hierarchy |

**Mod file:** `HC` = `HeartopiaComplete.cs`, otherwise the partial/farm file is listed.

---

## 1. Overview of offline dumps

### 1.0 Which folder to open

```mermaid
flowchart LR
  subgraph mono [ilspy-dumps — Mono PE]
    E[EcsClient / XDT*]
    B[Full C# method bodies]
  end
  subgraph il2cpp [gameassembly-dumps — IL2CPP]
    G[GameApp / Client / XDCore]
    R[Signatures + native RVAs]
  end
  subgraph live [Runtime mod]
    M[bugtopia.dll — interop / IL2CPP / AuraMono]
  end
  E --> M
  G --> M
```

| Question | Open |
|----------|------|
| `ItemNetPair`, daily quest commands, backpack, birds | **`ilspy-dumps/EcsClient`**, **`XDTGameSystem`**, … |
| `GameApp`, launcher, hotfix bootstrap, `GetSession()` | **`gameassembly-dumps/GameApp`**, **`Client`**, **`XDCore`** |
| Type name for `FindLoadedType` at runtime | **`<Game>/BepInEx/interop/`** first, then Mono dump |
| Native implementation of an IL2CPP method | **`gameassembly-dumps`** RVA + **`tools/cpp2il_out/script.json`** → Ghidra/IDA |

Do **not** copy either dump folder into `BepInEx/interop`.

### 1.1 `ilspy-dumps/` (Mono)

Folder is in `.gitignore`; local copy of **Mono-side** game assembly decompilation.

#### Root assemblies

| Folder | ~`.cs` files | Purpose |
|--------|-------------|---------|
| **EcsClient** | 8170 | Tables (`Table*`), shared modules (`XDT.Scene.Shared.*`), command structs |
| **XDTLevelAndEntity** | 3602 | ECS world: `Entities`, components, interact, fishing, gathering |
| **XDTDataAndProtocol** | 2209 | Protocols, `WebRequestUtility`, events, component data |
| **XDTGameUI** | 3735 | UI panels, HUD, shops |
| **XDTGameSystem** | 910 | Gameplay modules: backpack, pet, cooking, tool, puzzle |
| **EcsSystem** | 879 | Client network managers |
| **XDTBaseService** | — | Texture cache, base services |
| **EngineWrapper, ScriptBridge, MonoShared, Plugins, DnsClient, MonoUniTask, MsgPackFormatters, XDTViewBase** | small | Infrastructure |

### 1.3 Typical path nesting (`ilspy-dumps/`)

Each game module is decompiled into its **own top-level folder** (one `ilspycmd -p -o ilspy-dumps/<AssemblyName>` per DLL). Namespace segments are **dot-separated directories** inside that folder:

```
ilspy-dumps/<AssemblyRoot>/<Namespace.With.Dots>/ClassName.cs
```

Examples:

```
ilspy-dumps/XDTLevelAndEntity/XDTLevelAndEntity.BaseSystem.EntitiesManager/Entities.cs
ilspy-dumps/EcsClient/XDT.Scene.Shared.Modules.Backpack/ItemNetPair.cs
ilspy-dumps/XDTDataAndProtocol/XDTDataAndProtocol.ProtocolService/WebRequestUtility.cs
```

Regeneration commands: [GAME_ASSEMBLIES_AND_TOOLS.md § Decompiling Mono PE to ilspy-dumps](./GAME_ASSEMBLIES_AND_TOOLS.md#decompiling-mono-pe-to-ilspy-dumps).

### 1.4 Namespace duplication (`ScriptsRefactory`)

Some types are duplicated under **`ScriptsRefactory.*`** (level/entity refactor). The mod searches **both** variants:

- `XDTLevelAndEntity.BaseSystem.EntitiesManager.Entities`
- `ScriptsRefactory.LevelAndEntity.BaseSystem.EntitiesManager.Entities`

Same for `BirdScannableComponent`, `LevelObjectManager`, `Entity`.

### 1.5 `gameassembly-dumps/` (IL2CPP)

Generated from `<Game>/GameAssembly.dll` + `xdt_Data/il2cpp_data/Metadata/global-metadata.dat`
via Il2CppDumper → ilspycmd. Also in `.gitignore`.

| Property | Value (example Steam build) |
|----------|----------------------------|
| Unity version | 2020.3.13 |
| Metadata version | 27.1 |
| DummyDll count | ~151 |
| Decompiled `.cs` files | ~10k |
| Solution | `gameassembly-dumps/gameassembly-dumps.sln` |

**Important:** IL2CPP decompilation is **not** a second copy of `EcsClient` / `XDT*`.
Those modules live in embedded Mono (`ilspy-dumps/`). IL2CPP holds bootstrap, engine,
launcher, and Unity-side code compiled to native.

#### Notable IL2CPP paths

| Path under `gameassembly-dumps/` | Types / topic |
|----------------------------------|---------------|
| `GameApp/XD.Unity.Game/GameApp.cs` | `IsNormalMode()`, hotfix entry, opening video |
| `GameApp/XD.BaseFramework/GameAppHelper.cs` | `GetSession()`, `GetGameApp()`, input/plot services |
| `XDCore/XD.BaseFramework/DebugCache.cs` | `Session`, `GetSessionRoot`, `GetSessionUIDir` (native-side; differs from `XDTGame.Core.DebugCache` in Mono) |
| `Client/Plugins.GameLauncher_Plugins.ScriptsGameLauncher/` | Launcher hotfix manager, tips |
| `Client/GameLauncherUILoadingView.cs`, `GameLauncherUIAlertView.cs` | Launcher UI |
| `Assembly-CSharp/` | Mixed IL2CPP gameplay (when not in Mono modules) |

Methods look like:

```csharp
[Address(RVA = "0x1944110", Offset = "0x1943310", VA = "0x181944110")]
public static string GetSession() { return null; }
```

Use **`tools/cpp2il_out/script.json`** with Il2CppDumper’s Ghidra/IDA scripts to jump to
the native body.

#### Raw IL2CPP artifacts (`tools/cpp2il_out/`)

| File | Use |
|------|-----|
| `DummyDll/*.dll` | Input to ilspycmd; also open directly in ILSpy |
| `dump.cs` | All IL2CPP types in one file — fast text search |
| `script.json` | Method/type addresses for disassemblers |
| `il2cpp.h` | C struct headers |
| `stringliteral.json` | String literal table |

---

## 2. Assembly navigation (where to look in ILSpy)

### 2.1 EcsClient

**Root:** `ilspy-dumps/EcsClient/`

| Area | Path / pattern | Contents |
|------|----------------|----------|
| All configs | `Table*.cs` (thousands at root) | Excel data: `TableFish`, `TableBird`, `TableNpc`, `TableTaskOrder`, … |
| Aggregator | `TableData.cs` | `TableData.GetXxx()`, static fields `TableNpcs`, `TableFish`, … |
| Shared modules | `XDT/Scene/Shared/Modules/**` | Command structs, backpack, pet, animal, bubble, cooking, bird watching |
| ItemNetPair | `XDT/Scene/Shared/Modules/Backpack/ItemNetPair.cs` | `{ uint NetId; int Count; }` for quest submit |
| EcsClient glue | `EcsClient/` | Client-specific types on top of shared |

**Mod uses EcsClient most often via:** `TableData`, `ItemNetPair`, `EStorageType`, `EntityType`, command structs in `XDT.Scene.Shared.Modules.*`.

### 2.2 XDTLevelAndEntity

**Project root:** `ilspy-dumps/XDTLevelAndEntity/XDTLevelAndEntity/`

| Subfolder | Key types |
|-----------|-----------|
| `BaseSystem/EntitiesManager/` | **`Entities`**, **`EntityUtil`** |
| `BaseSystem/InteractSystem/` | **`InteractSystem`**, **`SelectPriorityInfo`** |
| `Gameplay/Component/Gather/` | CollectableObject, CollectableBush, DynamicBush |
| `Gameplay/Component/Fish/` | **HandHoldFishingRod**, FloatComponent, PlayerFishAreaChecker |
| `Gameplay/Component/Equip/` | AxeChecker, HandholdCylinderChecker, tools |
| `Gameplay/Component/Player/` | LocalPlayerComponent, LocalPlayerLookInteractTarget |
| `Gameplay/Component/Bubble/` | BubbleComponent, BubbleMoveComponent |
| `Gameplay/Component/Pickable/`, `Gameplay/Component/Dynamic/` | PickableComponent (view), DynamicComponent — pet poop scan (`PetPoopFeature.cs`); `Gameplay/Interaction/Command/PickupShitCommand` is the manual path |
| `Gameplay/Interaction/` | PlayerInteraction, BackpackBirdCamouflage, BirdCamouflageComponent |
| `GameplaySystem/` | **GameplayApi** (photo mode, fishing API) |
| `Game/GameMode/` | **Character**, GamePhotoMode |
| `EntityView/` | LevelEntityComponent |
| `Utils/` | **EntityHelper** |
| `Core/World/` | **Entity** |
| `XDTGUI.Module.Build/` *(non-`XDTLevelAndEntity` namespace, same assembly)* | **BuildModule** — Pad build hotkeys (§3.19) |
| `Gameplay/Component/Player/` (also) | PlayerStateBuildTps, CraftState |

**ScriptsRefactory** (same assembly or separate paths): `BirdComponent`, `BirdScannableComponent`, `LevelObjectManager`.

### 2.3 XDTDataAndProtocol

**Root:** `ilspy-dumps/XDTDataAndProtocol/XDTDataAndProtocol/`

| Path | Contents |
|------|----------|
| `ProtocolService/WebRequestUtility.cs` | **`SendCommand<T>`** — central outbound command entry |
| `ProtocolService/*/` | Domain managers (see §3) |
| `ComponentsData/` | JigsawPuzzleComponentData, DataCenter, serialized ECS data |
| `Events/` | Event bus |

**ProtocolService subfolders** (useful for search):

`Resource`, `Task`, `BackPack`, `Pet`, `WildAnimal`, `Meow`, `Bubble`, `Throwable` (pet poop pickup: `ThrowableProtocolManager.Pickup`), `ActivityEvent`, `Cooking`, `JigsawPuzzle`, `Insect`, `GamePlay/Bird`, `Login`, `Store`, `Player`, …

### 2.4 XDTGameSystem

**Root:** `ilspy-dumps/XDTGameSystem/XDTGameSystem/GameplaySystem/`

| Module | File / class | Mod |
|--------|--------------|-----|
| `BackPack/` | **BackPackSystem** | Bag, auto sell, daily quest, wild feed |
| `Tool/` | **ToolSystem** | Auto repair, equip rod/axe/net, fishing |
| `Pet/` | **PetSystem** | Pet feed |
| `WildAnimal/` | **WildAnimalSystem** | Wild animal feed |
| `Bird/` | BirdWatchingSystem, BirdManager | Bird farm |
| `Cooking/` | CookingSystem | Net cook (PrepareCooking) |
| `JigsawPuzzle/` | **JigsawPuzzleSystem** | Puzzle solver |
| `Insect/` | LevelInscetManager (typo in game) | Insect net farm |
| `SelfRoom/` | SelfRoomSystem | Join town / room helpers |
| `Shop/` | `ShopSystem`, `ShopItemData` | Auto buy (UI), **buy-all coin** (`ShopBuyAllFeature.cs`) |

### 2.5 XDTGameUI

**Root:** `ilspy-dumps/XDTGameUI/` (panels under `XDTGame.UI.Panel.*`)

| Panel | Mod |
|-------|-----|
| ScannerStatusPanel | Bird farm — scanner status |
| BagPanel | Warehouse bypass, bag automation |
| TrackingPanel / TrackingCatPlay | Cat play automation |
| CatPlayStatusPanel, DogPlayStatusPanel | Pet play |
| DressShopPanel, FaceShopPanel, ShopPanel, WeatherExchangeShopPanel | Force-open shop; **DressShopPanel** = clothing buy-all (`storeId` **5**) |
| BuildStatusPanel (+ `XDTGame.Auto/BuildStatusPanel_Auto`) | Pad build hotkeys — button→API mapping and node paths for the UI-click fallback (see §3.19) |

**UIManager:** `XDTGame.Core.UIManager` — AuraMono `GetView<T>()`.

### 2.6 EcsSystem

| Type | Mod |
|------|-----|
| `EcsSystem.World.XDTownClientNetworkManager` | Bird photo ACK probe, pet play |
| `EcsSystem.XD.GameGerm.Ecs.Boost.Client.ClientNetworkManager` | Fallback network manager |

---

## 3. Type catalog with mod interaction

Below: **only types the mod actually resolves or patches**. For each: dump path, feature, access method, members called.

---

### 3.1 Network and infrastructure

#### `WebRequestUtility`
- **Dump:** `XDTDataAndProtocol/.../ProtocolService/WebRequestUtility.cs`
- **Namespace:** `XDTDataAndProtocol.ProtocolService`
- **Runtime:** **embedded Mono only** — absent from IL2CPP interop on most builds
- **Features:** Bubble spawn, bird photo, net cook, homeland farm commands, **fishing Instant Catch (Reliable buoy)**
- **Access:** **R** (when AppDomain has type) + **H** + **S** (managed) + **A** (AuraMono inflate `SendCommand<T>` or protocol-manager invoke)
- **How (managed — when types load):**
  1. `FindHomelandFarmRuntimeType("WebRequestUtility", "XDTDataAndProtocol.ProtocolService")` or `ResolveHomelandFarmManagedType`
  2. Static generic `SendCommand` (3 parameters, include `NonPublic`) → `MakeGenericMethod(commandType)` → `Invoke`
- **How (AuraMono — default for Mono-only sessions):**
  1. `FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.WebRequestUtility")`
  2. Inflate `SendCommand<T>` with command class from **EcsClient** image — see [TYPE_RESOLUTION.md](./TYPE_RESOLUTION.md) § Instant Catch
  3. Or call `*ProtocolManager` static method that wraps `SendCommand` internally (`DrawUploadFeature`, `FishingProtocolManager.UpdateFloatPosition`)
- **Harmony:** prefix on generic `SendCommand` — bubble location rewrite (`BubbleFeature.cs`)
- **Files:** `BubbleFeature.cs`, `HomelandFarmFeature.cs`, `HeartopiaComplete.Fishing.cs`, `DrawUploadFeature.cs`

#### `UpdateRodBuoyPositionNetworkCommand` (fishing buoy geometry)
- **Dump:** `EcsClient/.../XDT.Scene.Shared.GamePlay.Fishing/UpdateRodBuoyPositionNetworkCommand.cs`
- **Runtime:** struct in **EcsClient** Mono image — **not** resolvable via `FindLoadedType` alone
- **Features:** Instant Catch — re-send buoy geometry with collapsed `SuccessLength` on **Reliable** channel
- **Access:** **A** — `FindAuraMonoClassByFullName("XDT.Scene.Shared.GamePlay.Fishing.UpdateRodBuoyPositionNetworkCommand")` + AuraMono `SendCommand` inflate
- **Related:** `FishingProtocolManager.UpdateFloatPosition` / `NotifyFloatInWater` (same command, **Unreliable** — game default)
- **File:** `HeartopiaComplete.Fishing.cs`

#### `ChannelType`
- **Dump:** `XD.GameGerm.Network` (often in Client/EcsSystem assemblies)
- **Access:** **R**
- **How:** third argument to `SendCommand`; enum `Reliable`, etc.

#### `XDTownClientNetworkManager` / `ClientNetworkManager`
- **Dump:** `EcsSystem/...`
- **Features:** Bird farm server ACK, pet play
- **Access:** **R** — instance fields/methods via reflection

---

### 3.2 ECS — entities and interact

#### `Entities`
- **Dump:** `XDTLevelAndEntity/.../BaseSystem/EntitiesManager/Entities.cs`
- **Features:** Aura farm, radar, bird/insect scan, net cook entity enum, bubble entity query
- **Access:** **R**, **A**, **G**
- **How (R):**
  - `FindLoadedType` + shape check (`GetComponents`, `SphereQueryEntities`)
  - Static `GetComponents<T>()`, `SphereQueryEntities`, create/destroy — `Invoke`
- **How (A):**
  - `FindAuraMonoImage("XDTLevelAndEntity")` → class `Entities` → `get_Instance` → instance methods
  - Collection walk via `TryEnumerateAuraMonoCollectionItems` (HC)
- **Key methods (from dump):** entity factory, physics queries, VFX, `GetComponents` patterns

#### `EntityUtil`
- **Dump:** `.../EntityUtil.cs`
- **Features:** Bird farm, insect, radar metadata, player entity lookup
- **Access:** **R**, **A**
- **How:** static/instance `GetEntity`, `GetSelfPlayerEntity`, `GetLevelObject(netId)` — reflection or AuraMono hierarchy walk

#### `EntityHelper`
- **Dump:** `XDTLevelAndEntity/Utils/EntityHelper.cs`
- **Features:** Aura farm — interact target list
- **Access:** **R**, **A**
- **How:**
  - `GetPlayerInteractTargetList(...)` — managed Invoke
  - `GetLevelObjectOwner`, `GetLevelObject` — AuraMono `mono_runtime_invoke`
- **File:** `AuraFarm.cs`

#### `Entity`
- **Dump:** `XDTLevelAndEntity/Core/World/Entity.cs`
- **Features:** Bird/insect/puzzle component enumeration
- **Access:** **A**
- **How:** `GetAllComponents()`, `get_alived`, `get_spawned`, `GetNetId` / `get_netId` — AuraMono on each entity object

#### `InteractSystem`
- **Dump:** `.../InteractSystem/InteractSystem.cs`
- **Features:** Aura farm, foraging interact context
- **Access:** **R**, **A**
- **How:**
  - Instance: `get_Instance` / field `_instance`
  - Fields: `_currentSelectTarget`, `_focusLevelObjects`, `_selected`, `_selectPriorityInfoArray`, `interactCylinder`
  - `GetInteractTargetList`, `get_player`
  - AuraMono: same fields via `mono_field_get_value` / invoke
- **File:** `AuraFarm.cs`, `HC`

#### `SelectPriorityInfo`
- **Dump:** next to InteractSystem
- **Features:** Aura — interact target priority
- **Access:** **R**, **A**

#### `LevelObjectManager` / `LevelObjectTag`
- **Dump:** `ScriptsRefactory.LevelAndEntity.LevelObjectManager`, `EcsClient...LevelObjectTag`
- **Features:** Aura farm — resource owner netId
- **Access:** **R**

#### `CollectableObjectComponent` / `CollectableBushComponent` / `DynamicBushComponent`
- **Dump:** `Gameplay/Component/Gather/`
- **Features:** Aura farm, radar labels
- **Access:** **R** — `Entities.GetComponents` scan

#### `Cylinder` (scene query)
- **Dump:** `XDTGame.Core.SceneQuery.Cylinder` or `XDT.Physics.Cylinder`
- **Features:** Aura — interact overlap cylinder
- **Access:** **R**

---

### 3.3 Resources — aura / foraging / chop-mine

#### `ResourceProtocolManager`
- **Dump:** `XDTDataAndProtocol/.../ProtocolService/Resource/ResourceProtocolManager.cs`
- **Features:** **Aura farm** (gather, chop, mine)
- **Access:** **R**, **A**
- **How:**
  - **R:** `FindTypeByName` / `FindTypeBySignature` → static methods:
    - `SendPickBushCommand(uint ownerNetId)`
    - `SendAttackTreeCommand(uint ownerNetId, bool isCombo)`
    - `SendHitStoneCommand(uint ownerNetId, bool isCombo)` — stones and **meteor logic parents** (not view `ownerNetId`)
  - **A:** `mono_class_get_method_from_name(resourceClass, "SendPickBushCommand", 1)` → `mono_runtime_invoke(null, args)`
- **Flow:** AxeChecker / interact lists → resolve owner netId → classify (bush/tree/stone/meteor) → 20ms cooldown → send command (server authoritative)
- **File:** `AuraFarm.cs`

#### `AxeChecker` / `HandholdCylinderChecker`
- **Dump:** `Gameplay/Component/Equip/`
- **Features:** Aura — axe range check, primary target discovery (`PhysicalSelect` → level object shapes)
- **Access:** **A** (Mono class resolve)
- **File:** `AuraFarm.cs` — `TryCollectAuraOwnerTargetsViaMonoAxeChecker`

#### `CollectableMeteoriteViewComponent` / `CollectableMeteoriteLogicComponent` / `MeteoriteLogic`
- **Dump:** `Gameplay/Component/Gather/`
- **Features:** Aura farm — meteor parent resolution (`parentEntity`, `_viewEntity` links)
- **Access:** **A** (Mono entity/component walk), partial **R** (`DataCenter.TryGetComponentData` for `CollectableMeteoriteComponentData`)
- **Protocol:** `ResourceProtocolManager.SendHitStoneCommand(parentNetId)` — not pick bush / not F-interact
- **Scene props:** `p_rock_meteorite*` GameObjects — live position scan for classification

#### `LocalPlayerComponent` / `LocalPlayerLookInteractTarget`
- **Dump:** `Gameplay/Component/Player/`
- **Features:** Aura — local player and look-target
- **Access:** **A**

---

### 3.4 Fishing

#### `HandHoldFishingRod`
- **Dump:** `Gameplay/Component/Fish/HandHoldFishingRod.cs`
- **Features:** Auto fishing — rod state (indirectly via host)
- **Access:** **R**, **A** (component scan on player equip)
- **How:** HC finds handhold class name containing `HandHoldFishingRod`; reads motion/fish state via reflection/AuraMono on player components
- **Related in dump:** `FloatComponent`, `PlayerFishAreaChecker`, `FishLine`

#### `FishingSubState`
- **Dump:** `XDT.Scene.Shared.Creatures.FishingSubState` (enum, EcsClient/shared)
- **Features:** Auto fishing — `Waiting`, `Battle`, hook states
- **Access:** **R**, **N**
- **How:**
  - `FindLoadedType` + `Enum.Parse` for grace/recast logic
  - IL2CPP enum read when managed enum unavailable
- **Files:** `HC`, `AutoFishingFarm.cs` (via host)

#### `GameplayApi`
- **Dump:** `XDTLevelAndEntity/GameplaySystem/GameplayApi.cs`
- **Features:** Bird photo mode resolution (fallback path)
- **Access:** **R**
- **How:** static/instance `photoMode` property → `GamePhotoMode`

#### Fish shadows (world objects)
- **Dump:** prefab/components in level entity (no single class — scan by name/tag)
- **Features:** Auto fishing target selection
- **Access:** **G** + **R**
- **How:**
  - `GetCachedFishShadowTargetObjects()` — `FindObjectsOfType<GameObject>` + `ShouldTrackFishShadowObject`
  - Scoring by distance, visual priority, occupancy (`TryGetFishShadowOccupancy`)
- **File:** `HC` (~line 18191+)

#### `TrySetFishingPressed` (mod API on host, not a game type)
- **Game targets:** fishing UI button / motion state — resolved via **A** on player/fishing state objects
- **How:** `TrySetFishingPressedMono` → `TrySetFishingStateButtonPressedMono` — AuraMono bool pulse; **not** Harmony Input patches
- **File:** `HC` (~line 20000+), `AutoFishingFarm.cs`

#### `FishingProtocolManager` / Instant Catch
- **Dump:** `XDTDataAndProtocol/.../ProtocolService/Fishing/FishingProtocolManager.cs`
- **Features:** Cancel fishing (AuraMono); **Instant Catch** buoy geometry spoof
- **Access:** **A**
- **How:**
  - `UpdateFloatPosition` → `UpdateRodBuoyPositionNetworkCommand` via `SendCommand` (**Unreliable**) — used as fallback in `TryArmFishingInstantCatch`
  - Reliable path: AuraMono inflate `WebRequestUtility.SendCommand<UpdateRodBuoyPositionNetworkCommand>` with `ChannelType.Reliable` — see [TYPE_RESOLUTION.md](./TYPE_RESOLUTION.md) § 2b
  - Buoy position: `HandHoldFishingRod.GetFloatPosition()` (AuraMono on equipped handhold); player geometry from local position + `direction = player - buoy`
- **Files:** `HeartopiaComplete.Fishing.cs`, `AutoFishingFarm.cs` (`autoFishInstantCatch` config)

#### `ToolSystem`
- **Dump:** `XDTGameSystem/GameplaySystem/Tool/ToolSystem.cs`
- **Features:** Equip rod/axe/net, auto repair durability. Player-tool restore for the three farms lives in `FarmToolBroker`, not in the farm `SetEnabled` path.
- **Access:** **R**, **A**
- **How:**
  - **R:** `DataModule<ToolSystem>.Instance`, `GetCurrentTool()` → tool id, durability fields
  - **A:** `TryResolveAuraMonoModule("...ToolSystem")` → `GetCurrentTool` invoke
- **Files:** `HC`, farms

#### `EcsService`
- **Dump:** `XDTDataAndProtocol.ProtocolService/EcsService.cs`
- **Features:** Service locator for all `I*Service` / `ClientSystem.*` injects; Daily Claims sign-in, town guide, mail
- **Access:** **A** — `EcsService.TryGet<T>` via AuraMono generic inflation (managed `FindLoadedEcsServiceType` often null under BepInEx)
- **How:** `FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.EcsService")` → inflate `TryGet` → invoke; see [GAME_TYPES_AND_SERVICES.md](./GAME_TYPES_AND_SERVICES.md)
- **Not:** `Managers._serviceDic` — services are **not** registered there

#### `IOperationActivityCenterService` / `OperationActivityCenterClientService`
- **Dump:** `XDTDataAndProtocol.../IOperationActivityCenterService.cs`, `EcsSystem/ClientSystem.OperationActivityCenter/OperationActivityCenterClientService.cs`
- **Features:** Daily Claims sign-in state (`GetAliveActivityIds`, `GetActivityNodeStateById`)
- **Access:** **A** via `EcsService.TryGet<IOperationActivityCenterService>`

#### `ITownGuidesService` / `TownGuidesClientService`
- **Dump:** `XDTDataAndProtocol.../ITownGuidesService.cs`, `EcsSystem/ClientSystem.TownGuides/TownGuidesClientService.cs`
- **Features:** Daily Claims town guide (`GetAllChapterInfo`, `GetChapterInfo`)
- **Access:** **A** via `EcsService.TryGet<ITownGuidesService>`

#### `IMailClientService` / `MailServiceClient`
- **Dump:** `XDTDataAndProtocol.../IMailClientService.cs`, `EcsSystem/ClientSystem.Mail/MailServiceClient.cs`
- **Features:** Daily Claims mail probe (`IsAnyRewardable`, `GetMails`)
- **Access:** **A** via `EcsService.TryGet<IMailClientService>`

#### `BattlePassSystem` / `BattlePassProtocolManager`
- **Dump:** `XDTGameSystem.../BattlePassSystem.cs`, `XDTDataAndProtocol.../BattlePassProtocolManager.cs`
- **Features:** Daily Claims mini BP + loop state; claim via protocol or `SendCommand`
- **Access:** **A** — `DataModule<BattlePassSystem>.Instance` + static protocol invoke

---

### 3.5 Birds

#### `BirdScannableComponent`
- **Dump:** `ScriptsRefactory/.../BirdScannableComponent.cs`
- **Features:** Bird farm, radar, vacuum
- **Access:** **R**, **A**
- **How:** `Entities.GetComponents<BirdScannableComponent>()` or AuraMono entity component walk

#### `BirdComponent`, `PerchBirdComponent`, `BirdCamouflageComponent`, `LevelEntityComponent`
- **Dump:** see §2.2
- **Features:** Bird scan filters, camouflage skip
- **Access:** **A** — `GetAllComponents` on entity
- **How:** A photo target, radar bird, and Combined Farm census bird need `BirdComponent._levelEntityComponent`. `BirdComponent.OnSpawn` stores that field; `OnBeforeDestroy` clears it. The leftover entity can still have `LevelEntityComponent`. `BirdScannableComponentData` has only `pose` and `isPendant` and is not a staticId source.

#### `BirdWatchingSystem` / `BirdManager`
- **Dump:** `XDTGameSystem/GameplaySystem/Bird/`
- **Features:** Bird farm runtime state
- **Access:** **R**

#### `ScannerStatusPanel`
- **Dump:** `XDTGameUI` — `XDTGame.UI.Panel.ScannerStatusPanel`
- **Features:** Bird farm — equipped scanner detection
- **Access:** **R** — UI instance fields

#### `TakingBirdPhotoCommand`
- **Dump:** `EcsClient/XDT/Scene/Shared/Modules/BirdWatching/` (command struct)
- **Features:** Bird photo send
- **Access:** **R** + **S** + shape validation `IsBirdPhotoCommandShape`
- **How:** `Activator.CreateInstance` → fill fields → `WebRequestUtility.SendCommand`. Send requires `BirdComponent._levelEntityComponent` on the bird. `TakingBirdPhotoResultEvent.errorCode` `BirdNotExist` (1) blacklists the attempted netId for 60 s, including Spam Capture.

#### `BirdProtocolManager`
- **Dump:** `ProtocolService/GamePlay/Bird/BirdProtocolManager.cs`
- **Features:** Bird photo submit, multi-catch
- **Access:** **R**, **A**
- **How:** static method invoke OR AuraMono `FindAuraMonoClassByFullName`. Command `BirdNetId` is `0` when `BirdStandNetId != 0` or the entity netId is local (`>= 4000000000`, `NetId.IsLocal`). `BirdWatchingSystem.SavePhotoData` does the same; sending the local id makes the server return `BirdErrorCode.BirdNotExist`. Photo send also requires `BirdComponent._levelEntityComponent`; `BirdNotExist` blacklists the attempted netId for 60 s even in Spam Capture.

#### `BirdPhotoDetailInfo`
- **Dump:** shared module bird watching
- **Features:** Perfect photo / exchange data
- **Access:** **A** — native struct alloc

#### `BirdPhotoExchangeData`
- **Dump:** `EcsClient/.../ItemExchange/BirdPhotoExchangeData.cs`
- **Features:** `BirdPhotoSubmitFeature`
- **Access:** **A**

#### `BackpackBirdCamouflage`
- **Dump:** `XDTLevelAndEntity/Gameplay/Interaction/BackpackBirdCamouflage.cs`
- **Features:** Bird vacuum / backpack camouflage interaction
- **Access:** **A**

#### `GamePhotoMode` / `Character`
- **Dump:** `Game/GameMode/`
- **Features:** Photo mode for bird camera
- **Access:** **R**, **A**
- **How:** `UpdateAllComponent` AuraMono on photo mode instance

#### `BirdAIClientService`
- **Dump:** `EcsSystem/ClientSystem/Bird/`
- `BirdAIClientService.SetBirdIgnoreAlert(bool)` — Calm Creatures toggle (`CalmCreaturesFeature.cs`)
- **Access:** **A** — AuraMono static invoke

---

### 3.6 Insects

#### `ServerInsectComponent` / `InsectAIStateComponent`
- **Dump:** `EcsClient/XDT/Scene/Shared/Modules/InsectCatching/`
- **Features:** Insect net farm — alived/spawned/state filter
- **Access:** **A** on entity components

#### `InsectProtocolManager`
- **Dump:** `ProtocolService/Insect/`
- **Features:** Catch commands (via host scan + protocol)
- **Access:** **A**, **R**
- **Catch wire:** `CatchingInsect` → `CatchingInsectCommand`. Serialize order is `BubbleId` (packed int), `InsectNetIds` (max 10), `IsSelected`, `Positions` (max 10, parallel to the net ids), `UsePressCoolDown`, `WithNoAlertInsect`. The farm sends `BubbleId = 0`, both bools false, and the insect's own position. **Extend catch range** replaces every `Positions` entry with one point 3 m in front of the body. Measured 2026-11-17: the server then confirms catches at any real distance, so the check uses that vector. `ServerInsectComponent` replicates only `InsectStaticId` and `PointResUId`. `InsectFly` / `InsectMove` update local `DataCenter` and a local event; they do not `SendCommand`.

#### `LevelInscetManager` (game typo)
- **Dump:** `XDTLevelAndEntity/GameplaySystem/Insect/`
- **Features:** Insect farm bug dictionary — `FindInRangeBugs`, `GetCatchingInsects`
- **Access:** **R**, **A**
- **File:** `HC`, `InsectNetFarm.cs`

#### `InsectAIClientService`
- **Dump:** `EcsSystem/ClientSystem/InsectCatching/`
- `InsectAIClientService.SetInsectIgnoreAlert(bool)` — Calm Creatures toggle (`CalmCreaturesFeature.cs`)
- **Access:** **A** — AuraMono static invoke

---

### 3.7 Bubbles

#### `BubbleComponent` / `BubbleMoveComponent`
- **Dump:** `Gameplay/Component/Bubble/`
- **Features:** Radar, ESP, spawn helpers
- **Access:** **R**, suffix scan `FindBubbleComponentRuntimeType`

#### `CreateBubbleNetworkCommand` / `CreateActivityEventPersonalRewardBubbleNetworkCommand`
- **Dump:** `EcsClient/XDT/Scene/Shared/Modules/Bubble/`
- **Features:** Bubble spawn at player
- **Access:** **S** + **H** (Harmony rewrites `location` on SendCommand)

#### `ActivityEventProtocolManager`
- **Dump:** `ProtocolService/ActivityEvent/`
- **Features:** `CreateActivityBubble` — fast bubble gen
- **Access:** **A** + native **H** (`BubbleMonoNativeHook` detour on method thunk)

#### `BubbleProtocolManager`
- **Dump:** `ProtocolService/Bubble/`
- **Features:** `CreateBubble(Vector3)`
- **Access:** **A** + native hook

#### `ActivityEventModule` (time counter field)
- **Features:** Fast bubble gen — field `ActivityEventTimeCounter` via AuraMono
- **Access:** **A**

#### `IBubbleService` / bubble client services
- **Features:** Radar GM list `GmGetAllBubble` (optional)
- **Access:** **R** — `FindLoadedBubbleServiceType`

---

### 3.8 Inventory, bag, auto sell

#### `BackPackSystem`
- **Dump:** `XDTGameSystem/GameplaySystem/BackPack/BackPackSystem.cs`
- **Features:** Bag tab, warehouse transfer, auto sell, daily quest, wild feed, auto eat
- **Access:** **R**, **A** (primary for enumeration)
- **How:**
  - **A:** `TryResolveAuraMonoModule("XDTGameSystem.GameplaySystem.BackPack.BackPackSystem")`
  - Methods: `GetAllItem(EStorageType)` arity 1 or 0; `CheckSubmitItem`, `CheckSubmitItems`; `GetItemPrice()`
  - `TryEnumerateAuraMonoCollectionItems` on returned `List<BackpackItem>`
  - **R:** managed `Instance` + same methods when Mono fails
- **Storage:** `EStorageType.Backpack = 1`, `Warehouse = 2`

#### `BackpackItem` / `BackpackItemData`
- **Dump:** `XDTGameSystem/UISystem/BackPack/`, internal `_itemData` in BackPackSystem
- **Features:** Stack fields: `netId`, `count`, `staticId`, `starRate`, lock flags
- **Access:** **R**, **A** field reads

#### `BackpackProtocolManager`
- **Dump:** `ProtocolService/BackPack/`
- **Features:** `MoveBatchBackpackItems(Dictionary<uint,int>, targetStorage)` — max 256 stacks
- **Access:** **R**, **A**, **S**

#### `ItemNetPair`
- **Dump:** `EcsClient/XDT/Scene/Shared/Modules/Backpack/ItemNetPair.cs`
- **Features:** Daily quest submit list
- **Access:** **A** (native list build), **N** (IL2CPP `GetIl2CppClass`), **R** (managed fallback)
- **How (A):** alloc struct pairs → `List<ItemNetPair>.Add` via Mono; **do not** use `mono_class_bind_generic_parameters`
- **File:** `DailyQuestSubmitFeature.cs`

#### `EStorageType`
- **Dump:** `EcsClient.XDT.Scene.Shared.Data.StaticPartial.EStorageType`
- **Access:** **R**, **A** enum box

#### `TableData` (inventory-related)
- **Methods used:** `GetItemPrice` context via items; `GetGameTask`; table row lookups for food/pet/sell filters
- **Access:** **R**, **A**, **N**

#### `BagPanel` / bag UI modules
- **Features:** Warehouse bypass, bulk selector, Win32 click automation
- **Access:** **A** (`UIManager.GetView`), **W**, **H** (sprite postfix on `Image.set_sprite` for bulk selector)

#### `RewardUtility` (item icon names)
- **Dump:** `XDTDataAndProtocol/XDTGameSystem.Utilities/RewardUtility.cs` (namespace `XDTGameSystem.Utilities`, image **XDTDataAndProtocol**)
- **Features:** Direct item-icon loading — `GetIconName(int staticId, int step)` = the exact resolver BagPanel cells use; full chain in [ITEM_ICON_PIPELINE.md](./ITEM_ICON_PIPELINE.md)
- **Access:** **A** — static invoke, two int args, string return
- **File:** `HeartopiaComplete.GameIcons.cs`

#### `ResManager` (IL2CPP asset loader)
- **Dump:** `gameassembly-dumps/ResManager/ScriptsRefactory.ResSystem/ResManager.cs`; interop stub `BepInEx/interop/ResManager.dll` / `Il2CppResManager.dll` (Mono-side `XDTBaseService.ResourceManager` just icalls into it via EngineWrapper)
- **Features:** Direct item-icon loading — `HasAsset(string)`, `LoadSpriteAsync(string, Action<Sprite>)` (async-only, key `ui_item_normal_<iconName>`), `UnLoadAsync(int token)`
- **Access:** **R** (interop static reflection) + Il2CppInterop `DelegateSupport` callback (rooted until fired)
- **File:** `HeartopiaComplete.GameIcons.cs`

---

### 3.9 Quests and tasks

#### `TaskProtocolManager`
- **Dump:** `ProtocolService/Task/TaskProtocolManager.cs`
- **Features:** Daily quest item delivery
- **Access:** **A** (primary), **R**
- **Methods:**
  - `ClientSubmitNpcTaskItem(taskId, npcId, List<ItemNetPair>)` — arity variants probed
  - `ClientSubmitTaskItem` — fallback
- **File:** `DailyQuestSubmitFeature.cs`

#### Submit target tables
- **Dump:** `TableTaskOrder`, `TableSubmitTargetItem`, `TableGameTask` via `TableData`
- **Access:** **A** `GetGameTask(taskId)`, **R**

---

### 3.10 Pets

#### `PetSystem`
- **Dump:** `XDTGameSystem/GameplaySystem/Pet/PetSystem.cs`
- **Features:** Feed all pets
- **Access:** **R**, **A**
- **How:** enumerate pets by staticId → build `List<uint>` netIds → protocol feed

#### `PetProtocolManager`
- **Dump:** `ProtocolService/Pet/`
- **Features:** Feed, dog tease QTE
- **Access:** **R**, **A**
- **Methods:** feed batch; `TeaseQte` (PetPlay)

#### `MeowProtocolManager`
- **Dump:** `ProtocolService/Meow/`
- **Features:** Cat tease QTE
- **Access:** **R**, **A**

#### `PetType`, `EntityType`
- **Dump:** shared modules / EcsClient
- **Features:** Filter cats/dogs
- **Access:** **R**, **A**

#### `TableData.GetDogLearningMotion` / `GetDogmotion`
- **Features:** Dog train automation
- **Access:** **A**, **R**
- **File:** `PetPlayFeature.cs`

#### UI: `TrackingCatPlay`, `CatPlayStatusPanel`, `DogPlayStatusPanel`
- **Features:** Auto cat play / dog train
- **Access:** **A** — `UIManager.GetView`, enumerate question cells, `RemoveQuestionCell`

---

### 3.11 Wild animals

#### `WildAnimalSystem`
- **Dump:** `XDTGameSystem/GameplaySystem/WildAnimal/WildAnimalSystem.cs`
- **Features:** Trough feed plans, roster rows (`WildAnimalRosterFeature.cs`)
- **Access:** **R**, **A**
- **How:** get animal groups collection → fullness ratio → feed command
- **Roster:** `GetUnlockedAnimals` + `GetFullness` / `GetFeedTroughCapacity` per group; favourites +
  display name come from `TableAnimalGroup` (`favoriteFood`, `groupName`) via
  `TryGetWildAnimalGroupMeta`, food names from `TableData.GetEntity(id).name`

#### `AnimalFeedPanelLogic` — open the feeding panel for one animal
- **Dump:** `XDTGameUI/XDTGame.UI.Panel/AnimalFeedPanelLogic.cs`
- **Features:** Animal Care roster "FEED PANEL" button — **File:** `WildAnimalRosterFeature.cs`
- **Access:** **A** — `StartLogic(uint)` is a plain static Mono method (no generic to inflate)
- **Game's own chain:** interact **30** `FeedTroughCommand` → `PlayerStateFeedWildAnimal.Enter(troughNetId)`
  → `G2UOpenInteractPanelEvent{panelName="FeedTroughPanel"}` → `DefaultModule` →
  `AnimalFeedRequestedEvent` → `UIEventBridge.OnAnimalFeedRequested` → `AnimalFeedPanelLogic.StartLogic`.
  The mod calls the **last hop only** — no player state, no camera, no server handshake.
- **⚠ Addressed by the TROUGH's netId, not the animal's.** `InitFeedData` reads
  `FeedTroughComponentData(netId)` for the group and **falls back to `AnimalGroup.Panda`** when that
  read misses — never call it with a netId you have not resolved.
- **Trough netId (primary):** `WildAnimalProtocolManager.GetFeedTrough(AnimalGroup)` → `EcsEntity` →
  `XD.GameGerm.Ecs.Boost.Extensions.EcsEntityExtensions.GetNetId`. `GetFeedTrough` is **`private
  static`** — still invokable, `mono_runtime_invoke` ignores visibility. Backed by
  `IWildAnimalService`'s `FeederGroupProperty` filter, so it works wherever the server has synced
  the trough. Guard with `XD.GameGerm.Ecs.EcsEntityExtensions.IsAlive` (⚠ a **different** class
  from the `Boost.Extensions` one).
- **Trough netId (fallback only):** `Entities.GetComponents<FeedTroughComponent>` → `component.entity`
  → netId → `AnimalProtocolManager.GetNetworkEntity` → `AnimalUtil.GetGroup`. ⚠ `GetComponents<T>` is
  `where T : ViewComponent` — it sees only troughs the client has **spawned** (ones you stand next
  to), which is why a scan-only implementation reported "not loaded here" nearly everywhere.
- **No trough at all (group spoof):** two entities exist per group — the **species** entity
  (player-owned `OwnerComponent` + `SpeciesGroupProperty`, present for every unlocked group, carries
  `FeederFullnessComponent`, which is why `GetFullness(group)` works anywhere) and the **feeder**
  entity (world object, streams with its map section). Only the panel is bound to the feeder, and
  there is **no netId to substitute**: `SpawnSpecies` never calls `DataCenter.AddEntity` (only
  `Spawn`, for animals, does), so writing `FeedTroughComponentData` onto the species netId no-ops —
  tried live, read-back returned 0. ❌ Do not retry.
  Shipped instead: a **NativeDetour on the inflated
  `DataCenter.TryGetComponentData<FeedTroughComponentData>`**, armed with the target group for one
  synchronous `StartLogic` call and disarmed in a `finally`; the panel is opened with netId 0.
  Value-type instantiation ⇒ non-shared ⇒ **no hidden rgctx**, native shape
  `byte(NetId, FeedTroughComponentData*)` (declare the netId arg `IntPtr` so pass-through forwards
  the full register). netId 0 is safe — the only other consumer is the panel's per-frame
  `EntityPositionViewModel`, which is null-safe.

#### `WildAnimalProtocolManager`
- **Dump:** `ProtocolService/WildAnimal/WildAnimalProtocolManager.cs`
- **Feed:** `List<uint>` food net ids per group — **File:** `WildAnimalFeedFeature.cs`
- **Gifts (mod):**
  - `HaveGift()` → `IWildAnimalService.HaveGift()` — pending `AnimalGroup` list (red dots)
  - `HaveGift(EcsEntity)` — `AnimalGiftComponent` + visit daily limits
  - `SpawnGift(EcsEntity, AnimalGroup)` — creates level entity with interact 31 + `WildAnimalGiftComponentData`
- **Access:** **A** (AuraMono invoke in `WildAnimalGiftFeature`)
- **Not used by mod:** managed `EcsService.TryGet<IWildAnimalService>` (BepInEx interop gap)

#### `IWildAnimalService`
- **Dump:** `ProtocolService/WildAnimal/IWildAnimalService.cs`
- **Vanilla gift enumeration:** `GetGifts()`, `GetAnimals(AnimalGroup)`, `HaveGift()`
- **Mod:** reference only — implementation not called; mod uses ECS entity scan + `AnimalUtil` instead

#### `AnimalUtil`
- **Dump:** `EcsClient/XDT/Scene/Shared/Modules/Animal/AnimalUtil.cs`
- **Gift scan:** `IsGiftBox(EcsEntity)`, `GetGroup(EcsEntity)` → `GiftBoxGroupProperty.Group` or animal group
- **Access:** **A**
- **File:** `WildAnimalGiftFeature.cs` (entity scan primary path)

#### `AnimalProtocolManager`
- **Dump:** `ProtocolService/Animal/AnimalProtocolManager.cs`
- **Gifts:** `GetNetworkEntity(uint)`, `TakeGift(uint)` → `AnimalGiftTakeNetworkCommand`
- **Access:** **A**
- **File:** `WildAnimalGiftFeature.cs`

#### `WildAnimalGiftCommand`
- **Dump:** `XDTLevelAndEntity/Gameplay/Interaction/Command/WildAnimalGiftCommand.cs`
- **Interact id:** 31
- **IsDisplayable:** `DataCenter` `WildAnimalGiftComponentData.value` or `WildAnimalComponentData.haveGift`
- **OnExecute:** `AnimalProtocolManager.TakeGift(ownerNetId)`
- **Mod:** not hooked — mod replicates claimability via `AnimalUtil` + `HaveGift(entity)` on network entities

#### `GiftBoxGroupProperty`
- **Dump:** `EcsClient/.../GiftBoxGroupProperty.cs` (struct, field `AnimalGroup Group`)
- **Mod:** read indirectly via `AnimalUtil.GetGroup` on gift box entities

#### `AnimalGroup`
- **Dump:** `XDT.Scene.Shared.Modules.Animal.AnimalGroup`
- **Features:** Group id / name for feed plans
- **Access:** **R**, **A**

#### `TableAnimalGroup`, `TableAnimalFoodThough`, etc.
- **Features:** Feed eligibility via `TableData`
- **Access:** **R**, **A**

---

### 3.12 Cooking (net cook / mass cook)

#### `CookingSystem`
- **Dump:** `XDTGameSystem/GameplaySystem/Cooking/`
- **Features:** Mass cook at stoves
- **Access:** **A**, **R**
- **Methods:** `PrepareCooking(cookerNetId, recipeId, materials...)` — AuraMono primary
- **Recipe ingredient model** (`CookingRecipeDetail` / `MaterialSlot` / `GetMaterialSlotData`):
  - `TableCookingRecipe.ingredients` is a flat `int[]`, **one entry per required unit** (no per-slot count); `materialSlots.Length == ingredients.Length`, and `CookPanel` renders one slot per entry.
  - Entry **≥ 100** → `SlotType.Specific`, `slot.materialId` = concrete item id. Entry **< 100** → `SlotType.MaterialType`, `slot.materialType = (FoodMaterialType)id` with `materialId == 0` (the **"any &lt;category&gt;"** slot, e.g. "any fish").
  - `FoodMaterialType`: Vegetable=0, Fruit=1, AquaticProducts=2, Meat=3, Fish=4, Dairy=5.
  - Category match = `CookingSystem.CheckFoodTypeSatisfied(itemStaticId, type)` → `TableData.GetIngredients(id).foodMaterial.Contains((int)type) && canBeCooked` (`TableIngredients { id, int[] foodMaterial, bool canBeCooked }`).
  - Mod move/max-quantity (`HeartopiaComplete.NetCook.cs`): `NetCookIngredientRequirement{IsCategory,MaterialType}`, `BuildNetCookDemands`, `NetCookItemMatchesCategory` (cached `CheckFoodTypeSatisfied` via AuraMono). Earlier code keyed only on `materialId`, so category slots (id 0) were dropped → "any fish" never moved and category-repeated units undercounted.
- **Universal Ingredient** (万能食材, **46999** = `CookingSystem.MagicIngredientId` / `CookingConfig.magicIngredientId`; the neighbouring 46998 is the unrelated Magic Spice carried by `PrepareCooking(useMagicSpice)`):
  - Substitutes **any** slot, specific or category, but the game never fills it by itself — `AutoSelectMaterial` skips `staticId == 46999` outright, and `Ingredients[46999].foodMaterial = [99]` sits outside `FoodMaterialType` 0..5 so `CheckFoodTypeSatisfied` rejects it for every category too (it can never be double-counted as category stock).
  - `GetSlotMaterials(slotIndex)` DOES list it as a candidate for every slot — but only while `CheckMagicIngredientUnlocked()` (`FeatureOpenEnum.CookCanUseMagicIngredient` = 22). The list also subtracts the units already consumed by filled slots from each stack, so re-reading it per slot is what bounds a single stack.
  - The only way to place one is `CookingSystem.FillMaterialInSlot(int slotIndex, uint materialNetId, int materialStaticId)` (public, all value types → AuraMono-invokable; it calls `RefreshSlots` itself). `CookPanel` never fills — clicking an unfillable slot opens the shop (`CheckMagicMaterial` → `AlertPurchasePanel`); the actual fill comes from `PettyBagWidget`.
  - Nothing is sent for it: the server sets `CookingStatusComponent.UseMagicIngredient` from the material list itself. `MaterialSlot` is a **class**, so a slot pointer stays valid across the fill and can be re-read in place.
  - Mod side (`Use Universal Ingredient` toggle): top-up only — warehouse move and the game's `AutoFill` spend real ingredients first, `TryFillNetCookSlotWithUniversalIngredient` covers whatever is still empty, `ExtendNetCookMaxQuantityWithUniversalIngredient` treats the stock as a shared shortfall budget for "Ingredients max", and the top-up is suppressed (`netCookUniversalFillSuppressedUntil`) while a warehouse batch is still landing in the bag.

#### Remote-cook status channels (QTE at distance)

Status flows **server → ECS `CookingStatusComponent` → `CookingSyncSystem.On<ComponentUpdated<…>>` → `CookingProtocolManager.OnUpdateCookerStatus` → DataCenter (`CookBuildComponentData.cookBurnerData[lo]`) → view `CookingComponent` → `UpdateCookingStatusEvent`**. The view event (and view-component reads) die when the stove streams out (~17–85 m); managed `FindLoadedType("…DataCenter"/"CookBuildComponentData"/"NetId")` returns null on this IL2CPP build (AuraMono-only types), and `DataCenter.UpdateComponentData` dispatches no global event — so the data layer has no managed read and no event at distance.

- **`CookingProtocolManager.OnUpdateCookerStatus(uint cookerNetId, ulong levelObjectNetId, CookingStatus, bool, DateTime, int, int, float, int, int, uint)`** — static, the one chokepoint hit for every server status update regardless of view. Hooked with a MonoMod `NativeDetour` (`EnsureNetCookOnUpdateCookerStatusDetour`); ABI: enum→int, bool→byte, DateTime→long (forwarded verbatim), float on stack; install + forward on the Unity main thread (the bridge dispatches there). Confirmed delivering `Danger`/`Cooking`/`Failed` at 85 m+ with the view streamed out. Body is allocation-free → ring → main-thread drain → `netCookStatusByLevelObject[lo]`. `cookerNetId` here == owner == `low32(levelObjectNetId)` (the worldCooker, not the synthetic burner id). **Cook commands ignore `cookerNetId`** — every `*NetworkCommand` serializes only `LevelObjectNetId`, so cooking works with stale/remote view netIds.
- **Status `lo` must equal the `_cookBurnerMap` key.** `OnUpdateCookerStatus` writes `CookBuildComponentData.cookBurnerData[lo]`; `CookBuildComponent.UpdateCookingComponentData` then looks that `lo` up in `_cookBurnerMap`. Map keys and `CookingComponentData.levelObjectNetId` are packed `LevelObjectId` values `(scriptId<<32)|owner` from the stove's putitem cooking interact. Capture must keep that packed id and must not force script id 1 — gold-acorn / star cookers use 5, winter/bricks 2, treehouse 7, ordinary `p_cooker_cooker_1` uses 1. Occupancy VFX stays on `CookingComponent` (`CreateCookwareVfx` / `GetCookOffset` / `CookBuildComponent.GetSocket`).
- **`CookResultEvent`** (global, 24 B: cookerNetId@0, levelObjectNetId@8, `CookingInteraction` interaction@16; `TakeFood=0`, `Relief=1`) — the post-collect Idle reset goes through `ComponentRemoved<CookingStatusComponent>` (NOT `OnUpdateCookerStatus`), so the lo-cache never sees it remotely. The mod hooks `CookResultEvent` (functional, in `EnsureNetCookEventHooks`) and on `TakeFood` seeds the lo-cache to Idle + flags the target collected so drain removes it at distance.
- **Permanent Stove Memory:** `netCookRememberStoves` toggle reuses the in-memory registry `netCookRegisteredTargets`, bypassing the distance/position culls (`RemoveOutOfRangeNetCookTargets`, world-position refresh) so a remote restart cooks the full remembered set. `Reset Capture` clears the registry. Registry is session-only (netIds reassigned across restarts).

#### `PrepareCookingNetworkCommand`
- **Dump:** `XDT.Scene.Shared.Modules.Cooking/`
- **Features:** Fallback direct SendCommand
- **Access:** **S**, **R**

#### World cooker registration
- **Features:** Harmony patch on cooker registration (dynamic `EnsureNetCookWorldCookerRegistrationPatch`)
- **Access:** **H** — intercept when player captures stove targets

#### `TableCookingRecipe` / recipe cache
- **Features:** Recipe list in UI, material validation
- **Access:** **R**, **N** on `TableData`

---

### 3.13 Puzzle

#### `JigsawPuzzleSystem`
- **Dump:** `XDTGameSystem/GameplaySystem/JigsawPuzzle/`
- **Features:** Auto puzzle solver
- **Access:** **R**, **A**
- **Methods:** `GetBag`, `GetDraft` on board netId

#### `JigsawPuzzleProtocolManager`
- **Dump:** `ProtocolService/JigsawPuzzle/` (alt namespace `MiniGame`)
- **Methods:** `JoinJigsawPuzzle`, `LockJigsawPuzzlePiece`, `MoveJigsawPuzzlePiecePos`, `SetJigsawPuzzlePieceBingo`
- **Access:** **R** Invoke, **A** mono_runtime_invoke
- **File:** `PuzzleNetFeature.cs`

#### `JigsawPuzzleComponentData`, `DataCenter`, `NetId`
- **Dump:** `ComponentsData/`
- **Features:** Board/piece component lookup via `DataCenter.TryGetComponent`
- **Access:** **R**

#### `LevelObjectManager.GetLevelObject`
- **Features:** Resolve puzzle board entity
- **Access:** **R**, **A**

---

### 3.14 Teleport, NPC, tables

#### `TableData` (general)
- **Dump:** `EcsClient/TableData.cs` (~36k lines)
- **Features:** NPC teleport map, item names, prices, pets, tasks, recipes, teleports
- **Access:** **R**, **A**, **N**
- **Key members:**
  - Static `TableNpcs` — NPC teleport id map (**A** field enumerate, **R** reflection)
  - `GetGameTask`, `GetDogLearningMotion`, `GetDogmotion`, row getters
- **IL2CPP:** `TryFindIl2CppClass("TableData", "EcsClient", ...)` when interop missing

#### `TableTeleportation`, `TableNpc`, …
- **Features:** Teleport tab locations
- **Access:** via TableData static dictionaries

#### `SelfRoomSystem` / `SelfRoomProtocolManager`
- **Dump:** GameplaySystem/SelfRoom, ProtocolService/Login
- **Features:** Join my town / room helpers
- **Access:** **A** module resolve + protocol invoke

---

### 3.15 UI and shops

#### `UIManager`
- **Dump:** `XDTGame.Core.UIManager` (XDTGameUI / XDTGame)
- **Features:** GetView for panels; warehouse bypass
- **Access:** **A** — `get_Instance`, `GetView(Type)`

#### `Managers._serviceDic`
- **Features:** Fallback find UIManager from service dictionary
- **Access:** **A**

#### `LocalTextureCacheUtility` / `ImageEnum`
- **Dump:** `XDTBaseService/Services/Texture/`
- **Features:** Pet feed UI icons
- **Access:** **R**

#### Shop panels (`DressShopPanel`, `FaceShopPanel`, `ShopPanel`, `WeatherExchangeShopPanel`)
- **Features:** Force open shop from mod menu
- **Access:** **A** — AuraMono static invoke (`Open`, `OpenAvatarPanelShop`, `OpenShopPanel`, `OpenWeatherExchangePanel`). **Not** Harmony / `FindLoadedType` on this build.
- **Dialogue:** `DialogueNodeBranch.ProcessUiFunction` — case **1** = `ShopPanel`, case **10** = `WeatherExchangeShopPanel` (`UIParam` = `storeId`)
- **Docs:** [TYPE_RESOLUTION.md § UI panels, hooks, and IL2CPP](./TYPE_RESOLUTION.md#ui-panels-hooks-and-il2cpp-worked-example-weather-exchange-shop)

#### Shop buy-all (Coin) — `ShopBuyAllFeature.cs`
- **Dump:** `XDTGameSystem/.../ShopSystem.cs`, `ShopItemData.cs`; `XDTDataAndProtocol/.../ShopShelfProtocolManager.cs`; `EcsClient/.../ClothesStoreEntry.cs`, `ClothesStoreBuyItemsCommand.cs`; `XDTGameUI/.../DressShopPanel.cs` (listing pattern: `GetShopSlotData(5)` + `GetGroupGoodsData`)
- **Features:** **BUY ALL (COIN)** — buy every unlocked Coin-priced item in the Force Open Shop dropdown; skips owned / sold-out
- **Listing:** `ShopSystem.GetStoreGoodsData(storeId)` — **R** (managed) then **A** (AuraMono on `DataModule<ShopSystem>`); aura reads struct **fields only**
- **Normal buy:** `ShopShelfProtocolManager.BuyItem` → `BuyStoreItemCommand` — **A** (primary on IL2CPP), optional **R** `ShopSystem.BuyItem(uint netId, count)`
- **Clothing buy (`storeId` 5):** `ShopShelfProtocolManager.BuyClothes` → `ClothesStoreBuyItemsCommand` — **A** only (`List<ClothesStoreEntry>` built via `Type.GetType` + `List.Add`); not `BuyItem`
- **Ownership checks:** `PlayerServiceSystem.GetItemCount` (**A**), `ShopSystem.CheckIfAvatarHasObtain` (**A**), `ShopItemData.isObtained` (**R** when listing is managed), `boughtCount` / `_leftCount` fields
- **Balance:** `PlayerServiceSystem.GetCurrencyCount(CurrencyType.Coin)` — **A**
- **UI:** `HeartopiaComplete.cs` — shares `forceOpenShopSelectedIndex` / `TryResolveForceOpenShopStoreId`
- **Docs:** [FEATURES.md § Buy All (Coin)](./FEATURES.md#buy-all-coin--selected-shop)

#### Avatar Studio — `AvatarStudioFeature.cs`
- **Dump:** `XDTGameUI/XDTGame.UI.Panel/PersonalInformationCreateHeadIconPanel.cs`; `XDTLevelAndEntity/XDTLevelAndEntity.Gameplay.Component.GuiChar/GuiPlayer.cs`, `GuiPlayerComponent.cs`; `XDTLevelAndEntity/XDTLevelAndEntity.EntityView/AnimationComponent.cs`; `EngineWrapper/XDT.EngineSystem.AnimationSystem/XDAnimationStateInfo.cs`; `XDTLevelAndEntity/XDTGUI.Utility/CanvasUtility.cs` (the screen-rect capture); `EcsClient/TableSnapshotAction.cs`, `TableSingleaction.cs`
- **Features:** extra poses, frame scrubbing, 63 face clips, zoom and rotation for the Generate Avatar panel
- **Detection:** `UIPanelOpenEvent` / `UIPanelClosingEvent` / `UIPanelCloseEvent` as triggers (their `System.Type` payload is unreadable) + `UIManager.GetView(Type)` — **A**
- **Model:** panel `_characterModel` (GuiPlayer) → `_guiPlayer` → `animation`; `GuiPlayer.PlaySnapshot(int)`, `PlayerAction(int)`, `SetAnimationSpeed(float)`, `StopAction()`; `AnimationComponent.get_CurrentStateInfo`, `PlayState(int,int,float)`, `Evaluate(float)` (both unique in the sealed class — `AnimationController.PlayState` has two 3-arg overloads, avoid it) — **A**, resolved on the object's class
- **Catalogue:** `TableData.TableSnapshotActions` / `TableSingleactions` `.Values`, row `get_name` = `TableData.Localize` — **A**
- **Unity side:** `AvatarCamera.fieldOfView`, `avatar_model` localRotation, `p_player_ui_skeleton(Clone)/face` legacy `Animation.Play`, `blackbg@go` = capture in progress — **I** + **W** (found under the panel by `GameObject.Find`)
- **Backgrounds (`AvatarStudioBackgrounds.cs`):** `background_plane@frame` MeshRenderers (the panel's `background_plane_frame.SetFrame` only toggles which is active); extra materials `ui/material/m_avatar_scenebg_minibp*`, `m_avatar_scenebg_research*`, `m_scenebg_gacha_100x`, `m_scenebg_payshop_x` via `ScriptsRefactory.ResSystem.ResManager.LoadObjectSync(string, string, Type)` / `UnLoadSync` — **R** on the interop stub (as `HeartopiaComplete.GameIcons.cs`); names from `ResIndex.db`, users in `PayShopModule.cs`, `ResearchInstrumentPanel.cs`, `ItemPreviewShowPanel.cs`
- **Docs:** [FEATURES.md § Avatar Studio](./FEATURES.md#avatar-studio-floating-window-generate-avatar-panel)

---

### 3.16 Movement, Unity (interop)

| Unity type | Harmony patch | Feature |
|------------|---------------|---------|
| `CharacterController.Move` | Prefix | Noclip, teleport override |
| `Transform.position` setter | Prefix | Block snap-back |
| `Transform.rotation` setter | Prefix (×2) | Rotation guard |
| `Input.GetKey*` / `GetKeyDown` / `GetKeyUp` | Postfix | F-key simulation (legacy; registered at startup) |
| `UnityEngine.UI.Image.set_sprite` | Postfix | Bulk item selector |

**Access:** **I** + **H** — the only game-adjacent types with direct compile-time interop.

---

### 3.17 Miscellaneous

#### `BunnyHopFeature`
- **Game types:** Player state / move component — AuraMono `OnJumpButton`, `SetJumpInput` pulse
- **Access:** **A**
- **Dump:** player components under `Gameplay/Component/Player/`

#### `MovementInputFeature` (Analog Move bridge)
- **Game types:** `MonoInputManager.SendMoveValueToControl(Vector2)` (`XDTGameSystem`),
  `LocalPlayerComponent.OnLeftJoystickPerformed(Vector2)` / `OnLeftJoystickCanceled()`,
  `PlayerMoveComponent.SetMoveJoystick` / `_joystick`, `CameraComponent.ToCameraSpaceJoystick`,
  `InputEvent.Move == 0` (`ScriptsRefactory.BaseService.Input`)
- **Access:** **A** (AuraMono inject) + **W** (Win32 **XInput** `XInputGetState` for the gamepad stick —
  the stick is unbound in the new Input System, legacy `Input.GetAxis` returns 0)
- **Dump:** `Gameplay/Component/Player/{LocalPlayerComponent,PlayerMoveComponent,CameraComponent}.cs`,
  `XDTGameSystem/MonoInputManager.cs`, `XDTGameUI/.../JoyStickBase.cs`
- **Notes:** raw joystick-space axis (game applies camera yaw); see **[TECHNICAL.md § Analog movement bridge](./TECHNICAL.md)**, `memory/analog-move-injection.md`

#### `LodSettingsFeature` / `HideJumpButtonFeature`
- **Access:** **R** / **H** on Unity or UI types (minimal game namespace)

#### `WarehouseBypassFeature`
- **Access:** **W** + **A** on bag panel tab bar (`GetChildAt`, `SetInteractable` on tab widgets) + **event hooks**
- **Session:** `UIPanelOpenEvent` / `UIPanelClosingEvent` / `UIPanelCloseEvent` / `UIPanelVisibilityChangedEvent` (`payloadBytes=0`; `panelType` unreadable) → one `UIManager.GetView(BagPanel)` probe. Spoof on only while `lifeCycle == Opened` and the view is visible. Unlock is one-shot after Opened (`InitPanel` locks during Opening). `RefreshInHomelandEvent` re-applies once if it fires during the session. 0.75 s probe only while those panel hooks are not installed.
- **Paths:** hard-coded relative UI paths under bag panel (`tabs/ban@btn`). Homeland gate stays the `GameplayApi.IsPlayerInHomeLand` Mono `NativeDetour`.

#### `AnimalCareFeature`
- **Wiring only** — delegates to `WildAnimalFeedFeature` / `WildAnimalGiftFeature`

#### `HomeLikeFeature` (auto-like own home)
- **Two modules, one of them dead:** `XDT.Scene.Shared.Modules.HouseLike` carries the commands
  (`HouseLikeNetworkCommand`, `HouseLikeCancelNetworkCommand`) but **no client sends them** — its
  live role is the synced statistics (`HouseLikeHistoryStatComponent{Total, Today, IsGaveSelf}`,
  `HouseLike14DayStatComponent`, `HouseLikeBpComponent`). The wire path is
  `XDT.Scene.Shared.Modules.EmojiFeedBack`.
- **Game types:** `EmojiFeedBackProtocolManager.SendFeedBack` / `EmojiFeedBackCommand`,
  `EmojiFeedBackType.Home`(4), `HouseLikeProtocolManager.GetSelfHouseLikeData` /
  `SelfHouseLikeData`, `HomeLikeUpdatedEvent`; reference-only:
  `HomeLikeTrackCellModel.OnLikeDisplayClick`, `EmojiReactionPanelLogic.TrySubmitQuickFeedback` /
  `TrySubmitFeedbackChange`, `InteractId.HomeLike`(911) / `HomeLikeCommand`
- **Access:** **A** + one EventCenter hook
- **Dump:** `EcsClient/XDT.Scene.Shared.Modules.EmojiFeedBack/`,
  `EcsClient/XDT.Scene.Shared.Modules.HouseLike/`,
  `EcsSystem/ClientSystem.{EmojiFeedBack,HouseLike}/`,
  `XDTDataAndProtocol/XDTDataAndProtocol.ProtocolService.{EmojiFeedBack,HouseLike}/`,
  `XDTGameUI/XDTGUI.Module.Track.Cells/HomeLikeTrackCellModel.cs`,
  `XDTGameUI/XDTGame.UI.Panel/EmojiReactionPanelLogic.cs`
- **Notes:** the shared `TryAuraSendCommand` cannot build this command — it maps
  int/uint/float/bool/string fields only and `EmojiFeedBackCommand` carries two `List<int>`s, hence
  the game's own non-generic protocol wrapper plus AutoLearn's `List<T>` construction shape

#### `HomelandFarmFeature`
- **Sow all:** `CropProtocolManager.CropSeeding` → `GrowCropNetworkCommand`; `CropPlantPoint` must match `SeedBagCommand` / `GenSimpleConfirmOption` — see **[HOMELAND_SOW_ALIGNMENT.md](./HOMELAND_SOW_ALIGNMENT.md)**
- **Game types:** `SeedBagCommand`, `BuildSingle.GenSimpleConfirmOption`, `CraftMode_Multiple`, `CropComponent.UpdateManureEffect`, `LevelObjectManager.GetLevelObject`, `FieldComponent.buildWorld`
- **Access:** **A** (Aura mono: fieldSystem, buildWorld matrices, putZone rectMatrix, native `CropSeeding`); partial **R** for managed fallback
- **Files:** `HomelandFarmFeature.cs`, `tools/parse_grow_packet.py`

#### `HomelandFarmPrivacyPauseFeature`
- **Holds auto farm while a remote player is near the home plot**, measured to the nearest EDGE of the plot rectangle
- **Game types:** `Entities.fieldSystem` → `FieldComponentSystem.GetFieldByOwnerId`, `FieldComponent.minCorner/maxCorner/fieldZone`, `LevelObject.localToWorldMatrix`, `RemotePlayerComponent`
- **Dump:** `XDTLevelAndEntity/XDTLevelAndEntity.GameplaySystem.CraftingSystem/FieldComponent.cs` (`RefreshLevelObjectRect`, `CheckInArea`); rectangle semantics cross-checked against `XDTDataAndProtocol/XDTLevelAndEntity.Core.Craft/OutOfBoundsTesting.cs`
- **Access:** **A** (AuraMono only)
- **Notes:** the game's own `FieldComponent.CheckInArea(pos, safeDis)` is deliberately NOT used — it widens the rectangle per axis (Chebyshev), so a player off a corner counts as near at `radius·√2`
- **Files:** `HomelandFarmPrivacyPauseFeature.cs`

---

### 3.18 Snow sculpting

#### `SnowSculpturePanel`
- **Dump:** `XDTGameUI/.../SnowSculpturePanel.cs`
- **Features:** Auto QTE — `OnPressDown(int)` on lit buttons in **Round** state (`_state`, `_lightButtons`)
- **Access:** **A** — `UIManager.GetView<SnowSculpturePanel>`
- **File:** `SnowSculptureFeature.cs`

#### `SnowSculptureProtocolManager`
- **Dump:** `XDTDataAndProtocol/ProtocolService/Snow/SnowSculptureProtocolManager.cs`
- **Features:** `ReportSculptingScore(baseNetId, score)` when panel path unavailable; score fallback only
- **Snow-machine statics (Auto collect snowballs):** `OnSnowMachine(uint)` (start a machine), `GatherSnowBall(uint)` (harvest its balls), `OffSnowMachine(uint)` (out of scope — the mod does not resolve it and never sends it); each takes the **machine** netId, arity 1, static, and builds its own command. Whether the server range-gates these commands past the vanilla 10 m interact-icon radius is **not established** (plan §9.3 open): the live harvest was at 2.28 m, i.e. inside that radius. `snowMachineScanRadius` is the mod's own courtesy limit, not proof of a server rule.
- **Acknowledgement:** the result callbacks `OnSnowMachineResult` / `GatherSnowBallResult` receive **only** an `ErrorCode` — no netId — so they cannot acknowledge a specific machine; the machine's own `ballCount` / `state` is the confirmation
- **Access:** **A** (primary), **R**, **S** (`SnowSculptingReportQteScoreNetworkCommand`)

#### `SnowMachineComponent` (Auto collect snowballs)
- **Dump:** `XDTLevelAndEntity/Gameplay/Component/SnowMachineComponent.cs` — fields `_data`, `_ballEntity`, `_furnitureBase` (`FurnitureBaseComponent`); `OnSpawned()` fills `_data` / `_furnitureBase` **only for a non-local entity**, so a local-predicted view (`netId >= 4000000000`, `NetId.IsLocal()`) has empty state and must be skipped
- **Data struct:** `SnowMachineComponentData { SnowMachineState state; int ballCount; int capacity; long startTimestamp; long duration; bool hasBall => ballCount > 0 }` and `enum SnowMachineState { Closed, Making, Idle }` — `XDTDataAndProtocol/XDTDataAndProtocol.ComponentsData/SnowMachineComponentData.cs`; the view's field is named **`_data`** (not `_componentData`)
- **Discovery:** `Entities.GetComponents<SnowMachineComponent>` via the pinned `TryAuraMonoGetComponentObjects` (NOT a `FurnitureBaseComponent` scan — that enumerates every furniture piece to find one type). A name scan is not possible either: the live machine's GameObject was named `New Game Object`, and a scene search for `snow` inside 500 m returned nothing.
- **State read:** the boxed `_data` → `mono_object_get_class` + `mono_class_get_field_from_name("state" / "ballCount")` + `Marshal.ReadInt32(unboxed, mono_field_get_offset(field) - 2*IntPtr.Size)`; `DataCenter.TryGetComponentData<SnowMachineComponentData>` is a 28-byte struct out-param slot (AGENTS §12) and is never used
- **Owner + table filter:** `_furnitureBase` → `get_OwnerId` (`uint`; 0 = unowned, and `TryUnboxMonoUInt32` reports it as a non-read) == self, `get_StaticId` → `TableData.GetSnowmachine(staticId, needException:false)` row. `TableSnowmachine` row **5000** (`_snowBall` **5100**, prefab `p_snowmaker_maker_1`), `EntityType` row 33 covering **5000–5099** and `GameEvent` 16009 `SnowMachineStart` are **decompiled table data, not a live-confirmed range**: the mod only asks "does `GetSnowmachine` return a row" and never pre-filters on an id range (the plan forbids the range filter until that EntityType row is confirmed in the table DB). The live placed machine read `staticId 5000`; its GameObject name was `New Game Object`, which is why a scene/name search finds nothing and the component scan is the only discovery path.
- **Server-side gates** (`[InteractSetting(n)]` on the command classes): start **12** requires `OwnerId == self && state == Closed`, gather **13** requires `OwnerId == self && hasBall` (**no state check**), stop **18** requires `state == Making`
- **Access:** **A** — `TryAuraMonoGetComponentObjects`, `TryGetMonoObjectMember`, `TryAuraInvoke`, field-offset reads
- **File:** `SnowSculptureFeature.cs`

#### `PlayerInteraction` / `InteractSystem`
- **Dump:** `XDTLevelAndEntity/.../PlayerInteraction.cs`, `InteractTrackCellModel.TriggerOnClickByView`
- **Features:** **Auto Click Icon** — `ConfirmExecuteHasTargetCommand` then `ExecuteHasTargetCommand(levelObjectId, commandId)`
- **Interact commands:** **14** `PutSnowBallCommand`, **15** `SnowSculptingCommand`, **16** `GatherSnowSculptureCommand` (`[InteractSetting(n)]` in command classes)
- **Access:** **A**, **R**

#### Snowball warehouse → bag
- **Types:** `BackPackSystem.GetAllItem(Warehouse)`, `BackpackProtocolManager.MoveBatchBackpackItems` → bag (**1**)
- **Filter:** `BackpackItem.staticId == 5100` only
- **File:** `SnowSculptureFeature.cs` (send helpers in `HeartopiaComplete.cs`)

### 3.18b Sand sculpting

#### `SandSculptureProtocolManager`
- **Dump:** `XDTDataAndProtocol/XDTDataAndProtocol.ProtocolService.SandSculpture/SandSculptureProtocolManager.cs`
- **Features:** Auto Sand Sculpture — `CanStartSandSculpture(uint)`, `StartMakingSandSculpture(uint)`, `FinishMakingSandSculpture(uint, successCount, perfectCount)` (client-authoritative QTE totals), `ChooseSandSculptureProduct(roughNetId, productId)`
- **Access:** **A** — static invokes (Mono-only image; managed lookup dead on this build)
- **File:** `SandSculptureFeature.cs`

#### `SandSculpturesComponent` / `SandSculptureRoughComponent`
- **Dump:** `XDTLevelAndEntity/XDTLevelAndEntity.Gameplay.Component/`
- **Features:** base discovery / own-rough discovery; `_componentData` boxed-struct reads (`SandSculpturesComponentData { baseStaticId, roughStaticId }`, `SandSculptureRoughComponentData { staticId, ownerNetId, options[] }`) via `mono_field_get_offset` − 2·IntPtr header; `options` array copied under pins
- **Access:** **A** — `TryAuraMonoGetComponentObjects` scan + field offsets
- **Interact command:** **74** `SandSculpturesCommand` (vanilla entry; the mod does not use interacts)

#### `TableSandrough` / `FeatureOpenSystem`
- **Detail:** QTE round count = `TableData.GetSandrough(roughStaticId).interval.Length`; `FeatureOpenSystem.IsFeatureOpen(FeatureOpenEnum.SandSculptingQuality=300041)` gates the all-perfect plan vs the 1-round no-perfect plan
- **Access:** **A** — `GetSandrough(int,bool)` static invoke; `TryResolveAuraMonoModule` + `IsFeatureOpen(enum→int)`

#### Base placement (Auto-place base) — generic build system, NOT a sand command
- **Detail:** placing a sand base has **no dedicated command** — it goes through the generic homeland build-place path. The mod sends it directly (no build-mode UI). Full report + ready helper: `.research-record/sand-base-placement-helper.md`.
- **`HomelandProtocolManager.SendBuildBatchOperation(uint netId, uint buildRootNetId, IBuildData data)`** — `XDTDataAndProtocol/…ProtocolService.Homeland/HomelandProtocolManager.cs:52` — the **3-param one-shot** overload (only one at arity 3): it runs `BuildPlaceData.Encode()`, builds `SendBuildOperationBytesPro` + `BuildBatchOperationProCommand` (Version=0, IsLastOperation=true, GamePlayType.Building, FakeId=0), calls `WebRequestUtility.SendCommand`, disposes — all internally. The mod builds only one boxed `BuildPlaceData`.
- **`BuildPlaceData` / `BuildTransformData`** — `EcsClient/XDT.Scene.Shared.Modules.Build/` — `BuildPlaceData { byte BuildType; BuildTransformData TransformData; BuildAttributeData AttributeData; }` (`BuildType=0` = consume bag item, `NetId=bagItemNetId`; `BuildType=1` = free-by-staticId). `BuildTransformData { ulong LevelObjectNetId; Vector3 LocalPos; int Angle; ulong Ext; byte Curve; bool VirtualLinkHasChange; ulong[] VirtualLinkLevelObjectNetId; }`.
- **Runtime values:** `buildRootNetId = LocalPlayerComponent.get_inFieldNetId` (== homeNetId == world.id; must be ≠0); `putZoneId = LevelObjectId(root,1) = (ulong)root | (1<<32)` used for both `LevelObjectNetId` and `VirtualLinkLevelObjectNetId[0]`; `LocalPos` = field-root-local (world target via field-root entity `localToWorldMatrix.inverse`; identity fallback since there is **no server position check**); `Angle = ToBuildingRotValue(facing)` or 0.
- **Item:** `EntityType.sandbase = 601`; `TableSandbase.id` == bag item staticId == `SandSculpturesComponentData.baseStaticId`; filter a bag item with `TableData.GetSandbase(staticId) != null`. The **Move sand bases to backpack** button applies the same filter to `BackPackSystem.GetAllItem(EStorageType.Warehouse=2)` (pinned enumeration) and sends the map via the shared chunked `MoveBatchBackpackItems` sender.
- **Access:** **A** — boxed-struct build via `mono_object_new` + `mono_field_set_value` (value fields `&x`; reference field / interface arg = object pointer directly; nested value-type field = unboxed pointer), SGen-pinned, `mono_runtime_invoke`.
- **File:** `SandSculptureFeature.cs` (`TryPlaceSandBaseFromBackpack`; warehouse refill: `TryCollectWarehouseSandBaseStacks` / `TryMoveSandBasesWarehouseToBackpack`)

#### Finished-sculpture collect — `SandFinishComponent` + `CharacterProtocolManager.PoseDeleteBuild`
- **Detail:** a finished sculpture is a build entity with `SandFinishComponentData { bool onCreate; bool onNewMake; }` (`XDTDataAndProtocol.ComponentsData`) and a `SandFinishComponent` view (`XDTLevelAndEntity/…Gameplay.Component/`, image XDTLevelAndEntity; `EntityType.sandfinished = 603`). Vanilla take = `GardenSandCommand` (`[InteractSetting(85)]`): when `onNewMake==true` and `LevelEntityComponentData.ownerId == self`, `CharacterProtocolManager.PoseDeleteBuild(ownerNetId)`.
- **`CharacterProtocolManager.PoseDeleteBuild(uint itemNetId) -> bool`** — `XDTDataAndProtocol/…ProtocolService.GamePlay.Character/CharacterProtocolManager.cs:1016` — gates on `PrepareBuildOption(3)` (`_optionType == 0`, i.e. no other build op in flight; **no build-mode required**), then `WebRequestUtility.SendCommand(new TakeItemNetworkCommand { itemNetId, buildTakeType = NormalMode })`. Returns `false` if a prior option is still pending; `_optionType` is cleared by the server's `BuildOptionRespondEvent`.
- **Access:** **A** — scan `SandFinishComponent` (`TryAuraMonoGetComponentObjects`), read `onNewMake` byte from boxed `_componentData` (`mono_field_get_offset` − 2·IntPtr), `entity` netId via `TryGetAuraMonoEntityNetId`, then `PoseDeleteBuild(netId)` static invoke (unbox bool to detect the busy gate). Bag-full guard via `BackPackSystem.GetBlankCount()`.
- **File:** `SandSculptureFeature.cs` (`RunSandAutoCollect` / `TryCollectOneFinishedSculpture` / `TryInvokeSandPoseDeleteBuild`)

#### `TrackModule` / `DialogueSimplePanel` (stuck-UI cleanup — only when Send PreStart is on)
- **Detail:** the mod's protocol Choose bypasses the vanilla UI, so a QTE track (from the PreStart join) or the model-select dialog (rough spawned next to the player) can be left open. `TrackModule.EndSand(uint baseNetId)` (`XDTGameUI/XDTGUI.Module.Track/TrackModule.cs`, namespace `XDTGUI.Module.Track`, image **XDTGameUI**) = `RemoveSand` + `TrackSandModeCloseEvent`; `DialogueSimplePanel.CloseSelf()` (`XDTGameUI/XDTGame.UI.Panel/`) = `UIManager.CloseView(this)`.
- **Access:** **A** — TrackModule is a ViewModule (no static Instance): class via `FindAuraMonoClassInImages` (XDTGameUI first) → `System.Type` FROM THE CLASS POINTER → `Managers.GetModule(Type)`. Dialog via `UIManager.GetView(Type)` → `CloseSelf`. **NEVER `TryResolveAuraMonoModule`** on these — its `Type.GetType(string)` fallback hard-crashed the runtime (2026-07-09 WER dump); now hardened at the source but the explicit-image route is still used here.
- **File:** `SandSculptureFeature.cs` (`TryCloseSandQteTrack` / `TryCloseSandModelDialog`)

### 3.19 Homeland building (Pad)

#### `BuildModule`
- **Dump:** `XDTLevelAndEntity/XDTGUI.Module.Build/BuildModule.cs` — ⚠ namespace `XDTGUI.Module.Build`, but the class is compiled into the **XDTLevelAndEntity** assembly (namespace ≠ assembly)
- **Features:** Pad build hotkeys — `ConfirmPlacing(bool)`, `CancelPlacing()`, `RotateAround()`, `InteractExecuteMove()`, `InteractExecutePickup()` (pack furniture = furniture delete), `InteractExecuteDelete()` (wreck, god mode); state read via `SubState` (`CraftState`: Null=0, Free=1, **Focus=2**) and `InGodMode`
- **Access:** **A** — instance via `Managers.GetModule(Type)` (class from `FindAuraMonoClassInImages`, `Type` from `mono_type_get_object`); managed tier dormant (no interop stub); UI-click fallback
- **File:** `PadBuildHotkeyFeature.cs`

#### `Managers`
- **Dump:** `XDTBaseService/XDTGame.Framework/Managers.cs`
- **Detail:** `_moduleDic` is `Dictionary<Type, ModuleObject>` (values are **wrappers**; module = `wrapper.module`); resolve instances only via `GetModule<T>()` / `internal static GetModule(Type)`. `_moduleDic.Values` does not enumerate via AuraMono.
- **Access:** **A** (pinned to `XDTGame.Framework` in the `XDTBaseService` image), **R** (`TryGetManagedModule`)

#### `BuildStatusPanel` / `BuildStatusPanel_Auto`
- **Dump:** `XDTGameUI/XDTGame.UI.Panel/BuildStatusPanel.cs`, `XDTGameUI/XDTGame.Auto/BuildStatusPanel_Auto.cs`
- **Features:** button→API mapping (`HoldUpConfirm`, `ClickCancel`, `InputFixed1`=rotate, `InputMain`=move, `InputThird`=pack, `InputDelete`=wreck) and exact node paths (`AniRoot@ani@queueanimation/Bottom/…`) for the UI-click fallback
- **Access:** **G** (fallback tier only)

#### `PlayerStateBuildTps` / `CraftMode_Placing`
- **Dump:** `XDTLevelAndEntity/XDTLevelAndEntity.Gameplay.Component.Player/PlayerStateBuildTps.cs`, `…GameplaySystem.CraftingSystem/CraftMode_Placing.cs`
- **Detail:** internal chain behind the BuildModule calls in homeland Pad mode (`BuildControl = BuildState.mode`); reference only — the mod invokes `BuildModule`, not these directly

#### `HomelandProtocolManager.Repair` / `SetRepaired` + `FurnitureBaseComponent` (auto furniture repair)
- **Dump:** `XDTDataAndProtocol/XDTDataAndProtocol.ProtocolService.Homeland/HomelandProtocolManager.cs` (`Repair(uint)` → `WebRequestUtility.SendCommand(new RepairBuildItemNetworkCommand { Entity = GetNetworkEntity(itemNetId) })`; `SetRepaired(uint)` = the server-ack data writer), `XDTLevelAndEntity/XDTLevelAndEntity.Gameplay.Component.Homeland/FurnitureBaseComponent.cs` (`get_IsBroken` → `_extData.isBroken`; the Repair button also requires house-permission type Self on `get_OwnerId`, and still shows when `OwnerId` is 0), `EcsSystem/EcsSystem.ClientSystem.Homeland/HomelandSyncSystem.cs` (dispatches **`RepairResultEvent`** from `NetworkEvent<RepairBuildItemNetworkEvent>`; calls `SetRepaired(netId)` on `ComponentRemoved<BuildItemBrokenComponent>`, `SetBroken` on the add)
- **Features:** Auto Furniture Repair — sends `HomelandProtocolManager.Repair(netId)` over AuraMono for a broken piece whose `FurnitureBaseComponent.get_OwnerId` (`LevelEntityComponentData.ownerId`) equals `PlayerDataCenter.GetSelfNetPlayerId` (pinned `GetComponents<FurnitureBaseComponent>` scan, 2.5 s, at most 8 sends per pass). `HomeNetId` is the house, not the player. `OwnerId` 0 is skipped. Success is server-ack driven: a non-zero `RepairResultEvent.errorCode` (`RepairBuildItemFailed = 91`) moves the netId into a refused set that blocks re-sends (only refusals of our own in-flight sends are recorded — late packets after a state clear and other players' refusals are ignored), and the toast fires only when the next scan sees `IsBroken` clear on a pending netId that is still ours. `SetRepaired` is the client write behind that clear and is never called. No ack at all after 12 s → drop + re-send. Pending + refused sets cleared on world-epoch change and toggle-off
- **Access:** **A** (+ event hook for `RepairResultEvent`)

---

## 4. Matrix: Feature → types → mod file

| Feature | Key game types | Mod file(s) | Dominant access |
|---------|----------------|-------------|-----------------|
| Aura farm | ResourceProtocolManager, InteractSystem, Entities, EntityHelper, HandholdCylinderChecker, CollectableMeteorite*, MeteoriteLogic, gather components | AuraFarm.cs | R + A |
| Auto fishing | HandHoldFishingRod, FishingSubState, ToolSystem, fish shadow GOs, FishingProtocolManager, UpdateRodBuoyPositionNetworkCommand (Instant Catch) | AutoFishingFarm.cs, HC | R + A + G |
| Insect farm | LevelInscetManager, InsectProtocolManager, ServerInsectComponent | InsectNetFarm.cs, HC | R + A + G |
| Insect magnet / Bird magnet | `InsectProtocolManager.SpawnInsect`, `InsectFly`, `InsectMove`, `InsectJump` (point id cleared so `InsectComponent.GetTargetPos` uses the vector); `BirdProtocolManager.SpawnBird`, `BirdMove`, `ReportBirdPosToServer` (not `BirdFly`) — 3 m in front at body height, radar species filter | SpawnRadiusDetourFeature.cs | A + NativeDetour |
| Bird farm | BirdScannableComponent, TakingBirdPhotoCommand, BirdProtocolManager, ScannerStatusPanel | BirdNetFarm.cs, HC | R + A + S |
| Bubble | WebRequestUtility, Create*Bubble*Command, ActivityEvent/Bubble protocol, ActivityEventPlayerInfo.PlayerNetId, IFriendService.GetFriends, FriendComponent.IsStarred/ShortId, PlayerProtocolManager.TryGetPlayerShortId, FriendDataUpdatedEvent | BubbleFeature.cs | H + S + A |
| Radar / ESP | Entities, resource components, BubbleComponent | HC, HeartopiaResourceVisualEsp.cs | R + G |
| Radar species quick filters | PictorialSystem.TryGetPictorialData, PictorialBase.GetCount, PictorialInsect.GetStarRate, PictorialBird.GetStarRate. Thresholds baked from CollectCertification + Certificcation (no TryGetCollectCertificationData). | HeartopiaComplete.RadarCollectionFilter.cs, HeartopiaComplete.UguiRadarFilterContent.cs | A |
| Radar spawn-window filter gate | TableData.GetBird/GetInsect(int,bool) → TableBird/TableInsect `.appearMonth` (hides the cell) and `.timePeriod` (read into `TimePeriodMask`, not applied — day-period filter removed, see FEATURES.md); festival verdict PictorialBase.get_SeasonType (= PictorialSystem.GetSeasonType(pedia.BpPeriod,resurface)) + GetUnlockState (Pedia.unlockCondition DuringPeriod→Date table); GameTimeUtility.GetCurrentGameTime; Managers._serviceDic[IConfigManager]→GameConfig.dayTimePeriods (TimeExtension ring; live 2026-11-16 begins: 1@6, 2@12, 3@18, 4@0). | HeartopiaComplete.RadarSpawnGate.cs, HeartopiaComplete.RadarCollectionFilter.cs | A |
| Mass cook dish stars — Source A (account record) | Same `PictorialSystem.TryGetPictorialData` → `PictorialBase` read shape as the Radar filter above (`quality` = best-ever per recipe; `PictorialExtra.quality` is the backing field), but a SECOND consumer in its own file. Feeds the recipe-tile star label, the "Only Below 5 Stars" filter, and the §4.1 hide rule of the 5★-mode | HeartopiaComplete.NetCookQualityLedger.cs, HeartopiaComplete.UguiFeaturesMassCookContent.cs | A |
| Mass cook cook outcomes — Source B (mod ledger) | Backpack census diff: `BackPackSystem.GetAllItem(EStorageType)` → per-(recipe→star→ΣCount) baseline snapshot taken at our collect-interact send and the diff re-read ~2 s after the phase-4 `CookResultEvent` TakeFood confirmation; every credited star is observed as a count increment (the SERVER MERGES same-identity dishes into existing stacks, so netId attribution is void — count delta is the attribution). Star resolution via ECS `QualityComponent` by netId (`TryResolveAutoSellMonoItemStar`): the item-level `starRate` field reads 0 for quality stacks (live-proven 2026-11-01, dishes AND ingredients) | HeartopiaComplete.NetCookQualityLedger.cs, HeartopiaComplete.NetCook.cs | A + event hook |
| Mass cook "Prefer Below-5 Ingredients" (strict) | Slot-side policy on `CookingSystem.GetSlotMaterials` (slot-fit candidate list, universal included when unlocked) + `FillMaterialInSlot` overwrite (never ClearSlot); stars via the same QC-by-netId chain; headroom aggregation and the warehouse `starByNetId` (low-star-first move) honor it too. 5★ stacks: excluded from "Ingredients max", from the move map (pinned kinds and `useAll` exempt), and from slot fills — demote to <5★ → Universal (only if its toggle is on) → block the prepare | NetCookSlotPrefsFeature.cs, HeartopiaComplete.NetCook.cs | A |
| Stealth block (mass block town) | **MapSpotsSystem** (`GetPlayerCount`/`GetFriendsCount`/`GetMapSpots` — the room-wide roster, built from `MaxMapDataComponent`+`MaxMapPlayerBaseInfoComponent`; the view layer `PlayerComponent`/`PlayerSpawnEvent` is proximity streaming and NOT a join signal), MapSpotData (`category`=SpotEnum.Player, `usageId`=netId; struct → offsets via mono_field_get_offset − 2·IntPtr), PlayerProtocolManager.TryGetPlayerShortId, **FriendProtocolManager.TryGetFriendLevelByCache** (the only all-scalar friend test — TryGetFriend* return a FriendComponent by out, a struct wider than a pointer = stack corruption), BlockListProtocolManager.IsPlayerInBlockList (**server-synced arming confirmation**), BlockPlayerCommand/UnblockPlayerCommand + WebRequestUtility.SendCommand&lt;T&gt; (inflated). **Blocking a friend DELETES the friendship server-side** (loc 200002425/200002362) — friends are excluded unconditionally. Town cap 12 / 24 (MapPanel "X/12"); block list capped by `shieldplayconfig.maxshieldcount` → `ErrorCode.BlockMaxNum=425` | StealthBlockFeature.cs, StealthBlockFeature.Mono.cs | A + N |
| Reveal blocked on map | BlockingSystem.GetBlockStateByNetId (**NativeDetour → BlockState.none**; the PULL gate behind MapPanel:723/832/1236/1676 and MiniMapSystem:137), MapSpotWidget.SetBlocked (**NativeDetour → false**; the PUSH path via MapPanel.UpdateBlockState/IBlockFunction, which reads `_playerBlockStates` directly and so bypasses the getter). Not covered: name/head bubbles, which filter through `IsPlayerInBlockList` instead | MapRevealBlockedFeature.cs | A + NativeDetour |
| Block friend-visit notify | **EnterRoomNotifyFriendCommand** — CLIENT-authored by the VISITOR (`FriendNoticeSystem.HandleTransferNotice`, armed at LoginRoomPanel:233 / LoginSystem:879 / :969), relayed by the server as `EnterRoomNotifyFriendEvent` → `FriendArrivedNotifyEvent` → FriendArrivedTipPanel. Hooked at the inflated `SendCommand<EnterRoomNotifyFriendCommand>` (last gate before the wire) — **not** at HandleTransferNotice, which clears `_transferFriendId`/`_friendName` at its end, so a no-op there would defer the notify to the next level load instead of cancelling it. Install refuses to splice if the instantiation shares native code with a probe instantiation (`DeleteFriendNetworkCommand`, identical `{long}` layout) | PrivacyBlockFeature.cs | A + NativeDetour |
| Party auto-decline / auto-leave | **PartyInvitedEvent** + **OtherRoomPartyInvitedEvent** (`PartyProtocolManager.BeInvitedToParty` / `OtherTownInvitePlayerToParty`) — an invite is a PHONE CALL: `PartyModule.NoticeInvited` → `PhoneModule.AddCall(PartyCallData)`, and `PhoneModule.DropCall` emits **no** reject for `PartyCallData` (only EventCallData / MultiBuildCallData have one), so a suppressed dispatch is indistinguishable from a missed call server-side. Area auto-join is **server-authoritative** — `PartyClientService.CheckPlayerPartyArea` (500 ms tick from `PartyClientSystem.Run`) only raises the LOCAL `PlayerEnter/LeavePartyTriggerAreaEvent`; membership arrives as `JoinPartyTipsEvent` + `ActivityParticipantComponent`, and `PartyNewCouldJoinComponent` is synced but read by nobody. Leave = **`PartyProtocolManager.LeaveParty()`**, the exact static behind `PartyMembersPanel.ExitParty` (the rest of that button is the confirm dialog), so it inherits the server's "left deliberately → do not re-add" state. Deliberate-join discrimination: **`ApplyPartyGameResultEvent`**{errorCode==Success} (only reachable via our own `ApplyPartyGameNetworkCommand`; dispatched immediately before `UpdateSelfPartyInfo()`) + **`PartySystem.IsSelfVisitor()`** (visitor status needs a click — `SetOtherTownPartyData` is called only from the two party-info panels). Trigger = **`PartyMembershipChangedEvent`**{bool inParty} (chosen over `SelfPartyChangedEvent`, whose nullable-struct fields are unreadable by offset) | PartyAutoDeclineFeature.cs | A + event hooks (4; 2 of them suppressing) |
| Activity-event auto-decline / auto-leave | ⚠️ **NOT the party system** — table `ActivityEvent` (~606 rows: every scheduled world event, incl. all 鱼潮 shoal events, Neritic Shoal Event = ids 225/226 groupId 45) vs table `Party` (5 rows only). **ActivityEventProtocolManager**: `BeInvitedToEvent` → `ActivityInvitedEvent` → `EventCallData` phone call; `SendQuitActivityEventCommand()` (0-arg static, the leave lever); `SendRejectActivityEventCommand(eventNetId, inviterShortId, ActivityOpType{Accept=1,Later=2,Reject=3,Overtime=4})` — a real reject protocol (unlike parties) but unused here, it needs a short id the event does not carry and `TryGetPlayerShortId(uint, out long)` is a value-type out-param = stack-corruption trap. State: **`ActivityEventSystem.IsSelfInActivity()`** (0-arg bool DataModule; NOT `IsSelfInActivityOrParty`). Trigger `SelfActivityChangedEvent` (payload is `ActivityEventInfo?`, nullable → unreadable, edge only; dispatched from `UpdateActivityEvent` + `UpdateParticipantInfo`, so it covers the server-side area add). Intent: `OnRequestJoinActivitySuccess` (uint@0, only from our own `ApplyForActivityEventCommand`) | ActivityEventAutoDeclineFeature.cs | A + event hooks (4; 2 of them suppressing) |
| Bag / transfer | BackPackSystem, BackpackProtocolManager, EStorageType | HC, DailyQuestSubmitFeature, SnowSculptureFeature | A + R |
| Snow sculpting | SnowSculpturePanel, SnowSculptureProtocolManager, PlayerInteraction, InteractSystem, snow interact commands 14–16 | SnowSculptureFeature.cs | A (+ R) |
| Snow sculpting → Auto collect snowballs | SnowMachineComponent + SnowMachineComponentData (`_data`, state/ballCount), FurnitureBaseComponent (`get_OwnerId` / `get_StaticId`), TableData.GetSnowmachine, SnowSculptureProtocolManager.OnSnowMachine / GatherSnowBall, BackPackSystem.GetUsableItemCount(5100) | SnowSculptureFeature.cs | A |
| Sand sculpting | SandSculptureProtocolManager, SandSculpturesComponent, SandSculptureRoughComponent, TableSandrough, FeatureOpenSystem | SandSculptureFeature.cs | A |
| Pumpkin carving | PumpkinCarvingProtocolManager.StartMakingPumpkinCarving(uint base, uint rough) / FinishMakingPumpkinCarving(uint, List&lt;int&gt;) (4 stage scores, 100 = perfect). Discovery: PumpkinComponent (`finishedId`, `rotate` = carving state) + BuildComponent.GetFirstParentNetId / OwnerId. Collect: the result event's finished netId (not the first carved view) once PumpkinFinishComponentData.createByCarving and BuildComponent.OwnerId match, then PoseDeleteBuild. Hobby exp is TakePumpkinCarving (15007) on that take. Suppress JoinPumpkinCarvingEvent, InformPumpkinCarvingExpireEvent and InformPumpkinCarvingResultEvent for the session so GamePumpkinCarvingMode / the QTE panel / the result toast stay closed and the vanilla module does not Finish an empty list (error 458). Help: no Start on a foreign rough. Join swallow is a per-payload predicate (foreign net id, rotate already true, ≤60 m); Finish sends the configured stage score four times (0–100, default 100). Wait up to 45 s because the host curve keeps rotate true. No collect, no auto-place for that rough. Entity types pumpkinbase 801, pumpkinrough 802, pumpkinfinished 803, pumpkinplanter 804. Cultivation is not implemented. Warehouse refill (button): `GetPumpkinplanter(800300)` row → pinned `pumpkinSeedId` field read (Pumpkin Seeds **767001**, dumped fallback) + `GetPumpkinbase` + `GetPumpkinrough` + planter-row filters over `GetAllItem(2)`, sent through the shared chunked `MoveBatchBackpackItems` sender | PumpkinCarvingFeature.cs | A |
| Pad build hotkeys | BuildModule, Managers (GetModule), BuildStatusPanel (UI fallback) | PadBuildHotkeyFeature.cs | A (+ R dormant, G fallback) |
| Auto furniture repair | **HomelandProtocolManager.Repair(uint)** → RepairBuildItemNetworkCommand (the same static the in-game Repair button sends; `SetRepaired(uint)` = server-ack writer, never called by the mod), FurnitureBaseComponent.get_IsBroken (broken gate) and get_OwnerId == `PlayerDataCenter.GetSelfNetPlayerId` (own furniture only; `HomeNetId` is the house), pinned GetComponents scan, ≤8 sends per pass, **RepairResultEvent**{buildItemNetId@0, murdererNetId@4, errorCode@8} — non-zero (`RepairBuildItemFailed = 91`) moves an in-flight netId into a refused set that blocks re-sends; no ack at all after 12 s → drop + re-send. Heal = the next scan sees IsBroken clear and OwnerId still matches. HomelandSyncSystem dispatches the event and calls SetRepaired on ComponentRemoved&lt;BuildItemBrokenComponent&gt; | FurnitureAutoRepairFeature.cs | A + event hook |
| Resort auto-confirm (Extra tab) | **ConfirmBuildEndCommand.ItemNetId** via AuraMono `WebRequestUtility.SendCommand` (same packet as `SimulationProtocolManager.ConfirmBuildEnd`). Placed: `BuildingStatusChangedEvent` {entityNetId@0, isBuilding@4, buildEndUnixSeconds@8}, `AnimalProtocolManager.GetNetworkEntity`, `SimulationBuildEnd.IsSimulationPlacedItem`, `SimulationConfirmBuildCommand.IsPendingConfirmation(netId, true)`, `SimulationSystem.CanManageCurrentHotel`. Land: `PlotUnlockingBuildStatusChangedEvent` {recordNetId@0, areaId@4, isBuilding@8, buildEndUnixSeconds@16}, `HomePutAreaAnchorComponent.get_AreaId`, `EcsService.TryGet<EcsGroupedFilter<ResortSimulationUnlockingAreaComponent, IntKey>>`, `TryGetFirst(IntKey(areaId))`, `SimulationBuildProgressView.TryRead` remainingSeconds==0. Catch-up: pinned `Entities.GetComponents<FurnitureBaseComponent>` / `<HomePutAreaAnchorComponent>`. Homeland furniture ignored; land-anchor netIds from BuildingStatusChangedEvent ignored. Event wait continues after `buildEndUnixSeconds` until remainingSeconds==0 / `IsPendingConfirmation` | ResortSimulationAutoConfirmFeature.cs | A + S + event hooks |
| Resort shop price sort (Extra tab) | **SimulationCatalogPartLogic.CompareShopItems** (static, arity 2) via Mono `NativeDetour`. Vanilla order is `isUnlock`, `orderIndex`, `itemStaticId`. When the Extra toggle is on, the comparer ranks unlocked-first, then `SimulationShopModifiers.GetPurchasePrice` ascending, then the same `orderIndex` / `itemStaticId` tie-break. `GetVisibleItems` still builds the list and calls `List.Sort`. Card price is the same value `RenderItems` prints. Paint catalog and homeland `BuildStatusPanel` are not hooked. Toggle refresh resolves the live `SimulationBuildStatusPanelLogic._catalogPartLogic` and calls `RefreshUI` | SimulationShopPriceSortFeature.cs | A + NativeDetour |
| Resort auto-repair (Extra tab) | **HomelandProtocolManager.Repair(uint)** → `BuildItemRepairStartNetworkCommand` (`Entity` from `GetNetworkEntity`; `IsGodView` left false). No `PlayerStateRepair.StartRepair`, no occupy. Eligible = repair@btn: `SimulationBuildEnd.IsCompleted` / not `IsBuilding`, `TableSimulationPutItem.objectType` 1/2/4, `SimulationObjectDurabilityComponent.Value` at or below the Extra-tab trigger percent of effective max (default 0), `HomelandSystem.CheckInteractPermission(988)`. Skip `SimulationObjectMaintainComponent`, squirrel maintain, reserved `SimulationAssistantTaskTargetProperty` (Type Maintenance, Phase Reserved), refused netIds, and any child `MetaPointComponent` with `OccupyNetId != 0` (point occupied; children via `EntityGetter.GetChildren` + `TryGet<MetaPointComponent>`, not `Entities.GetComponents` — MetaPoint is an ECS struct). Gate: `SimulationModeUtil.IsInResortSimulation` and either (`CanManageCurrentHotel` + owner toggle, default on) or (not `CanManageCurrentHotel` + guest toggle, default off). Guest repair still requires `CheckInteractPermission(988)`. **RepairResultEvent** {buildItemNetId@0, murdererNetId@4, errorCode@8}; **SimulationObjectStatusChangedEvent** {NetId@0, AreaNo@4}. One in-flight send; 10 s ack wait sliced 0.25 s. Homeland auto-repair skips `IsSimulationPlacedItem` while in resort | ResortSimulationAutoRepairFeature.cs, FurnitureAutoRepairFeature.cs | A + event hooks |
| Furniture lights radius (Extra tab) | **HomelandProtocolManager.SwitchState(uint, uint, in UgcSwitch)** — the absolute overload the campfire button sends (`SwitchInteractionCommand`: `SetMask({Operate} + {Light} when Interaction.enableSwitchLight)` then this call; `buildRootNetId` = `FurnitureBaseComponent.get_HomeNetId` = `FurnitureBaseData.homeNetId`). **The two UgcSwitch bits drive different visuals**: `BatchEntity.cs:1645-1647` — `Get(Light)` → `_SetDyeColor` + `FieldComponent.SetLightingDirty(Light)` (model tint + room light), `Get(Operate)` → `SetProp` material property. The looping campfire flame is **not** that bit: `BuildActionClipComponent.InitInteractActionClip` `PlayAnim`s `config_interaction_{id}_on` at spawn (`MechanismItem.ugcSkills` is empty, so `UgcFunctionSwitch.SetOperate` plays nothing), and only `ExecuteActionNetworkEvent` replaces it. Confirmed on two clients: `quickCast` of `PlayerActionSwitchInteractArg` with `switchFlag` 1 (off clip) or 0 (on clip) before `SwitchState`; the body pose is not played; `SwitchState` alone is only the light. The feature does not play the timeline locally. Light-only flips (`SwitchState(netId, Idx)` = `data.Switch(idx)`) light models but produce no flame. Absolute payload `on ? 0b11 : 0b00` is idempotent. **Two 3-arg SwitchState overloads exist** ((…, Idx) toggle vs (…, in UgcSwitch) absolute) — resolution enumerates via `mono_class_get_methods` + `mono_signature_get_params` + `mono_type_get_type` and requires `{U4, U4, VALUETYPE}` whose param-2 type name is exactly `UgcSwitch` or `UgcSwitch&` (rejects `UgcSwitch.Idx`); unverified → never invoked. Capability: `TableData.DecodeTypeEntityData(int)` (static, EcsClient image, **empty namespace**) → `f_asLight` && (`id == 55` lighting OR `id == 221` outdoorlamp), else `ConfigManager.GetEntityScriptData(staticId, Feature.putitem)` → `GetInteractScriptDatas` / `GetPointLightScriptDatas`. Accept `enableSwitchLight` when the piece is not door/window and has no `switchIdx==2`; accept a point light when `AsLight.defaultOpen`, type is decoration/column/deskdecoration, and the piece has neither repair interact 988 nor `switchIdx==2`. `f_ugcSwitch` is not a lamp test: decoration id 50 sets it for all of 300001–309999, including Pumpkin Grimkin Surprise Box 302832 (PlayerEnter skill 500100116). Point lights alone are not a lamp test: snack machine 302391 has one. Plain `f_asLight` still spans bed/chair/catnest/… and those stay excluded. Payload is a pinned `UgcSwitch` (`object_new` + `value` field + `unbox`), absolute `0b11`/`0b00`. Verdict cached per staticId (cache hit must assign `lightPiece`). Sends ≤64 per press, closest-first. `AsLight.defaultOpen=0` for campfires ⇒ the local-owner forced-on branch in `HomelandUtility.GetLightState` does NOT apply; dead ends: `TableUgcSwitch`, `GetUgcSwitch(staticId, stage)`, `InteractionEffect` | FurnitureLightRadiusFeature.cs (shared helpers now in `HeartopiaComplete.AuraMono.cs`: `FindAuraMonoMethodByParamTypes`, `TryInvokeAuraMono{UInt,Int}Getter`) | A |
| Furniture dye | **Visitor shows a colour only when `Color32` equals a palette entry** of that `staticId`+`body` (`DyeColorConfig.GetColorIndexByStaticId`); one channel off draws `colors[0]`. Owner paints raw via `DyeColorClientUtil.GetDyeColor`. Panel: swatch/`_partDyeColorData` is local; Confirm (`fromBuild`) queues `OptionDyeColor` (`color = ToHex`, `colorIndex` 0, `texture` 0); `BuildStatusPanel.Save` uploads `BuildDyeData` only in `CraftState.Free`. `HandleDyeCost` skips the dye item for wall/quarterwall/floor; a window does not. Do not `GetComponents(DyeColorNewComponent)`. Detail: [DYE_REPLICATION.md](./DYE_REPLICATION.md) | FurnitureDyeFeature.cs, FurnitureDyePanelFeature.cs, HeartopiaComplete.UguiColorPicker.cs | A |
| Paint style unlock | **HouseUnlockClientService.IsHouseBuildUnlock(HouseBuildItemUnlockType, int)** (`EcsSystem/ClientSystem.Homeland/`) — the single door for wall/floor/ceiling paint styles, since `HouseTextureClientService.GetAllUnlockTexture` admits a `Housetexture` row either through it or through a `unlockConditionExpression` that is `PlayerHomeLevel >= 999` for 93 of the 137 rows (43 rows are unconditional). `BuildPaintPanel`/`DyeFurnitureSystem.GetMaterialByStableType` add no check of their own. **NativeDetour → true for `Texture` only**; `Material` and `None` fall through to the trampoline, because the same method also gates `HouseMaterialClientService.MaterialIsUnlock` (build-shop catalogue) and `IsHouseBuildItemModuleUnlock`, and the server refuses unowned items at save with `ErrorCode.ShopConditionNotEnough` → loc 92889 (`BuildSaveOption.BuildErrorCodeToTipId`). Second **NativeDetour → true** on **HouseTextureClientService.TextureIsUnlock(int)**, which `GetAllUnlockTexture` does *not* call (logic duplicated inline) but `CraftBank.CheckTextureIsLock` → `BuildModule.CheckCanPutModule` does. Both delegates return `byte`, never `bool` (Mono returns in AL; `Boolean` marshalling would read all of EAX). Installed once, never undone | PaintStyleUnlockFeature.cs, HeartopiaComplete.UguiBuildingContent.cs | A + NativeDetour |
| Push snap fix | **CrafeMode_Moving.Input_ConfirmMoveTowards** (only caller `SkillPrecast_ChestMove.ExecuteTask`; destination = piece position + `UgcInteractionTrigger._precision`×0.25 m × distance along the piece's own axis) refuses with `ErrorCode.CantMoveIfTooCrowded` (94157) from three sites: `(alignment.position - destination).XZ().AlmostZero()` after `RayDetection(ray down from destination+0.1, …, force: true)`; `placeZone == null` or `NotMatchPutFlag` (310); `OutOfPutZoneXZ` (309) from the alignment or from `GenConfirmOptions` → `BuildSingle.IsOutOfFieldBounds`. **NativeDetour on RayDetection(4)** → trampoline, then for a `CrafeMode_Moving` `this` (vtable→klass) with `force`: write `Alignment.position` XZ = ray origin XZ at any distance, rewrite 309 to Success. A null zone is re-probed by a second trampoline call from the piece position already in `_dstPosition` (`OnEnterFocus` = `craftBox.position`), with `_rayDistance` widened off its 0.2 m for that call, then XZ is restored. **NativeDetour on IsOutOfFieldBounds(4)** drops 309 while a one-shot arm is set (`CancelCraftResult` clears it). Offsets via `mono_field_get_offset`. Push animation = `CastSkill` → `Action_Skill_MoveChess` → `PlayerMovingChess`, only when `ExecuteTask` succeeds | PushSnapFixFeature.cs | A + NativeDetour |
| Push path clear | Same `Input_ConfirmMoveTowards`, after the snap check: `PhysicsExtension.BoxCastNonAlloc` (7-arg overload; the only caller) from the destination back along the step, half extents `craftBox.boxSize * 0.4`, `LayerMasks.Building`. A non-trigger hit that fails `Entity.IsSelfCollider` sets `ErrorCode.MovingPathHasBlocked` (93200, loc "Obstacles in the movement path."). **NativeDetour on that overload** → trampoline, then while the toggle is on and the hit count is > 0 return 0 so the loop does not assign 93200. 4-arg and 8-arg overloads (vehicle, ice) are untouched | PushPathClearFeature.cs | A + NativeDetour |
| Push obstacle ahead | Same method remaps `ErrorCode.HasCollision` (92349) to `CantMoveIfObstacle` (94156, loc "Obstacle ahead. Try another direction!"). HasCollision is either the alignment result from `RayDetection(force)` (`DetectCollisionAndFieldArea` → `IsPlacingCollisionSafe`) or `BuildSingle.GenConfirmOptions` → `IntersectionTesting.Test(in IntersectionTestContext, List, List)`. The snap check returns 94157 before either is reported. **RayDetection detour** (shared with the snap fix) writes alignment.result HasCollision → Success for a `CrafeMode_Moving` force call, and arms only when XZ will pass AlmostZero. **NativeDetour on IntersectionTesting.Test(3)** returns Success instead of HasCollision while armed. **NativeDetour on BuildSystemBaseMode.BuildFocus.CancelCraftResult** clears the arm (the push `finally`). Other Test results pass through | PushObstacleAheadFeature.cs | A + NativeDetour |
| Push out of range | Localization id **346** (`chs` -801261785) is "Out of placement range." That id is `ErrorCode.AlignmentInValidGrid`, returned by `Alignment.DetectAdsorption` / `SnapToFloatingGrid` when `_IsAlignmentPosInArea` fails. **RayDetection detour** writes alignment.result 346 → Success and restores destination XZ while the toggle is on. A near piece re-ray that returns 346 is accepted the same way | PushSnapFixFeature.cs | A + NativeDetour |
| Free place/rotate unlock | **BuildModule._freePlaceRotateStaticIdBlackList / _freePlaceRotateEntityTypeBlackList** (HashSet<int>, filled from `TableFreePlaceAndRotateBlackLists` by `InitFreePlaceRotateBlackList()`), read only by `BuildStatusPanel`/`SimulationBuildStatusPanel.ApplyFreePlaceRotateBlackList` (from `EnableTarget`, skipped for groups). The snap itself is `BuildSingle.GenConfirmOption` → `CraftMath.ReducePrecision(…, EffectiveAnglePrecision(anglePrecision, settings.rotatePrecision))` (Free → 1°); `GodCraftMode.OnUpdate` copies `HomelandSystem.rotatePrecision` every frame. Mod calls the init, then `Clear()`s both sets — `IsFreePlaceRotateBlackListed` has two 1-arg overloads, so no detour | FreePlaceRotateUnlockFeature.cs | A |
| Daily quest submit | BackPackSystem, TaskProtocolManager, ItemNetPair, TableData | DailyQuestSubmitFeature.cs | A (+ N) |
| Daily furniture submit (hand-picked) | XDTGame.UI.Panel.NewSubmitItemPanel, SlotDisplayData, XDTDataAndProtocol.Events.SubmitItemDialogueEvent | DailyQuestFurnitureSubmitFeature.cs | A + event hook (1, lazy) |
| Daily claims | EcsService, IOperationActivityCenterService, ITownGuidesService, IMailClientService, BattlePassSystem, *ProtocolManager, PuzzleSignActivity, UncoverPuzzle, FriendshipFireActivity / ClaimFriendshipFireCommissionRewardNetworkCommand / TableFriendshipFireConfigs, PaidResourceStageSystem / IPaidResourceStageSource.TryRequestNodeReward / PaidResourceGroupedTableSource / Event&lt;GroupedMissionSnapshotEvent&gt; / GroupedMissionClaimCommand, TaskSystem.IsSimulationGoalTask / TableSimulationTaskChain (category 0 Business Goals) / SubmitGameTaskNetworkCommand.GameTaskId, Santa's Trail 1160 UpdateActivityNodesProgress / UpdateActivityNodesState / ReceiveReward | DailyClaimsFeature.cs, DailyClaimsAutoClaimFeature.cs | A + S |
| Auto-like own home | **EmojiFeedBackProtocolManager.SendFeedBack(uint, List&lt;int&gt;, List&lt;int&gt;)** → EmojiFeedBackCommand (⚠️ NOT the dead `HouseLikeNetworkCommand` — the Mono client has no sender for it). Expression 999 = the only `Expression.emojiFeedBackTypes` row carrying `EmojiFeedBackType.Home`(4), which is why `EmojiReactionPanelLogic.ShouldQuickSubmit` skips the picker. Target = home owner's **player** netId (`HomeLikeTrackCellModel` passes the mailbox's `BuildComponent.OwnerId`). State/confirmation: `EmojiReactionPanelLogic.GetHomeTodayFeedbackGuid(uint)` (private static) + `IsEmojiFeedbackLiked(Guid)` — the pair the mailbox widget renders `alreadyLiked` from; an empty guid doubles as the "not in a room where this can work" gate. ⚠️ **`HouseLikeProtocolManager.GetSelfHouseLikeData()` does NOT answer for this path** — measured live 2026-08-27, neither `IsGaveLike` (= `HouseLikeHistoryStatComponent.IsGaveSelf`) nor `Today` moves across a clean send (`today 0, total 4`), and `HomeLikeUpdatedEvent` never fires for it either. Trigger: `EmojiFeedBackRecordUpdateEvent` (AudioRecordSyncSystem, on Added/Updated/Removed of `EmojiFeedBackRecordComponent`). Payoff: `HouseLikeBpComponent.LikeCount` → `StateEnum.HouseLikeLevel`(131) → `BpLikeLevel` 20/50/100 → Mailboxdecorate / MailBoxEmission | HomeLikeFeature.cs | A + event hook |
| Auto sell | BackPackSystem, TableData, sell protocol (HC) | HC | A + R + N |
| Net cook | CookingSystem, PrepareCookingNetworkCommand, Entities | HC | A + S + H |
| Pet feed | PetSystem, PetProtocolManager, TableData | PetFeedFeature.cs | A + R |
| Pet play | Meow/PetProtocolManager, TrackingCatPlay, TableDogLearningMotion | PetPlayFeature.cs | A + R |
| Pet gifts (Claim pet gifts) | PetModule.TakeGift → AnimalProtocolManager.TakeGift → AnimalGiftTakeNetworkCommand | PetGiftFeature.cs | A |
| Wild animal feed | WildAnimalSystem, WildAnimalProtocolManager, BackPackSystem | WildAnimalFeedFeature.cs | R + A |
| Wild animal gifts | WildAnimalProtocolManager.HaveGift, AnimalUtil, AnimalProtocolManager.TakeGift | WildAnimalGiftFeature.cs | A |
| Visiting animal gifts (radar + auto-claim) | WildAnimalComponent (view), AnimalProtocolManager.GetNetworkEntity, WildAnimalProtocolManager.HaveGift(EcsEntity), AnimalProtocolManager.TakeGift | WildAnimalVisitGiftFeature.cs | A |
| Repair Kit radar (Radar → **Misc**) | ToolRestorerComponent, ToolRestorerComponentData, ToolRestorerEvent, ToolRestoreDestroyEvent (land), ToolRestorerProtocolManager.CmdRemoveRestorer, BuffConfig.range | RepairKitRadarFeature.cs | A |
| Santa's Trail radar (Radar → **Events**) | SequentialPhotoCheckinActivity.TryGetCurrentTarget, IOperationActivityCenterService.TryGetPhotoCheckinTarget / TryGetPhotoCheckinState / IsActivityAlive, PhotoCheckinActivityComponent, TableActivityPhotoCheckinTarget, ClientLocalEntityManager._entityNetIdDic, GameTimeUtility.CheckInSpecifiedTimePeriod(50284), TakingPictureResult, DataUpdated/DataCreated&lt;PhotoCheckinActivityComponent&gt; | SantaPhotoMarkerFeature.cs | A + event hooks |
| Shop buy-all coin | ShopSystem, ShopItemData, ShopShelfProtocolManager, BuyStoreItemCommand, ClothesStoreEntry, ClothesStoreBuyItemsCommand, PlayerServiceSystem | ShopBuyAllFeature.cs | A (+ R listing/buy fallback) |
| Homeland sow/fertilize | CropProtocolManager, GrowCropNetworkCommand, SeedBagCommand, BuildSingle, CropComponent | HomelandFarmFeature.cs | A + R |
| Homeland privacy pause | Entities.fieldSystem, FieldComponentSystem.GetFieldByOwnerId, FieldComponent.minCorner/maxCorner, LevelObject.localToWorldMatrix, RemotePlayerComponent | HomelandFarmPrivacyPauseFeature.cs | A |
| Puzzle | JigsawPuzzleSystem, JigsawPuzzleProtocolManager, DataCenter | PuzzleNetFeature.cs | R + A |
| NPC teleport | TableData.TableNpcs | HC | A + R + N |
| Noclip / TP | Unity CharacterController, Transform | *Patch.cs | I + H |
| Mod teleport | BaseLocomotion.Tick, PlayerMoveComponent.Move, Entity.SetPositionAndRotation, XDCollider.set_position, MovementComponent._currYaw | ModTeleportFeature.cs | Mono NativeDetour + AuraMono invoke |
| Bunny hop | Player move/state components | BunnyHopFeature.cs | A |
| Custom jump (arc) | LevelScriptableConfig (**static `<Instance>k__BackingField` declared on the INFLATED GENERIC base `ConfigurableSingleton<LevelScriptableConfig>` — must go through `TryGetAuraMonoStaticObjectField`; `get_Instance` is an inflated-generic static invoke = crash trap**) → `playerMotion` → MotionConfig floats JumpingInitSpeed/JumpingHighest/Gravity/FallingSpeedLimit. Consumers: StandLocomotion:758 (launch = direct Velocity.y write) and :406-443 (hold gravity solved so the apex lands on JumpingHighest — which is why JumpingInitSpeed alone does NOT raise a held jump); same statics also feed SkateLocomotion / HoldingHandLocomotion / PlayerObserverLocomotion. Height↔speed conversion is JumpBedComponent._GetInitSpeedByHeight's `v=sqrt(2·g·h)` | JumpTuningFeature.cs | A |
| Analog move (gamepad) | MonoInputManager.SendMoveValueToControl, LocalPlayerComponent.OnLeftJoystickPerformed, PlayerMoveComponent.SetMoveJoystick, CameraComponent.ToCameraSpaceJoystick | MovementInputFeature.cs | A + W (XInput) |
| Auto repair / eat | ToolSystem, DataUpdated<ToolComponent>, DataUpdated<TakenToolComponent>, DataRemoved<TakenToolComponent>, BackPackSystem, EcsService, TableData.GetEntity + TableEntity.tags + TableEntityTagType (Normal Food: event-dish tags). Own-kit probe (2026-11-03): pinned `GetComponents(XDTLevelAndEntity.Gameplay.Component.DisplayItem.ToolRestorerComponent)` scan, `ownerNetId` read out of the boxed inline `_componentData` (staticId alongside), compared to `TryResolveSelfPlayerNetId`; gates every durability trigger and every USE step, because the server caps placed restorers per player and a throw against the cap answers `CanPutRecoverToolEvent{Result=false}` → `UiAlertWithCancelEvent{contentText=81}` = loc 874170627 "Unable to place more! Clear existing Repair Kits and place new ones?" (ToolRestorerProtocolManager.CanPutRestorerResult) | HeartopiaComplete.AutoEatRepair.cs, HC | A |
| Warehouse bypass | BagPanel (`InitPanel` / `RefreshInHomeLandEvent` / `IsPlayerInHomeLand`), UIPanelOpen/Closing/Close/VisibilityChanged, RefreshInHomelandEvent | WarehouseBypassFeature.cs | W + A + event hooks |
| Game UI timings | ConfigManager (Managers._serviceDic), TipConfig, TipShowTimeConfig, LightToastPanel (reader) | GameUiTimingsFeature.cs | A |
| Minimap zoom (HUD minimap scale, speed auto-zoom) | CommonMapBar (TriggerByMe offset = -pos.xz*MapRatio*0.55 into maproot@t/dec_sketch@t@img + map_sketch@t; StatusPanel and VehicleStatusPanel each own one), MiniMapSpotWidget (SetData base scale 1.15/1.3, RefreshMiniMapPosition), MiniMapSystem (DataModule) distance/trackDistance fields, MovementComponent._realSpeed, VehicleManager.GetSelfEntityVehicle → VehicleComponent.RunForwardMaxSpeed/controller → VehicleControllerBase.moveSpeed/_locomotion (Normal vs Remote) | MiniMapZoomFeature.cs (+ HeartopiaComplete.UguiMiniMapContent.cs) | A |
| Skip craft / dye animation | MakeItemCommand (craft + dye + draw-overlay all funnel here), PlayerCraftsmanArg/PlayerCraftsmanAction (AnimParamHash.Craftsman / .Dye, controller `interactivecraftsman`), ActorBehaveClip (OnBehaveFinish = CancelOccupyCommand + HUD restore + RewardToast), BaseActorComponent.animationComponent/.actionGraph, AnimationComponent.IsAnimState, ActorActionGraph.actionContext (cast identity), **ActorActionGraph.EndCasting()** (the lever — same path AbilityCaster.TickGraph takes on natural completion; NOT Stop()), MakeItemResultEvent (EventCenter hook = trigger). Context: PlayerActionGraph.GetBeforeActions prepends Generic_MoveStride + Generic_FaceDirectionAction, and the walk is NOT cut — Generic_MoveStride.OnBehaveFinish does WorldPlaceTo(_destination) unconditionally, so the trip is unavoidable | CraftAnimationSkipFeature.cs | A + event hook |
| Direct craft send | MakeItemCommand.IsExecutable (**NativeDetour → -1 = InteractErrorCode.Invalid**, same lever as InstantTeleport), ButtonCommand&lt;T&gt;.ExecuteAsync (skips OnExecuteAsync on non-zero), PlayerInteraction.ToastInteractError (ignores Invalid → silent), MakeItemEvent (arg payload; offsets from mono_field_get_offset − 2·IntPtr, NOT guessable — mixes scalars with a List&lt;&gt; ref), CraftCompositeDetailPanel._Make (already CloseView's both panels before submitting), MakeItemNetworkCommand + WebRequestUtility.SendCommand&lt;T&gt; (inflated; avoids CraftProtocolManager.MakeItem's `int?` param), **ItemReleaseNetworkCommand** (`XDT.Scene.Shared.Modules.Occupy`; CharacterPartMask.Body=1) = the mandatory occupy release the skipped flow owed — without it `LevelObject.isOccupied` stays set and `LocalPlayerComponent.EnabledInteraction` suppresses the bench's interact icon | CraftDirectSendFeature.cs | A + NativeDetour |
| Carpet Stamp (stampede carpets) | UGCWorld._uActors, UActor (StaticId/UgcType), UgcOperateCommand, UgcOperateMethod, WebRequestUtility.SendCommand, PhysEventSkill/UGCTriggerCase (reference) | CarpetStampFeature.cs | A + S (inflated SendCommand<UgcOperateCommand>) |
| Oak-Oak / Flawless Fluorite radar (daily roamers, Radar → **Daily** group) | **Entities.GetComponents&lt;CollectableAdvancedTreeComponent&gt; / &lt;CollectableAdvancedStoneComponent&gt;** (the scan; identity = the component class), position off `entity`, cooldown off the `_collectable` sibling's `inCold`. Table side: TableAdvCollect (42001→401 tree, 42002→402 stone), TableAdvcollectable (p_advcollectable_oakee/agentm_skeleton), MapDynamicResource rows 1/2 (mapPosId=0 + mapPosConfig — the only two "pick from a pool" rows). MapResourceSystem.AddAdvancedCollectableEntityData builds these entities with NO StaticEntityData and their itemTypeID reads 0, so ⛔ RefreshCollectableScan's snapshot drops them (`staticId<=0 && produceId<=0`) — measured, don't filter it on ProduceId. ⛔ No LevelEntityComponent either (skeleton/Avatar entities) — measured `walked=868 matched=0`, so range cannot be extended past the server AOI. Server-side and therefore NOT readable: MapResourceRefreshConfig (2-year per-day point schedule), TableMapRareResourceConfig (stripped to `id`), PlayerMapResourceFreshSaveComponent | RoamingCollectableFinderFeature.cs | A |
| Research diagnostics | ResearchSystem (DataModule), ResearchProtocolManager, GameTimeUtility, ShopSystem.GetStoreBuyCount(142), TableData.GetResearchLevelUpgrade, EventCenter.DispatchEvent&lt;Research*OpenEvent&gt;, 13 research EventCenter events | ResearchDiagnosticsFeature.cs | A + S (event hooks + dispatch) |
| Order machine (Research / Order page) | PlayerDataCenter.GetSelfEcsEntity, StoreHelper.TryGetStoreEntity (`XDT.Scene.Shared.Modules.DepartmentStore`), NetworkEntityRef.get_Entity, **EcsEntityExtensions.GetComponentValues(in EcsEntity, ref object[])** (the non-generic way to read an ECS struct component — no inflated `TryGet<T>`), SubscriptionComponent (`EcsClient.XDT.Scene.Shared.Modules.DepartmentStore`: Id = storeGroupId, RefreshTime = arrival), GameTimeUtility.ParseToUnixMs / GetUnixTimeMs (`XDTDataAndProtocol.ProtocolService`), ShopItemData(int).name, ShopSystem.GeOrderShopMachineState (DataModule; 1 none / 2 in transit / 3 arrived), UIManager.OpenView(Type) on OrderShopItemPanel / ShowOrderedShopItemPanel / OrderShopBuyPanel; reference: OpenOrderShopPanelCommand [80001], ShopModule, SubscriptionNetworkCommand / SubscriptionOptNetworkCommand, TableSubscriptionticket (4001 normal 7 d / 4002 immediate) | OrderShopFeature.cs (+ HeartopiaComplete.UguiOrderShopContent.cs) | A |
| Chat Translate Unlock | ReceiveChatMessage + RequestTranslateStreamResultEvent (EventCenter hooks), ChatProtocolManager.RequestTranslateStream, ChatSystem.GetChatRecordData/GetTranslatedCache, LocalizationManager.GetLanguageKey, ChatSystem/ChatModule (reference: client-side langKey gate) | ChatForceTranslateFeature.cs | A + event hooks |
| UI input auto-focus | **SearchAndFilterPanel** / **AlertPanel** (`useInputField`) / **ChatRecordPanel** — Unity `GameObject.Find` on `SearchAndFilterPanel(Clone)` / `AlertPanel(Clone)` / `ChatRecordPanel(Clone)` + uGUI `InputField` paths under each root (`commonpopup_m/.../search/description@input@go`; `AniRoot/.../inputField@w@go/field@input` only when `inputField@w@go` is active; `AniRoot/.../inputfield@input`); **not** HUD `HudChatWidget`. Open detection: **XDTGame.Framework.UI.UIPanelOpenEvent** / **UIPanelClosingEvent** / **UIPanelCloseEvent** (`payloadBytes=0`; `panelType` unreadable) → probe which whitelist root newly became active; 1 s `GameObject.Find` poll when hooks not live; +1 frame `Select()` + `ActivateInputField()` | UiInputAutoFocusFeature.cs | W + event hooks |
| Stranger Chat Bypass | **ChatVisibilitySystem.IsFriendChatVisible(long) — NativeDetour, conditional passthrough** (image XDTLevelAndEntity; the last gate of ResolveMessageCore, resolved per incoming message at ChatModule:133 — no caching). Reference: ChatVisibilityResult channels (record/bubble/emoji), SelfRoomSystem.IsInSelfRoom + IsOnlyFriendChatVisibility (the self-room branch the OLD field-force abused — do not force IsInSelfRoom: it poisons room timers/panels and lets UpdateChatVisibility send SelfRoomSetChatVisibility_InRoom, a server-side room setting nothing reverts) | HeartopiaComplete.SelfRoomChat.cs | A + NativeDetour |
| Clean Photos (hide mod surfaces in in-game photos) | **CanvasSnapStateRequestedEvent** (`XDTGame.UI`, XDTLevelAndEntity image; {active@0, controlJoy@1, controlChat@2}) — dispatched globally (`DispatchEvent(in T)`) by `UICanvasBridgeUtility.SetSnapState`: `GamePhotoMode.Photograph` (menu camera) and `PhotoSystem.QuickSnap` (balloon / sightseeing / coaster / skate / hide-and-seek) bracket each `ScreenCaptureUtil` backbuffer read. Reference: `UIManager.SetLayerForSnap` → `ApplyUiHideSources` hides the GAME's physical UI layers except Bottom/Float; mod canvases are not in `_physicalLayerDic` — that is the leak. Roots registered only from the mod's own creation chokepoints (`CreateUguiWindow`, toast root, status-overlay root, ESP overlay root, radar container) — never by GameObject scan; hide re-applied every frame at end of `OnLateUpdate` while snap-active; restore replays each root's saved `activeSelf`; 10 s watchdog + world-epoch force-restore | HeartopiaComplete.PhotoSnapUi.cs (+ registrations in `HeartopiaComplete.UguiKit.cs`, `.UguiToast.cs`, `.UguiStatusOverlay.cs`, `.UguiOverlay.cs`, `.Radar.cs`) | A + event hook |
| Game LOD (world detail / draw distance) | Managers._serviceDic → IRenderingSystem.LoaderManager.SetParam + AreaPriorityManager.UpdateGlobalLodBias, IConfigManager.RenderLoadConfig getters (revert), LayerDistanceCulling.Instance, RenderingSettings.Instance.GetCurrentURPAsset().shadowDistance (all EngineWrapper), SignificanceManager (DataModule).Enable, Entities.GetComponents&lt;LevelEntityComponent&gt; + SetForceNineCell/_nineCellRange (NineCell), TreeLoad.SetAllDynamicInstanceBlockEnable + HomeLoad.Inst (InstanceBlock rebake), PlayerPrefs "PC_LODBIAS"; reference: EntityResLoad_NineCell, ObserverPanel (game's own debug blueprint). REMOVED 2026-07-27: BrgManager.ForeceLOD0 (native _BrgRenderSystem._Add discards per-instance override materials → all UGC textures blank) and the PhotoFrameComponent.PhotoLodDis element writes (built against a hypothesis that turned out not to be the cause) | GameLodFeature.cs (+ HeartopiaComplete.UguiGameLodContent.cs) | A |
| UGC Texture Cache (blank photo frames/screens/puzzles fix) | LocalTextureCacheService (XDTBaseService.Services.Cache) static fields _texture2dCacheManagerForLimited/Announcement/Draw → ._lruPool (IO.LRUPool&lt;T,T1&gt;) → .capacity field write (AuraMono, verified every ~5s); ScreenCaptureUtil.CACHE_PATH (reused from PicturesDecryptFeature) for the on-disk purge. UI moved from Pictures into Game LOD (Furniture & Buildings section) 2026-07-26 once confirmed the real trigger is Game LOD's furniture draw-distance extension bursting UGC downloads, not solvable by this feature's own controls alone — see project memory ugc-texture-cache-blank-fix / world-lod-streaming-map r13 for the unresolved investigation. (A third control, a Mono NativeDetour on DownLoadTexture2dAdvancedLoader.OnDownLoadFailed, was retired 2026-07-26 after crashing on 3 live hits — see auramono-native-hook-and-settings-gotchas.) | UgcTextureCacheFeature.cs (+ section in HeartopiaComplete.UguiGameLodContent.cs) | A |
| Music player (.bin) | MusicProtocolManager, PlayInstrumentData, TableData.GetMusicaudio, InstrumentInfoFromServer, AudioPlaybackComponent (RECM format), AkSoundEngine | MusicPlayerFeature.cs | A + R (AkSoundEngine via interop reflection) |

---

## 5. Workflow: from dump to mod fix

1. Enable the feature in-game → read the log (`auraLastError`, `[BubbleFeature]`, `[AutoFishing]`).
2. Find the type:
   - Gameplay / ECS / protocol → **`ilspy-dumps`** (§3 namespaces).
   - Bootstrap / launcher / `GameApp` → **`gameassembly-dumps`** (§1.5).
   - Runtime hook → **`<Game>/BepInEx/interop/`** or live log assembly list.
3. Verify **method name and arity** against the mod source (`FindAuraMonoMethodOnHierarchy(..., "GetAllItem", 1)`).
4. Add aliases to `FindLoadedType` if the namespace changed (`Gameplay` vs `GamePlay`, `Il2Cpp` prefix).
5. Pick the channel: server action → **S**; client read → **R**/**A**; Unity motion → **H**.
6. For IL2CPP-only APIs with empty bodies, use RVA + `script.json` in a disassembler.
7. Test **in town**, not on the main menu.

---

## 6. Related documentation

| Document | Contents |
|----------|----------|
| [ARCHITECTURE.md](./ARCHITECTURE.md) | Overall game + mod architecture |
| [TYPE_RESOLUTION.md](./TYPE_RESOLUTION.md) | FindLoadedType, miss cache, shape checks |
| [GAME_TYPES_AND_SERVICES.md](./GAME_TYPES_AND_SERVICES.md) | EcsService, ClientSystem, DataModule, Daily Claims type table |
| [GAME_ASSEMBLIES_AND_TOOLS.md](./GAME_ASSEMBLIES_AND_TOOLS.md) | Interop vs MonoDump vs IL2CPP dumps; regeneration commands |
| [BACKPACK_AND_ITEMS.md](./BACKPACK_AND_ITEMS.md) | Three inventory pipelines |
| [FEATURES.md](./FEATURES.md) | User-facing menu features |
| [HOMELAND_SOW_ALIGNMENT.md](./HOMELAND_SOW_ALIGNMENT.md) | Homeland sow wire vs UI, manure visual root cause, mod algorithm |
