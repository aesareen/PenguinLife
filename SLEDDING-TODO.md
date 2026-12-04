# Sledding checklist

Updated December 3, 2026. Target: Rico races three opponents with distinct behavior on a shared downhill course. Final build verification is still open.
Workflow: user implements; Codex explains, inspects, and helps troubleshoot unless asked to make changes.

## Working foundation

- [x] Separate sledding scene and minigame folder.
- [x] Four-lane diagonal player movement.
- [x] Separate Player root and Visual child.
- [x] Velocity/gravity-based jump implementation and jump sprite switching.
- [x] Obstacle contact, Healthy/Hurt/Kaput states, and fish healing implementation.
- [x] Jumpable rocks and non-jumpable glaciers configured.
- [x] Rock, Fish, and Glacier prefabs.
- [x] Weighted item selection and lane spawning implementation.
- [x] Snow ground artwork imported and visually approved by user.

## November 6 gameplay demo: implementation and verification

- [x] Position diagonal track-edge guides around the four lanes (saved scene inspected November 4).
- [x] Replace the straight blue guide rectangles with shaded, rounded snowbank artwork; verify in Game view.
  - Both banks use snowbank-edge-generated-v1, white tint, unlit material, and tiled rendering. User approved appearance, shadows, and repeat joins November 4. Left X -2.25; right X 3.54; selected scale (2, 3, 1), rotation Z 31 degrees.
- [x] Add scrolling snow ground tied to player distance (user reports working; code and component setup inspected November 4).
- [x] Replace placeholder rock, glacier, and fish squares with consistent artwork.
  - Fish artwork installed on a Visual child; prefab inspected November 4. Updated consumption logic is present in CollisionDetector: Healthy/Hurt collect and remove fish; only Hurt heals. Runtime confirmation and fish sorting order still pending.
  - Rock artwork installed on a Visual child and visually approved November 4. Visual scale (2, 2, 2); root remains (0.5, 0.5, 1), preserving collider size.
  - Glacier artwork installed and user approved appearance November 4. Visual scale (4, 4, 1), local position (0, 0.6, 0); active root scale (0.5, 0.5, 1), trigger collider size (1, 1), CanJumpOver false.
- [ ] Finish pickup/footprint checks: fish sorting behind Rico and consumption when Healthy/Hurt; align enlarged obstacle artwork with its hit area and lane occupancy.
- [x] Implement overfed Rico: Healthy fish adds 10% visual width and 5% speed penalty per fish, capped at 3; Hurt fish heals normally; damage clears fullness. SleddingAppetite attached to Player and scene saved. Editor logic checks passed for width, speed, cap, damage reset, and healing.
- [ ] Play-test the overfed effect through actual fish contacts, including jumping and fish consumption at the cap.
- [x] Implement higher sprite sorting order during jumps and restore it on landing/end (code inspected November 4; user reports fix looks good).
- [ ] Optional demo polish: slide/jump animation playback synchronized with existing jump physics (static sprite switching already works).
- [x] Add damage flash and persistent Healthy/Hurt/Kaput tints (gray is current wipeout appearance).
  - Persistent Healthy/Hurt/Kaput tints and 0.2-second damage flash implemented and reported working. Damage event, subscription/unsubscription, timer, and Visual reference verified November 4. Gray tint is the current Kaput feedback; optional distinct wipeout animation remains. Inspection occurred during Play mode; stop before editing UI.
- [x] Add visible health and race progress (all five HUD references verified November 5; runtime checks remain below).
  - HUD component is present on RaceHUD. Nunito source fonts imported; user worked on font styling and HUD placement. Confirm crispness in a larger Game view/exported build.
- [x] Implement snowbank scrolling along each bank's local length using player distance and scaled repeat height; both bank components and code verified November 5. User reports working; wrap/coverage checks remain part of final pass.
- [x] Implement finish/wipeout panel and restart action. November 5: all five SleddingResults references assigned on active RaceHUD; panel/title/details/button positions and text alignment verified. Button reload implementation present; manual restart and both ending tests remain in final runtime pass.
- [ ] Full runtime pass: texture wrapping, jump clearance/drawing, finish, wipeout, Hurt speed penalty, fish recovery/consumption, scrolling and controls stopping at the end.
- [ ] Test an exported build, controls, Console errors, and integration with teammates' project.
  - November 5: SleddingRace is enabled in EditorBuildSettings and SampleScene disabled. No missing scene scripts found; compilation finished. Inspection during Play mode showed result panel visible. Still test restart, both endings, and an exported build; do not infer edit-mode persistence from Play mode's clean scene flag.

## Final race handoff

- [x] **Shared hazards.** All four racers encounter the same course items at their own progress. The generator uses configurable obstacle weights, lane spans, and row spacing.
- [x] **One visible opponent.** TestBot renders relative to Rico, advances independently, changes lanes to dodge, and uses the shared jump action without keyboard input. The user confirmed the fixed-course movement and dodge tests. Jump-or-dodge decisions and damage wiring are in place.

### Order of remaining work

1. [x] **Fish on the shared course.** A controlled Play mode check confirmed a Healthy Rico gains one fullness stack, a Hurt TestBot heals without gaining fullness, and the fish deactivates in both cases. `CourseGenerator` now places occasional fish between obstacle rows, outside the bot hazard list, and disables their legacy scroller and collider. The saved AI scene references the Fish prefab asset with Fish Chance at 0.17. The hand-placed `FixedFish` is inactive. Include generated pickup collection in the final race play test.
2. [x] **Clean starts and four racers.** Verified in Edit mode that Bot1, Bot2, and Bot3 start in Lane0, Lane2, and Lane3 respectively, with Rico in Lane1. RaceManager and CourseGenerator list all four racers, and CourseGenerator lists all three bots. Rigidbody 2D simulation is off on all four racers in the AI scene. User confirmed the jitter is gone.
3. [x] **Downhill acceleration.** All four racers in the AI scene have starting speed 4.2, acceleration 0.21, and a cap of 7.4. A controlled Play mode check reached the cap, dropped to 6.512 when Hurt, returned to 7.4 after healing, and dropped to 7.03 after one extra fish. Finish time and zero speed after finishing also checked. Late race jump clearance and bot timing remain part of tuning. The ice boost should build on this speed calculation.
4. [ ] **Expanded course and balance pass.** The planned item types are implemented and wired. Verify the combined course in Play mode before tuning its length and bot behavior.
   - [x] Generate jumpable logs through the weighted `Obstacle Entries` list. A Play mode check confirmed that logs covered two adjacent lanes and all three bots received the same hazard list.
   - [x] Add the non-jumpable, two-lane puddle. `EndsRaceOnHit` sends a racer directly to Kaput; the user observed a wipeout in the generated race. Saved weights and spans verified in Unity: Rock 27/1, Glacier 9/1, Log 4/2, Puddle 1/2.
   - [x] Add the one-lane ice boost. Each racer gets 20% extra speed for 1.5 seconds, and the patch stays available for other racers. The saved AI scene references the Ice prefab with Ice Chance 0.08. Fish rolls first; ice gets its chance when fish was not selected.
   - [x] Place all hazards before placing pickups. Only one pickup can spawn per gap. Ice is restricted to the two middle markers, Lane1 and Lane2. Both pickups require 1.25 units of clearance from same-lane hazards, and ice requires 3.5 clear units ahead before a same-lane wipeout hazard.
   - [ ] Verify the final pickup placement change in Play mode. Temporarily set Ice Chance to 1, confirm ice appears only in the middle lanes, check sprite spacing around puddles, and confirm Rico and a bot can each get a boost from the same patch. Restore Ice Chance to 0.08 afterward.
   - [ ] Run several generated races at the preferred 125-unit length. Check that consecutive hazards leave a reachable route at top speed, that log jump timing feels fair, and that the visuals line up with the center-distance contact checks. Adjust spacing or footprints if needed.
5. [ ] **Three distinct bots and placement.** Reuse the same FSM. Deal one cautious, balanced, and daredevil profile in random order at the start of each race. Keep each assignment for the race. Tune after acceleration and hazards are in place. If the bots still dodge too reliably, sample a reaction delay once per obstacle. Show Rico's placement from `FinishOrder` and verify wins, losses, wipeouts, and restart.
   - [x] Random profile assignment is implemented in `CourseGenerator.Start` and reported working. Profile tuning stays open.
   - [x] Pick a target race length. User play-tested and prefers 125 units. The scene file still showed 100 when checked, so persist 125 on RaceManager in Edit mode.
   - [ ] Tune bot distinctions after testing the expanded obstacle mix at 125 units.
   - [ ] Give each bot a short, fixed name with a small colored nameplate above its sled. Put the nameplate under the racer root alongside the jumping Visual child. Accessories are later polish.
   - [ ] Add fish seeking as a personality setting once pickups are generated. Hurt bots value healing, while healthy bots generally avoid the fullness penalty. Use one `fishInterest` setting per bot to vary whether it takes a safe detour. Only consider active, reachable fish in an adjacent lane, and give hazard decisions priority. Decide once per candidate and drop the target if another racer consumes it. Test cautious, balanced, and daredevil settings on the same layout with healthy and hurt racers.
6. [ ] **Optional jockeying for position.** Prototype after racer overlap is stable, downhill speeds are tuned, and multi-lane hazards work. If a grounded racer catches another grounded racer from behind in the same lane and their current downhill speed difference exceeds a tunable threshold, move the slower racer one lane over using the existing lane movement. Use course distance and sideways position to detect contact. Apply the same rule to Rico and the bots. Only allow a shove into an adjacent lane with space and no imminent hazard. Skip it if neither side is safe. Show a brief bump cue and add a short cooldown so sustained overlap cannot cause repeated shoves. A bump deals no direct damage in the first pass. Test slow overtakes, a fast catch, both track edges, occupied lanes, and nearby water before keeping the mechanic.
7. [ ] **Team integration and export.** Connect coin rewards and return to the hub once the team interface is known. Confirm the final scene is enabled in the build profile, then play the exported build through both endings and restart. Verify the hub flow and that restarting cannot grant the same reward twice.

### Where to resume

- Work in `Assets/Scenes/SledingAITest.unity` (current filename). The original `Assets/Minigames/Sledding/Scenes/SleddingRace.unity` is the demo baseline. The saved build settings currently enable the demo scene only, so the AI test scene needs to be included to test its existing scene-reload button.
- `CourseGenerator` picks one weighted obstacle per row in `Start` and chooses a starting lane where its span fits. In a second pass it puts fish or ice between rows when there is room. Each spawned item gets a `CourseObstacle`, and all bots get the same hazard array. The disabled hand-placed course items are useful for deterministic tests. The legacy `TrackSpawner` is used by the demo.
- `CourseObstacle` draws relative to Rico's distance and checks each registered racer's own distance and sideways position. Checks currently happen once at the object's center distance. Finish order already exists on `SleddingRaceManager`; the results panel currently displays time or wipeout.
- `BotCoursePosition` controls the bot's sideways movement and draws it relative to Rico. `BotObstacleAvoidance` handles the nearest hazard, checks adjacent lanes, and rolls jump preference once per obstacle. `SleddingJump` uses the same jump physics for both inputs. `RacerProgress` advances each racer's distance and owns the speed and result.
- **Next practical step:** build one reusable bot nameplate, give the three bots distinct names and colors, and use those visual identifiers when tuning their behavior at 125 units. The middle-lane ice check and full-course play test remain open. Then add placement and finish integration with the team hub and build.

Remaining scope: course and bot balance, placement and racer identification, race-ending and restart checks, then hub/reward integration and export. Pickup seeking and jockeying can be evaluated after the race feels balanced. Accessories are later polish. Team integration depends on the hub and reward interfaces.

## Scope notes

- November 6 is a gameplay-mechanics demo; the full game is planned for roughly a month later.
- The November 5 Play mode check verified the finish panel at 60 units with a time of 20.82 seconds. Restart, wipeout, and exported-build verification are still unchecked in the recorded checklist.
- Source scripts existing is not proof of runtime behavior. Unverified integration stays unchecked.
- Test-scene obstacle encounters currently check clearance once at the obstacle's center distance. Keep the original demo as a comparison while validating the generated race.
- The generated snow has been approved in the current scene; seamless scrolling is still to be tested.
- SnowSurface uses the generated texture, unit scale, sorting order -20, and SnowScroller. It expands to six repeats per axis at runtime; each repeat is 12.54 x 12.54 world units. Snowbanks use finished artwork at sorting order -10. Both scrollers use FindAnyObjectByType. Latest scene inspection November 4: saved, compilation finished, jump Visual and sprite references assigned, resting sorting order 0. Runtime edge cases remain listed above.
