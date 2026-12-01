# Six New Roles Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add six classic-mode roles to TOU Mira — Corruptor, Anarchist, Photographer, Russian Roulette, Dealer, Decoy — each with its own option group, wiki entry, colour and en_US/pl_PL text.

**Architecture:** Every role follows the existing per-role layout: a role class (`ITownOfUsRole`, `IWikiDiscoverable`, `IDoomable`), an `AbstractRoleOptionGroup<T>`, buttons deriving from `TownOfUsRoleButton<TRole>` / `TownOfUsRoleButton<TRole, PlayerControl>`, static event classes with `[RegisterEvent]`, and `[MethodRpc((uint)TownOfUsRpc.X)]` for synced state. Roles are discovered automatically by MiraAPI; no registration list exists. Variant C from the spec: all six are built in one pass, the project must compile after each task, in-game testing happens in the final task.

**Tech Stack:** C# / .NET 6, BepInEx IL2CPP, Reactor (`MethodRpc`, `Coroutines`), MiraAPI (roles, options, events, `CustomButtonSingleton`, `RpcCustomMurder`), Unity (IL2CPP interop).

**Spec:** `docs/superpowers/specs/2026-12-02-six-new-roles-design.md` — read it first; option ranges and defaults in its tables are authoritative and are not repeated here.

## Global Constraints

- Build command (verification for every task): `dotnet build TownOfUs/TownOfUsMira.csproj -c Debug` from repo root → must end with "Build succeeded" / "Kompilacja powiodła się" and produce **no warnings in files created or modified by the task**.
- There is no unit-test project (IL2CPP game types cannot be instantiated outside the game). Per-task verification = build + the code review checks listed in the task; gameplay verification is Task 8.
- Folder / namespace layout (match existing files exactly):
  - Roles: `TownOfUs/Roles/Classic/<Team>/<Alignment>/XRole.cs`, namespace `TownOfUs.Roles.Crewmate|Impostor|Neutral`
  - Options: `TownOfUs/Options/Roles/<Crewmate|Impostor|Neutral>/XOptions.cs`, namespace `TownOfUs.Options.Roles.<Team>`
  - Buttons: `TownOfUs/Buttons/Classic/<Team>/<Alignment>/X<Ability>Button.cs`, namespace `TownOfUs.Buttons.<Team>`
  - Events: `TownOfUs/Events/<Team>/XEvents.cs`, namespace `TownOfUs.Events.<Team>`
  - Shared modules: `TownOfUs/Modules/…`, namespace `TownOfUs.Modules`
- Every managed-typed member on an IL2CPP-injected class (role classes, MonoBehaviours) carries `[HideFromIl2Cpp]`.
- Coroutines check the object they drive **after** each `yield` (see `CartographerMarker.FrameTimer`).
- Reports/state store `PlayerId` + captured data, never `PlayerControl` references kept across rounds.
- State is cleared in `Deinitialize` and `LobbyStart`.
- Option attributes: counts use `MiraNumberSuffixes.None, "0"`; seconds use `MiraNumberSuffixes.Seconds`; percentages use `MiraNumberSuffixes.Percent, "0"`. Option title keys: `TouOption<Role><Name>`.
- Locale keys: `TownOfUsMira.Role.<Role>`, `.IntroBlurb`, `.MedDescription`, `.TabDescription`, `.WikiDescription`, ability names `TownOfUsMira.Role.<Role><Ability>` and `.WikiDescription`. Add to **both** `Resources/Locale/en_US.xml` and `Resources/Locale/pl_PL.xml`.
- New RPC ids: append to the end of `TownOfUsRpc` in `TownOfUs/TownOfUsRpc.cs` (before the closing brace of that enum, never in the middle).
- New colours: add to `TownOfUsColors.cs` next to same-team roles, `UseBasic ? <team basic colour> : new Color32(...)`:
  Corruptor `(128, 0, 64)`, Anarchist `(255, 85, 0)`, Photographer `(240, 200, 120)`, RussianRoulette `(120, 120, 120)`, Dealer `(0, 128, 96)`, Decoy `(150, 90, 60)`.
- Placeholder assets only (no new art): reuse existing `TouRoleIcons`, `TouAudio`, `TouBanners.PlaceholderRoleBanner`/`NeutralRoleBanner`, button sprites from `TouCrewAssets`/`TouImpAssets`/`TouNeutAssets`, with the `LegacyAssets.IsLegacy ? Legacy… : …` pattern for `ILegacyCapable` buttons.
- Neutral roles: `Team => ModdedRoleTeams.Custom`, base `NeutralRole`, `GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()`. Russian Roulette and Anarchist do **not** implement `IContinuesGame` (owner decision: they never block game end).
- Git: work on branch `feature/six-new-roles`; commit at the end of each task **only if the user has approved committing**, message `feat: add <Role> role` with the attribution trailer from the session.

## Review Focus

1. **A fake Decoy body read as a real death by other roles** (Glitch Mimic, Mirrorcaster, Medium, Altruist, Undertaker, Janitor, Scavenger, Chef, Forensic, freeplay buttons). Expected: every such check ignores it. → Task 7 Step 3 audits every `FindObjectsOfType<DeadBody>` / `GetBodyById` call site.
2. **Dealer target who disconnects / is jailed / dies mid-meeting before choosing.** Expected: bet cancels silently, meeting continues. → Task 6 Step 5.
3. **Two Dealers or Dealer + Knighted / revealed Mayor / Prosecutor on the same target.** Expected: double vote adds exactly one extra `CustomVote`; Prosecutor still overrides. → Task 6 Step 4.
4. **Roulette pull when the meeting starts mid-animation.** Expected: the pre-rolled outcome is applied only if no meeting has started; otherwise discarded and the pull is not counted. → Task 5 Step 3.
5. **Anarchist counter after host migration.** Expected: new host continues from last synced value. → Task 2 Step 3 (every client keeps the last synced value; host-side counting starts from it).

---

### Task 1: Corruptor (Impostor Support)

**Files:**
- Create: `TownOfUs/Roles/Classic/Impostor/ImpostorSupport/CorruptorRole.cs`
- Create: `TownOfUs/Options/Roles/Impostor/CorruptorOptions.cs`
- Create: `TownOfUs/Buttons/Classic/Impostor/ImpostorSupport/CorruptorCorruptButton.cs`
- Create: `TownOfUs/Events/Impostor/CorruptorEvents.cs`
- Create: `TownOfUs/Modifiers/Impostor/CorruptedMarkModifier.cs` (timed/meeting-ended mark, visible to impostors)
- Modify: `TownOfUs/TownOfUsColors.cs`, `TownOfUs/TownOfUsRpc.cs`, `Resources/Locale/en_US.xml`, `Resources/Locale/pl_PL.xml`

**Interfaces:**
- Produces: `CorruptorRole.CorruptedConsoles : HashSet<int>` (console ids, `[HideFromIl2Cpp]`), `static void CorruptorRole.RpcCorruptConsole(PlayerControl corruptor, int consoleId)`, `static void CorruptorRole.RpcTriggerCorruption(PlayerControl victim, int consoleId, uint taskId)`.

- [ ] **Step 1:** Options class with the six options from spec §3 (types: float for numbers, bool for toggles).
- [ ] **Step 2:** `CorruptorCorruptButton : TownOfUsRoleButton<CorruptorRole, Console>` — target = nearest `Console` within its `UsableDistance` that has at least one task attached for any player and is not already corrupted; `CanUse` false when `CorruptedConsoles.Count >= MaxActiveCorruptions`. `OnClick` → `RpcCorruptConsole`. Cooldown from options + `MapCooldown`, clamp 5–120 like other buttons.
- [ ] **Step 3:** Impostor visibility: in `CorruptorEvents` per-frame HUD hook (follow how Trapper/other roles outline objects; `Console.Image.material.SetColor("_OutlineColor", …)` + `SetFloat("_Outline", 1)`) — only when `PlayerControl.LocalPlayer.IsImpostorAligned()`.
- [ ] **Step 4:** Trigger: `[RegisterEvent] CompleteTaskEvent` — if `@event.Player.AmOwner`, player has real tasks (not impostor-aligned, not a fake-task role: use `@event.Player.Data.Role.TasksCountTowardProgress`), and the task's console id (`task.FindConsoles()` / `NormalPlayerTask` console ids) is in any active Corruptor's `CorruptedConsoles` → `RpcTriggerCorruption`. Handler: remove console id; if `ResetTaskProgress` → task reset (builder's choice per spec; requirement: task shows incomplete and the global task bar decreases); add `CorruptedMarkModifier` (duration from `MarkDuration`, 0 = until meeting); if `VictimIsNotified` show notification to victim.
- [ ] **Step 5:** `StartMeetingEvent` → clear all `CorruptedConsoles` unless `CorruptionsPersistThroughMeetings`; remove marks with duration 0.
- [ ] **Step 6:** Role class: Impostor Support, wiki ability entry, colour, `Deinitialize`/`LobbyStart` clear, locale (en + pl).
- [ ] **Step 7:** Build. Expected: success, no new warnings in these files.
- [ ] **Step 8:** Commit (if approved).

### Task 2: Anarchist (Neutral Evil)

**Files:**
- Create: `TownOfUs/Roles/Classic/Neutral/NeutralEvil/AnarchistRole.cs`
- Create: `TownOfUs/Options/Roles/Neutral/AnarchistOptions.cs` (+ `enum AnarchistSabotageType { Lights, Comms, Both }` in same file)
- Create: `TownOfUs/Buttons/Classic/Neutral/NeutralEvil/AnarchistDisruptButton.cs`
- Create: `TownOfUs/Events/Neutral/AnarchistEvents.cs`
- Create: `TownOfUs/Utilities/SabotageUtils.cs`
- Modify: colours, RPC enum, both locale files

**Interfaces:**
- Produces: `static bool SabotageUtils.IsAnySabotageActive(bool includeDoors)`; `AnarchistRole.SabotageSeconds : float`; `static void AnarchistRole.RpcSyncProgress(PlayerControl anarchist, float seconds)`; `AnarchistRole : NeutralRole, ITownOfUsRole, IWikiDiscoverable, IDoomable, IProgressTally`.

- [ ] **Step 1:** `SabotageUtils.IsAnySabotageActive(includeDoors)`: iterate `ShipStatus.Instance.Systems` values, `TryCast<IActivatable>()`, return true if any `IsActive` (covers lights, comms, reactor, O2, heli, mushroom, Hex Bomb). Doors (`SystemTypes.Doors`) only when `includeDoors`.
- [ ] **Step 2:** Options per spec §1 (option renamed "Progress Visible To Dead Players").
- [ ] **Step 3:** Counting (host only, in `AnarchistEvents` via a `HudManager.Update` postfix or coroutine started on `RoundStartEvent`): while game started, no meeting/exile in progress, Anarchist alive, `IsAnySabotageActive(DoorsCountTowardProgress)` → `SabotageSeconds += Time.deltaTime`; call `RpcSyncProgress` once per whole second crossed. All clients store the synced value (host-migration safe).
- [ ] **Step 4:** `WinConditionMet()` → `!Player.HasDied() && SabotageSeconds >= SabotageSecondsToWin` (ends game via existing `NeutralRoleWinCondition`).
- [ ] **Step 5:** `IProgressTally.ProgressOnName`: show `"{(int)seconds}/{target}s"` to owner; to dead locals only if the option is on.
- [ ] **Step 6:** `AnarchistDisruptButton : TownOfUsRoleButton<AnarchistRole>`; `MaxUses` from `DisruptUsesPerGame` (button hidden when 0); `CanUse` false while `IsAnySabotageActive(false)`; `OnClick`: pick type (Both → `Random.value < 0.5f`), then lights: `ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Sabotage, (byte)SystemTypes.Electrical)`; comms: `(byte)SystemTypes.Comms`. Vent permission from `CanVent` via role `CanUseVent`.
- [ ] **Step 7:** Role class, wiki, colour, locale (en + pl). Build. Expected: success.
- [ ] **Step 8:** Commit (if approved).

### Task 3: Photographer (Crewmate Investigative)

**Files:**
- Create: `TownOfUs/Roles/Classic/Crewmate/CrewmateInvestigative/PhotographerRole.cs`
- Create: `TownOfUs/Options/Roles/Crewmate/PhotographerOptions.cs`
- Create: `TownOfUs/Buttons/Classic/Crewmate/CrewmateInvestigative/PhotographerSnapButton.cs`
- Create: `TownOfUs/Events/Crewmate/PhotographerEvents.cs`
- Create: `TownOfUs/Modules/PhotographerPhoto.cs` (data records)
- Create: `TownOfUs/Modules/PhotographerMapOverlay.cs` (meeting mini-map)
- Modify: colours, both locale files

**Interfaces:**
- Produces: `record PhotoSubject(byte PlayerId, int DisplayedColorId, string DisplayedName, Vector2 Position, bool IsBody)`; `record PhotographerPhoto(SystemTypes? Room, float TakenAt, List<PhotoSubject> Subjects)`; `PhotographerRole.Photos : List<PhotographerPhoto>` (`[HideFromIl2Cpp]`).

- [ ] **Step 1:** Options per spec §4.
- [ ] **Step 2:** `PhotographerSnapButton : TownOfUsRoleButton<PhotographerRole>`, `MaxUses` = `PhotosPerRound`, uses reset on `RoundStartEvent` (as in `CartographerEvents`). `OnClick` builds the photo locally: for each other player alive and visible (`!player.inVent`, renderer visible — skip invisible/swooped players: `player.cosmetics.currentBodySprite.BodySprite.color.a > 0.5f` or the project's existing visibility helper if one exists), within `ShipStatus.Instance.MaxLightRadius * PlayerControl.LocalPlayer.lightSource.viewDistance` equivalent (`PlayerControl.LocalPlayer.lightSource.viewDistance`) and not occluded (`PhysicsHelpers.AnythingBetween(localPos, targetPos, Constants.ShipAndObjectsMask, false)` false). Captured colour/name = **displayed** appearance (`player.cosmetics.ColorId`, `player.cosmetics.nameText.text`), so morph/camo/mimic are respected. Bodies (`DeadBody`, excluding Decoy fakes once Task 7 lands — use `DeadBodyUtils.IsFake` from Task 7; until then all bodies) when `IncludeDeadBodies`. Room via `ShipStatus.Instance.FastRooms` / `PlainShipRoom` containing local position.
- [ ] **Step 3:** On `StartMeetingEvent` for owner: chat report via `MiscUtils.AddFakeChat` — one line per photo: `"{PhotoLabel} {n} — {room}, {secondsBefore}s: {names}"`, room/time parts controlled by options; bodies suffixed with localized "(body)".
- [ ] **Step 4:** `PhotographerMapOverlay`: when `ShowMiniMap`, a meeting button (use `MeetingMenu`-style button or a HUD button visible in meeting) opens the vanilla map (`HudManager.Instance.ToggleMapVisible` with `MapOptions.Modes.Normal`) and places coloured dots (`PoolablePlayer`/`SpriteRenderer` from `MapBehaviour.HerePoint` template, coloured via `PlayerMaterial.SetColors(colorId, renderer)`) at `Position / ShipStatus.MapScale` for the selected photo; arrows/clicks cycle photos. Dots destroyed when map closes.
- [ ] **Step 5:** Clear photos on `EndMeetingEvent`, `Deinitialize`, `LobbyStart`.
- [ ] **Step 6:** Role class (Crewmate Investigative, `DoomHintType = Insight`), wiki, colour, locale. Build. Expected: success.
- [ ] **Step 7:** Commit (if approved).

### Task 4: Russian Roulette — role, odds, kill/suicide (Neutral Evil)

**Files:**
- Create: `TownOfUs/Roles/Classic/Neutral/NeutralEvil/RussianRouletteRole.cs`
- Create: `TownOfUs/Options/Roles/Neutral/RussianRouletteOptions.cs`
- Create: `TownOfUs/Buttons/Classic/Neutral/NeutralEvil/RussianRoulettePullButton.cs`
- Create: `TownOfUs/Modules/RouletteOdds.cs`
- Modify: colours, RPC enum, both locale files

**Interfaces:**
- Produces:
  - `enum RouletteOutcome : byte { Blank, KillTarget, Suicide }`
  - `static class RouletteOdds { float SelfChance(); float TargetChance(int pullNumber); RouletteOutcome Roll(int pullNumber); int KillBullets(int pullNumber); }` — pure functions of options.
  - `RussianRouletteRole.PullsSurvived : int`, `RussianRouletteRole.ReachedGoal : bool`
  - `static void RussianRouletteRole.RpcRecordPull(PlayerControl roulette, byte outcome)` (increments `PullsSurvived` on all clients when not Suicide).
- Consumed by Task 5: `RouletteOdds.Roll`, `RouletteOdds.KillBullets`, a method `void RussianRoulettePullButton.ApplyOutcome(PlayerControl target, RouletteOutcome outcome)`.

- [ ] **Step 1:** Options per spec §5 plus `ShowCylinderAnimation` (bool, default on). Chances stored as percent floats.
- [ ] **Step 2:** `RouletteOdds`:
  ```
  self   = SelfDeathChance / 100
  target = min(pullNumber * TargetKillChanceStep / 100, 1 - self)
  Roll: r = Random.value; r < self → Suicide; r < self + target → KillTarget; else Blank
  KillBullets(k) = clamp(round(target(k) * 6), 1, 5)   // visual only
  ```
  `pullNumber` = `PullsSurvived + 1`.
- [ ] **Step 3:** `RussianRoulettePullButton : TownOfUsRoleButton<RussianRouletteRole, PlayerControl>` (target = closest player like `SheriffShootButton`). `OnClick` (owner): `outcome = RouletteOdds.Roll(...)`; if `ShowCylinderAnimation` → hand to Task 5's animator, else `ApplyOutcome` immediately. `ApplyOutcome`: KillTarget → `PlayerControl.LocalPlayer.RpcCustomMurder(target, MeetingCheck.OutsideMeeting)` (protections handled by the murder pipeline); Suicide → `PlayerControl.LocalPlayer.RpcCustomMurder(PlayerControl.LocalPlayer, MeetingCheck.OutsideMeeting)` (Sheriff misfire pattern, killer = self); Blank → notification "Click…" to owner and a short notification to target via RPC. Then `RpcRecordPull`. If `GunshotAudibleNearby` play an existing gunshot/kill sound for players within light radius.
- [ ] **Step 4:** Win: when `PullsSurvived >= PullsToWin` set `ReachedGoal`. `WinConditionMet()` → `WinEndsGame && ReachedGoal && !Player.HasDied()`. `DidWin(reason)` → `ReachedGoal` (wins with winners even if dead later, when `WinEndsGame` off). No `IContinuesGame`.
- [ ] **Step 5:** `IProgressTally`: `"{PullsSurvived}/{PullsToWin}"` to owner. Vent permission from `CanVent` via role `CanUseVent`. Role class, wiki, colour, locale. Build. Expected: success.
- [ ] **Step 6:** Commit (if approved).

### Task 5: Russian Roulette — cylinder animation

**Files:**
- Create: `TownOfUs/Modules/Components/RouletteCylinderOverlay.cs` (`[RegisterInIl2Cpp]` MonoBehaviour)
- Modify: `TownOfUs/Buttons/Classic/Neutral/NeutralEvil/RussianRoulettePullButton.cs`

**Interfaces:**
- Consumes: `RouletteOdds.KillBullets(int)`, `RouletteOutcome`, `RussianRoulettePullButton.ApplyOutcome`.
- Produces: `static void RouletteCylinderOverlay.Play(int killBullets, RouletteOutcome outcome, Action onFinished)`.

- [ ] **Step 1:** Procedural sprites: generate once and cache a circle `Texture2D` (anti-aliased disc) → `Sprite.Create`. Cylinder = large grey disc; 6 chamber discs at 60° steps on radius r; bullets = smaller discs: red (`kill`), black (`suicide`), none (blank). Parent under `HudManager.Instance.transform`, centred, z in front of HUD, only on the owner client (never networked).
- [ ] **Step 2:** Layout so the landing chamber is decided by the outcome: choose the chamber index for the result (a random red chamber for KillTarget, the black one for Suicide, a random empty one for Blank), fill the others to match `killBullets` red + 1 black. Spin: rotate the cylinder root ≈ 3 full turns + angle so the result chamber stops at 12 o'clock, ease-out over 1.5 s (`Mathf.SmoothStep`/cubic), then hold 0.4 s, then destroy and invoke `onFinished`.
- [ ] **Step 3:** Coroutine checks after every `yield`: overlay alive **and** no meeting started (`MeetingHud.Instance == null`, not exiling). If a meeting started → destroy without invoking `onFinished` (outcome discarded, pull not counted — Review Focus 4).
- [ ] **Step 4:** Pull button: when animation on, `OnClick` calls `Play(KillBullets(pull), outcome, () => ApplyOutcome(capturedTarget, outcome))`; button stays on cooldown until finished (set `Timer` after `onFinished`; disable during animation via `CanUse`).
- [ ] **Step 5:** Build. Expected: success.
- [ ] **Step 6:** Commit (if approved).

### Task 6: Dealer (Neutral Benign)

**Files:**
- Create: `TownOfUs/Roles/Classic/Neutral/NeutralBenign/DealerRole.cs`
- Create: `TownOfUs/Options/Roles/Neutral/DealerOptions.cs`
- Create: `TownOfUs/Events/Neutral/DealerEvents.cs`
- Create: `TownOfUs/Modules/Components/DealerBetPrompt.cs` (target's two-button prompt)
- Modify: colours, RPC enum, both locale files

**Interfaces:**
- Produces:
  - `enum DealerBetKind : byte { Normal, AllIn }`, `enum DealerBetState : byte { Pending, WonDouble, LostVote, WonImmunity, LostLife }`
  - `static class DealerBets { Dictionary<byte, DealerBetState> ByTarget; }` (meeting-scoped, cleared on `StartMeetingEvent` and `EndMeetingEvent`)
  - RPCs: `RpcOfferBet(PlayerControl dealer, PlayerControl target)` (all clients mark Pending), `RpcChooseBet(PlayerControl target, byte kind)` (target → host), `RpcResolveBet(PlayerControl host, byte targetId, byte state)` (host → all).

- [ ] **Step 1:** Options per spec §6.
- [ ] **Step 2:** `DealerRole.Initialize` (owner) creates `MeetingMenu(this, ClickOffer, MeetingAbilityType.Click, <sprite>, null!, IsExempt)`; `OnMeetingStart` → `GenButtons`, `OnVotingComplete` → `HideButtons`, `Deinitialize` → `Dispose` (Doomsayer pattern). `IsExempt`: target is self, dead, jailed, already voted (`voteArea.DidVote`), already Pending/resolved this meeting, previous target when `CanBetOnSamePlayerTwiceInARow` off, or bet limits reached (`BetsPerMeeting`, `TotalBetsPerGame` with 0 = unlimited).
- [ ] **Step 3:** Pending target cannot vote: `BeforeVoteEvent` / `HandleVoteEvent` cancel when voter's state is Pending. Target client shows `DealerBetPrompt` (two buttons: Normal; AllIn only if `AllInOptionEnabled`) with countdown `ChoiceTimeout`; on click or timeout (random kind) → `RpcChooseBet`. Host rolls `Random.value < CoinWinChance/100` and broadcasts `RpcResolveBet`. Results shown to target and Dealer; to everyone (chat line) when `AnnounceBetResults`.
- [ ] **Step 4:** Vote effects in `DealerEvents`:
  - LostVote → target's `GetVoteData().VotesRemaining = 0` (Prosecutor pattern).
  - WonDouble → `ProcessVotesEvent`: for the target's vote add one extra `CustomVote(vote.Voter, vote.Suspect)` and recompute `@event.ExiledPlayer = VotingUtils.GetExiled(votes, out _)` (Knighted pattern). Register with a priority after Knighted so the exiled result includes both.
  - WonImmunity → `ProcessVotesEvent` (same priority as Oracle, 30): if `ExiledPlayer` is the target → `ExiledPlayer = null`.
  - LostLife → host calls `target.RpcMeetingMurder(target, MeetingAnimation.<the one used for failed guesses>, causeOfDeath: "DealerBet")` (suicide, killer = target); add `DiedToDealerBet` locale key.
- [ ] **Step 5:** `PlayerLeaveEvent` / death / jail of a Pending target → remove from `DealerBets` and close prompt (Review Focus 2).
- [ ] **Step 6:** Win: `DidWin(reason) => !Player.HasDied()`; `WinConditionMet()` mirrors `SurvivorRole.WinConditionMet` but counts `DealerRole` (never ends the game on its own in normal play). Role class (Neutral Benign), wiki, colour, locale. Build. Expected: success.
- [ ] **Step 7:** Commit (if approved).

### Task 7: Decoy (Impostor Support)

**Files:**
- Create: `TownOfUs/Roles/Classic/Impostor/ImpostorSupport/DecoyRole.cs`
- Create: `TownOfUs/Options/Roles/Impostor/DecoyOptions.cs`
- Create: `TownOfUs/Buttons/Classic/Impostor/ImpostorSupport/DecoySampleButton.cs`, `DecoyPlantButton.cs`
- Create: `TownOfUs/Events/Impostor/DecoyEvents.cs`
- Create: `TownOfUs/Modules/Components/FakeBodyMarker.cs` (`[RegisterInIl2Cpp]` empty marker MonoBehaviour)
- Create: `TownOfUs/Utilities/DeadBodyUtils.cs`
- Modify: every call site found in Step 3; colours, RPC enum, both locale files

**Interfaces:**
- Produces: `static bool DeadBodyUtils.IsFake(DeadBody body)` (`body.GetComponent<FakeBodyMarker>() != null`); `static IEnumerable<DeadBody> DeadBodyUtils.RealBodies()`; `static void DecoyRole.RpcPlantDecoy(PlayerControl decoy, byte appearanceOf, Vector2 position)`; `static void DecoyRole.RpcRemoveDecoy(PlayerControl decoy)`.

- [ ] **Step 1:** Options per spec §2. `DecoySampleButton : TownOfUsRoleButton<DecoyRole, PlayerControl>` (Morphling Sample pattern, stores `SampledId : byte?`). `DecoyPlantButton : TownOfUsRoleButton<DecoyRole>` usable when sampled, no active decoy, uses left (`DecoysPerGame`).
- [ ] **Step 2:** `RpcPlantDecoy` (all clients): instantiate `GameManager.Instance.deadBodyPrefab[0]` (see `RottingModifier` for prefab use), set `ParentId = appearanceOf`, position, colours via `body.bodyRenderers` + `PlayerMaterial.SetColors(player.Data.DefaultOutfit.ColorId, …)`, add `FakeBodyMarker`. Impostors (when `ImpostorsSeeDecoyAsFake`) see it tinted/outlined. Lifetime coroutine when `DecoyLifetime > 0`.
- [ ] **Step 3:** Audit: grep `FindObjectsOfType<DeadBody>`, `GetBodyById`, `DeadBody` iterations in `TownOfUs/` and switch each "is this player dead / interact with body" use to `DeadBodyUtils.RealBodies()` or an `IsFake` guard. At minimum: Glitch Mimic, Mirrorcaster, Medium, Altruist, Undertaker, Janitor, Scavenger, Chef, Forensic, freeplay buttons, Photographer (Task 3). List every changed file in the task report.
- [ ] **Step 4:** Reporting: `ReportBodyEvent` with a fake body: if impostor reporter and `DecoyCanBeReportedByImpostors` off → cancel. Otherwise allow the meeting with `target = appearanceOf`'s `NetworkedPlayerInfo`; verify vanilla accepts an alive target. If it does not, cancel the event and start the meeting manually (`PlayerControl.RpcStartMeeting(targetInfo)` from the host/reporter path). No message reveals the body is fake.
- [ ] **Step 5:** Removal: `StartMeetingEvent` → `RpcRemoveDecoy` for all; `PlayerDeathEvent` where victim id == a fake's `ParentId` → remove that fake immediately.
- [ ] **Step 6:** Role class, wiki, colour, locale. Build. Expected: success.
- [ ] **Step 7:** Commit (if approved).

### Task 8: Final verification

**Files:** none created; fixes go into the owning task's files.

- [ ] **Step 1:** Full build: `dotnet build TownOfUs/TownOfUsMira.csproj -c Debug` → success, `grep` the output for each new file name → no warnings.
- [ ] **Step 2:** Copy `TownOfUs/bin/Debug/TownOfUsMira.dll` (and `MiraAPI.dll` if changed) to the user's `Among Us/BepInEx/plugins` — **ask the user for the path and confirm before copying**.
- [ ] **Step 3:** Freeplay checklist (user runs, or Claude drives via screenshots if granted): for each role assigned via the freeplay role button — button appears, cooldown and uses match options, wiki/role tab text present in en and pl, ability works on dummies, meeting report / effects appear, `BepInEx/LogOutput.log` has no exceptions mentioning the role.
- [ ] **Step 4:** Multiplayer checklist (2+ clients): Dealer prompt on target, double/lost vote counted correctly on all clients, immunity and death; Decoy body visible to others and reportable, meeting starts with alive "victim"; Anarchist counter equal on all clients and game ends at threshold; Roulette kill/suicide visible to all, cylinder only on Roulette's screen, game ends at 6 pulls; Corruptor task reset visible in the task bar.
- [ ] **Step 5:** Record results in the PR/commit description; anything failing goes back to its task.
