# Loop progress (build → test → screenshot → fix)

Goal: match the reference video's gameplay and look (in mechanics and style, not a 1:1 copy).

## Iteration 1 (2026-11-12)

**Done and verified in the editor with screenshots**

- **Map materials:** all map materials now use the Roblox-style stud normal map (`T_Brick_Normal`), with triplanar normals in `RippedLit.hlsl`.
- **Environment props:** the hand-made blocky props are gone. Props now come from the ripped games:
  - Steal-Escape: trees, grass, mountains.
  - Steal-Eggs: cactus, rocks, bones, dry plants, coral, crystal.
  - Ride-Dinos: bush, dead tree.
- **Mountains:** they now stand on the outermost terrace instead of floating. The snow biome uses dead trees instead of piles of rocks.
- **Pens:** the pen floors are sandy lego instead of dark dirt.
- **Dive:** the dive now locks onto the ringed pet, times its arrival, and lands reliably.
  - Tested: fly → dive → mount a Wild Chicken → stamina refilled to 97% → capture started.
- **Flying:** flight lasts longer (`flySecondsFactor` 1.5) and is slower, so the herd stays ahead.
- **Seating:** the rider now sits on the back:
  - The saddle comes from baked mesh slices. This fixed the wrong skinned bounds.
  - A procedural straddle pose was added.
- **Rocking machines:** the pets now show up and sit on the spring at floor level. The rider sits on them.
- **UI fixes:**
  - The DIVE button no longer disappears off-screen.
  - The tutorial banner no longer overlaps the "Home" label or the distance pill.
  - The search box in the Pets panel is wider.
  - The empty "RUN OVER" popup is smaller.
  - The "Starter Starter Dodo" label is fixed.

**Next checks**

- Compare against the video:
  - Herd density and size along the track.
  - How the camera looks during flight.
  - The look of the gates between zones.
- The T-Rex on the rocking machine still looks reared up (its idle pose). Consider another pet.
- Biomes for the later zones: coral is sparse because `Coral_1` is a flat mesh.
- Play a full run through zone 2+ and check the costs on Jurassic Airlines.

## Iteration 2 (2026-11-12)

**Done and verified with screenshots**

- **Map built in Blender:** `Tools/Blender/build_canyon.py` exports 65 FBX sections of 100 m each to `Assets/_Game/Art/Canyon`.
  - The centreline is the same as `TrackCurve.cs`: two sine waves, so the canyon bends strongly.
  - The cliffs are curved, with 3 terraces, rounded grass lips (bevel) and noise sculpting.
  - The canyon mouth is closed with a cliff wall facing the home plaza.
  - Rebuild: run `build(0, 65)` in Blender, then **Rebuild Game Scene** in Unity.
- **Checker and colours:**
  - World-space two-tone checker in the lego shader: `_X` is the cell size, `_Y` how much darker the alternate cells are.
  - Ground uses 4 m cells, cliffs 3 m cells.
  - Colours are bright lime ground, light grey cliffs and saturated green lips, with pale haze and balanced exposure, matching the reference screenshots.
- **Riding pose:** the Ride-a-Dino `Sitting_Player` pose is used for riding and for the rocking machines. Its bone hashes were resolved with `Tools/RipImport/resolve_anim_paths.py`.
- **Machines:** each house now has its own.
  - The player has one tiered machine; the next tiers are bought at the Machine board.
  - Each of the 4 NPC houses has its own machine.
- **NPCs:**
  - 8 home NPCs walk around, ride their house's machine and go out on runs.
  - About 5 NPC riders stay near the player during a run, leaping between pets, and avoid the player.
- **Lasso rope:** the rope flies from the hand to the target's neck during a dive and stays taut while taming.

**Next checks**

- Palettes for the later zones: snow and desert are fine; check the zone 5–13 colours against the video.
- The skybox is more saturated than the reference's hazy sky.
- The lasso loop is barely visible; consider a thicker rope or a loop around the neck.
- The NPC avoidance was not yet re-tested in play.

## Iteration 3 (2026-11-12)

**Done and verified with screenshots**

- **Dull, dark colours:** the cause was the project's default URP volume (Neutral tonemapping, vignette, bloom).
  - The builder now adds `__GameVolume` with tonemapping off, no vignette, no bloom, saturation +6 and exposure +0.1.
  - Fog now starts at 70 m, so nearby ground stays saturated.
  - The game camera now shows the bright lime look of the reference.
- **Sky:** new `RideADino/SkyGradient` shader: milky horizon, light blue zenith, soft procedural clouds.
- **All 13 zones have their own map:**
  - `Tools/Blender/zone_styles.json` sets each zone's shape (tier heights, terrace depth, cliff lean, noise, lip thickness).
  - The shape blends over the first 60 m of each zone, so there are no seams. Blender and Unity both read this file.
  - Each zone has its own palette and sky/fog colours. `ZoneAtmosphere` fades between them at runtime.
- **Lasso:** the rope is thicker and the loop is bigger.

**Next checks**

- Re-test NPC avoidance in play.
- Props per zone: the snow zone shows brown dead trees, which may read as cacti.
- The gate walls are visible far ahead in every zone (pink); consider a more subtle look.

## Iteration 4 (2026-11-12)

**Done and verified**

- **Prop density:** much higher in every zone.
  - 4–8 biome props per 20 m of floor, 10 grass tufts and 6 pebbles.
  - Props on every terrace and a row on the top plateau.
- **Snow zone:** uses ice crystals instead of brown dead trees. `DreadTree` was removed because it read as a cactus.
- **Zone gates:** now a faint cyan force field, 9 m tall and turned square to the bend. Before they were a pink wall.
- **NPC riders:** keep more than 20 m from the player during a run, measured in play. They no longer ride through the player.
- **Failed taming:** if stamina runs out while taming, the pet bucks the player off, charges and stomps them flat (camera shake, roar, dust), then runs away.
  - After that the normal revive or end-run popup appears.
  - Verified frame by frame in play.

**Next checks**

- More asset variety per zone. The Break-An-Egg nature pack (palms, flowers, mushrooms) still needs its materials resolved.
- The camera faces backwards after the stomp; snap it behind the player on revive.

## Iteration 5 (2026-11-12)

**Done and verified**

- **Map variety, built in Blender** (`zone_styles.json` "sections"). Each 100 m section is one of:
  - **C:** cliffs on both sides.
  - **L / R:** a sheer abyss on that side, with a green curb at the edge.
  - **O:** an open plateau with abyss on both sides.
- Each zone has its own sequence of section kinds.
- Where a cliff side meets an abyss section, the cliff end is capped.
- Abyss sides get floating lego islands with grass tops.
- Big lego blocks, some stacked, are half-buried along the floor edges and sit on terraces.
- The floor now rolls gently (`bumps` per zone).
  - The canyon FBX sections have MeshColliders, so pets and riders follow the real ground.
  - Props are snapped to the ground, and no terrace props or mountains are placed over an abyss.
- **Carry and place:**
  - Inventory hotbar at home with 7 slots of secured catches; tap a slot to hold that pet.
  - The pet is carried in the arms, with the arms posed forward using the Ride-a-Dino arm bones.
  - At the pen, "Place" puts the held pet in (Active if there is room, otherwise Stored) and the next pet is picked up automatically. "Deposit all" is still available.
  - Verified in play: Big Bird held, then placed; it appears in the pen, income went to +$12/s, and Chicken became the held pet.

**Notes / next**

- Ripped Carry2 clip does not pose this rig; procedural arms used instead.
- Next: per-zone landmark pieces (bunting flags across the track as in the reference, mesas in the desert).

## Iteration 6 (2026-11-12) — partial, usage limit reached

**Video analysed** (frames extracted from the local MP4 to `Temp/video/`). Findings:

- Track props are sparse and on theme: grass blades, small pebbles, pink flower patches, beige stepped block towers, an occasional tree.
- The caught pet is carried OVER THE HEAD with both arms raised on the way to the pen.

**Done (compiled and rebuilt, not yet screenshot-checked)**

- Per-zone curated prop sets. New prop kinds: `blockstack` (stepped lego towers) and `flowerpatch`.
- Lower density. Floor props hug the canyon edges and the centre lane stays open.
- Carried pet is held overhead with both arms raised (`PetCarry.RaiseArm`).
- Distant landmarks per zone in Blender: mesa, spire, volcano, floating isles.
- Bunting flags across the track every ~140 m.

**To do next**

- Screenshot and compare: `Temp/DevShots/x_curated.png`, the overhead carry, and the landmarks per zone.
- World-space taming donut (the green progress ring next to the pet in the video) and the "Not enough stamina" red ring.

## Iteration 7 (2026-11-12)

**Detailed video analysis.** Tools used:

- OpenCV scene-change keyframes (224 frames) and 1 fps frames around every run.
- faster-whisper narration transcript.

Findings are in `Docs/VideoAnalysis.md`, and the transcript is in `Docs/VideoTranscript_KC5iiD8iHYc.txt`. All extracted frames were deleted afterwards.

**Gameplay aligned with the video (compiled and play-tested)**

- **On foot:** a run starts on foot when no ride pet is picked, as in the video (no free starter pet).
  - Jump onto a wild dino from the ground. Revive also puts you back on foot.
- **Lasso:** it is always swung over the head during a run, and thrown at the target when you dive.
- **Taming ring:** a clean green radial ring next to the pet while taming. It shows red with "Not enough stamina" when you aim at, or ride past, a pet that is too strong.
- **Run HUD restyled like the original:**
  - Green outlined "N SECURED" text on the left.
  - A small dark distance pill.
  - A dark translucent objective strip.
  - A "◀ Steer left/right ▶" hint.
  - A slim stamina bar.
  - The big capture bar and the mount-name text are removed.
- **Map props:**
  - Zone-appropriate ground cover: grass in green zones, dry shrubs in the desert, none on ash or snow.
  - Curated per-zone prop sets.

**Next**

- Guide marker "!" with the distance above the next target, as in the video's first catch.
- "IT'S YOURS!" banner with the pet icon on a successful catch.
- "Press E to ride" on pen pets to set the run mount.

## Iteration 8 (2026-11-12)

**Colour check against the video (pixel samples)**

| Element | Video (RGB) | Game, before | Game, after |
|---|---|---|---|
| Floor | 159,220,76 | 165,225,83 | unchanged; already matched |
| Sky | 117,206,217 (vivid cyan) | 215,234,249 (near white) | zenith 0.36,0.76,0.86 |
| Grass lips | 48,149,41 (deep green) | — | deepened to 0.16,0.58,0.10 |

- Fog now starts at 110 m (was 70 m) and ends at 460 m.
- Saturation is +12 and contrast +8.

**Gameplay / UI**

- **Pen pets are rideable:** walk up to a pet and press "Ride" (E) to make it the mount for the next run. This adds `PenPetRide`.
- **"IT'S YOURS!":** a small tilted green card top-left with the pet icon, like the video.
- **Guide marker:** a yellow "!" with the distance above the nearest tameable pet ahead.
  - It is created under the TameRing canvas and was active in play, but it was not clearly visible in the screenshot.
  - Verify its position next iteration.

## Iteration 9 (2026-11-12)

**Jump mechanic now matches the video** (it replaces the earlier hover-flight)

- JUMP gives a short ballistic arc; you do not hover.
- While falling, if a pet you can ride is within 11 m, you automatically leap onto it, with no second press needed.
- Pressing JUMP again in the air (the down arrow) slams straight down onto the ringed pet. Landing a slam shows "SLAM!".
- If there is no pet to land on, you hit the ground and the run ends ("YOU FELL!"). Results appear, then you go home with your catches.
- Stamina no longer drains in the air; it only drains while riding or taming.
- Verified in play: an auto-leap onto a Wild Chicken, and the fall → results → home flow.

**Camera:** zoom with the mouse wheel or a two-finger pinch, between ×0.45 and ×2.2 of the base distance.

**UI fixes:** the duplicate "SECURED" line and the "FLYING" stamina label are removed.

**Also this session**

- Rules checked against web guides (`Docs/VideoAnalysis.md`). Fixed:
  - Players start with 20 stamina and no aura.
  - Stamina must be greater than Required.
  - Machine tiers 2/5/12/30 per second.
  - 11 auras.
  - A failed fuse consumes all 3 dinos.
- The home HUD now restores itself after any return home.

## Iteration 10 (2026-11-12)

- **START ZONE text no longer draws over the player.** It now uses a depth-tested `RideADino/WorldText` shader; the built-in font material always renders on top.
- **Stamina icon is a lightning bolt.** `Art/UI/icon_stamina_bolt.png` is drawn procedurally because the rip has no usable bolt icon.
- **Home HUD restyled like the video:**
  - Bottom left: stamina and cash pills, each with a green "+" (the stamina "+" opens Auras; the cash "+" gives x2 cash).
  - Top left: a GOAL panel with the next goal and a progress bar (for example, Dino Machine $X/$300).
  - Left: red Shop and blue Index buttons.
  - Right: a paw button that opens Pets.
  - A small settings gear.
  - Small hotbar slots at the bottom centre.
  - The big nav bar, the level/XP box and the purple zone banner are removed.
  - The pills and hotbar stay visible during runs, and the joystick moved up so it no longer covers them.
- **Wild pets roam the canyon before you start a run.** The idle herd is seeded at load and after each run, and run start only tops it up.
- **Shorter view:** fog now runs from 35 m to 175 m, and the camera far clip is 200 m.
- **All leftover treadmills are removed** from the ripped map (anything named "*treadmill*").
- **Saddle finding:**
  - The seat sits at the body centroid (lower 80% of the vertices).
  - The back surface is the first height band that is wide in both horizontal directions, which skips fins, spikes and ears.
  - Checked on 8 species. Riders now sit on the back; the Dodo still sits slightly high.

## Iteration 11 (2026-11-12)

- **Home to start zone is now half the distance.**
  - The START ZONE pad moved from z=56 to z=28, and the canyon now starts at z=36 (MapGenerator, TrackCurve, build_canyon.py).
  - The home spawn moved from z=30 to z=12, and the shop stalls were pulled back 10 m off the new pad.
  - The Blender canyon was re-exported (65 sections).
- **Verified in play:** standing just outside the pen, the start line is 24 m away. Crossing it starts the run on foot, and 10 wild pets are already roaming.
- **Note:** Unity's MCP connection dropped after a hang. Unity was driven directly over HTTP (`localhost:29281/p/c1141467`) until the session reconnects.

## Iteration 12 (2026-11-12) – Gap list (no multiplayer)

- **Eras:** the 13 Steal-Escape zones are replaced by the 10 original eras (Bloxodes): Plains → Cosmic. The flyer names and costs are in the zone descriptions. The canyon was re-exported from Blender (50 sections) and the track now ends at z=5036.
- **Sizes:** HUGE ×5 and COLOSSAL ×10 added. **Mutations:** Silver ×1.25 and Rainbow ×2.25 added, with Spectral as a placeholder. Stacking is additive (games.gg), and Fuse now goes up to Colossal.
- **Luck and Shop:** Luck Boost (×2 mutation chance, Fuse 75%) and a new SHOP panel (Luck, 2X Money, Cash Pack, Aura link).
- **Timers:** bottom-right Meteor Shower and herd-reset countdowns. The countdown now refreshes every frame.
- **Machines:** renamed to the models that exist (Triceratops, Ankylosaurus), so no name now points at the wrong species.
- **Era looks:** Abyss Ocean is now teal, Extinction is ash, and Giant Forest trees are ×2.6.
- **Report:** `Docs/GapReport_NoMultiplayer.md`.

## Iteration 13 (2026-11-12) – Ride flow, lego UI, NPC pens

- **Ride pet:** your best pet (highest Required, then income) is the default mount. Crossing START rides it.
  - Pull the stick back to ride back. Crossing START backwards quietly ends the run: the pet is put away and you walk.
- **Home ride:** the big first hotbar slot (or Q on a keyboard) rides your best pet around the ranch.
- **Lasso:** the rope now always ends on the loop (the knot is a loop point), with round joints.
- **Lego UI:** uses existing sprites from the Break-An-Egg pack (`Resources/UI/Lego`).
  - Pills are at the top-left and the timers at the top-right.
  - The hotbar uses rarity card frames.
  - The paw button opens a pets side panel (Active/Stored, Equip/Unequip, Equip Best).
  - The Dino Index is split per era: era card, pets grid, progress bar, completion reward, and a detail pane with variants and a Claim button.
- **NPC pens:** each is full of 8–10 strong pets (higher eras, Big–Colossal, some mutations).
- **Machines:** riding machines stand outside the pen doors.
- **Sizes:** pets are bigger. The base length is 4.6 m plus rarity and era. The size scales are Big 1.4, Giant 2, Huge 2.8, Colossal 4. Pen pets show at full size, capped at 11–12 m.

## Iteration 14 (2026-11-13) – Ride a Monster: Catch & Tame

- **Renamed:** the game is now "Ride a Monster: Catch & Tame" (productName and UI text: Monster Index, Monster Machine, ...).
- **Monster roster:** farm/real animals are removed. There are 71 animated monsters:
  - 10 eras of 5–8 monsters each, weakest first. Most eras end with a biome boss (`Monster_*`) from Steal-Eggs-Monster-Escape.
  - 8 event monsters.
- **Imported from Steal-Eggs-Monster-Escape** with `collect_deps.py` into `Ripped/StealEggs`: 8 biome bosses, Kitsune, Centaur, Sand Spider, Royal Sphinx, Bladehide, Titan Temple creatures, Pegasus, Kraken, El Maja, Nightflame, Arch Angel, and others.
  - Monsters with no ripped icon get a rendered portrait from `MonsterIconRenderer`.
  - Dropped: Lake (a swan), Forest (a pigeon), TitanTemple (invisible model) and Angel (a duplicate of Arch Angel).
- **Animation:** `PetAnim.SetMoving` drives all three rig types: the "Run" bool (Steal-Escape), the "IsMoving" bool (Steal-Eggs), and the Walk/Idle states of the bosses.
  - Pens used `CrossFade("Run")` while the Run bool stayed false, so the animator snapped straight back to Idle. That is fixed.
- **Seats come from the rig:**
  - Bipeds sit on the shoulders behind the neck, or on top of the head when the head swallows the shoulders.
  - Quadrupeds sit on the back above the mid-spine, capped so manes, wings and spikes can't lift the rider.
  - La Vacca is ridden on top of its planet.
- **Zones:** every zone can be ridden into, up to the end of the track. Gates are off; Jurassic Airlines only picks the start zone.
- **Track:** 28 monsters, spawned up to 140 m ahead, always from the zone they spawn in. Spawn weight falls with rank; bosses are rare (0.35).
- **UI:** the canvas reference is now 1600x900 (everything about 1.2x bigger); tall panels are scaled to fit.
- **Note:** the Unity editor crashed once during batch screenshots and was relaunched.

## Iteration 15 (2026-11-13) – Free movement, home layout, original-style panels, aura VFX

- **Free movement:** riding and running on foot follow the stick, camera-relative. The mount moves along the input, so it no longer drifts; it stops when the stick is released. The camera no longer auto-rotates.
- **Jumps:** they fly along your heading, with about 2 s of float after the apex. Measured air time is ~3.1 s, up from ~1.3 s.
- **START ZONE:** the run starts only after crossing the far edge of the pad (`startLineZ` = pad + 7).
- **Home layout like the original:**
  - Pens sit on both sides of a central chevron path to the START ZONE, doors facing the path; your pen is front-left.
  - Monster machines stand outside the doors. The Fuse Machine is in the middle, Sell on the left, Jurassic Airlines on the right by the START ZONE.
  - The aura display (SKIN) was removed from the map; auras are only sold in the Auras panel.
- **Blender home bowl** (`Tools/Blender/build_home.py` → `Art/Canyon/Home_Bowl.fbx`): terraced height field with wavy tier edges, bumpy green tops, white cliffs, boulders and lego blocks around the plaza and the START ZONE.
- **Panels rebuilt like the original's:**
  - Auras: horizontal cards.
  - Sell Monsters (new `PanelId.Sell`): Sort Value/Rarity, Select All, Total Value, Sell (n); `GameManager.SellMany`.
  - Jurassic Airlines: Captain Pip stamina gate plus flight rows.
  - Fuse Machine: 3 slots → result, plus a picker with an "include pen" toggle.
  - HUD: big Shop/Index buttons with "!" badges. Pills top-left and timers top-right, as the user asked.
- **Seats:** the final mesh-collider ray check (`PetAgent.LiftOutOfBody`) lifts riders out of humps and big heads.
- **Aura VFX:** layered flames, a foot ring and sparkles in the aura colour, scaled by tier; Golden and above add an outer flame.

## Iteration 16 (2026-11-13) – Riders sit on the monster

- **Bug fixed in `PetAgent.LiftOutOfBody`:** the temporary mesh colliders ignored the renderer's lossy scale. Ripped rigs have scales like 0.14 or ~0, so the probe meshes were many times too big (Kraken: top at 28 m instead of 4.3 m) and riders floated in the air.
- **Seat settling:** 5 rays (centre + 4 around) cast down from above the seat and reaching well below it. The median hit sets the seat height, so riders are lifted out of bodies and pulled down onto the back, and a single spike can't decide it.
- **Rider hips** are 10 cm lower (`seatDrop` = hips height − 0.02).

## Iteration 17 (2026-11-13) – Stalls like the reference, nicer machine rides

- **Stalls:** AURAS (purple roof) and SELL (red roof) flank the path just before the START ZONE. The Fuse Machine stands behind them in the middle, and Jurassic Airlines at the right corner of the START ZONE.
  - The AURAS stall is a copy of the Sell stall with an `AuraShopStation` that opens the Auras panel.
  - Roof colours are recoloured copies of `T_Shop` (`Art/Shop/T_Shop_Red/Purple.png`, `M_Shop_Red/Purple.mat`).
- **Static-batch fix:** the ripped stall models were static-batched "Combined Mesh" pieces, so moving their transforms did nothing. The builder now swaps in the original meshes (`SM_ShopSell`, `SM_ShopUpgrade`) and clears the static batch info.
- **Stamina machines** now carry Kitsune, Cerberus, Ice Dragon and Cosmic Dragon (renamed to match).

## Iteration 18 (2026-11-13) – Herd always streams out, high-rarity roster

- **Idle herd:** `HerdSpawner.TickIdleHerd` keeps the herd streaming out of the START ZONE before a run. Pets that run more than 140 m ahead are recycled, and new ones appear 1–12 m past the start every 0.5 s. Over ~3 min of 6x time there were always 12–15 monsters near the start.
- **Roster = beautiful high-rarity monsters only** (62 in total: 55 across the eras + 7 events).
  - Removed: Brr Brr Patapim (the yellow one), the low-rarity Trulimero, Tob Tob, Centipede and Sacred Moth, and the meme ones Orangutini, La Vacca, Tralaledon and Chillin Chilli.
  - Plains now has Kitsune, Spider, Centaur, Pegasus and Spinex; the scorpions and spiders moved to Desert.
- **Rarity re-divided over the whole roster** by global rank: Common at the start of Plains up to Eternal in Cosmic. Each era's boss is one step rarer than its strongest monster (Primal Devourer and Void Emperor are Secret).
- The starter mount is now Kitsune.

## Iteration 19 (2026-11-13) – Map 20% smaller relative to the characters

- **Approach:** characters, monsters and machines were scaled 1.25x (1 / 0.8) instead of shrinking the map, so the track, zone and pen coordinates stay valid.
  - Player and NPC skins are 2.25 m (was 1.8), and the CharacterController was enlarged to match.
  - Monster `modelLength` and `runSpeed` are x1.25 (boss bonus 3.1). Rocking machines are scaled 1.25x. The carried pet is 1.45 m, held 2.55 m up.
- **Movement and camera scaled the same 1.25x:** jumpUp 17.5, gravity 27.5, dive 30, foot 15, home run 11.25, NPC walk 8.1, snap radius 13.75; camera distance 11.25, ride distance 15, height 2.75.
- **Camera:** while riding, it pulls back by about 1.15x the mount size and rises by 0.55x its height, so big monsters don't fill the screen.

## Iteration 20 (2026-11-13) – Taming fail: warning first, then the stomp

- **Too strong:** landing on a monster you can't ride no longer bounces you off at once.
  - You grab on and the monster thrashes and bucks (hops, camera shake, roar).
  - A red flashing "TOO STRONG!" ring counts down for 2.2 s (`struggleSeconds`), with the message "TOO STRONG! Need ⚡X - jump off!".
  - Then it throws you and stomps on you (`TameFailStomp`). Jumping during the warning escapes.
- **Losing grip:** while taming, if stamina will run out before the heart fills, a 1.8 s warning plays first (`gripWarnSeconds`): "LOSING GRIP! Jump off or get stomped!", a flashing red ring and bucking. Then the stomp.
- **Stomp framing:** the camera turns to face the monster charging in, so the crush is visible. The run message moved under the tutorial line.

## Iteration 21 (2026-11-13) – Strong rides, manual dive, fewer & faster monsters

- **Stronger monsters can be ridden.** They shake violently and the stamina ring drains x2 (Required ≤ 2x your stamina) or x3 (more). The heart can still fill if you are fast enough; otherwise you get the losing-grip warning and the stomp.
- **No auto-leap while falling:** you dive onto a monster only by pressing JUMP again.
- **Herd** is now 10 monsters (was 28).
- **Monster speed** is x(1 + 0.12 per zone passed since your start zone).
- **Sizes:** models are normalised by their biggest extent (height included), so tall and long ones match. In the first 3 zones `modelLength` = 1.25·(4.8 + 0.25·rarity): about the same size, rarer slightly bigger.
- **Machine:** the first riding (stamina) machine is unlocked from the start.
- **Mount auto-runs** forward along the canyon when there is no input; the stick still steers freely, including turning back home.

## Iteration 22 (2026-11-13) – UI from the UX/UI sheet + screenshot notes

The UX/UI tab of the Google Sheet was read row by row (Name / Image / Notes columns):

- **Rarity label:** big coloured rarity on top, the name, then "Required: ⚡X" in yellow.
- **Sell / Index / Shop / Revive / Pet panels:**
  - Smaller windows on the right half (`GameUI.AdSafe`).
  - While a panel is open, placeholder slots show for an MREC (left, 300x250) and a banner (bottom), ready for the ad SDK.
- **Shop:** a FREE GIFT (every 10 min) sits at the bottom of the list.
- **Revive:** compact, with a big pulsing gold REVIVE button; "No, Thanks!" appears after 3 s.
- **Gameplay:** a big "IT'S YOURS!" on the left with "N CAUGHT".
- **Game progress:** the strip shows each zone as a picture tile with its name, plus your marker.
- **Machine training:** a stamina bolt with "+N" pops up.
- **Stamina vs taming** (riding, like the original): a big green ring with a bolt is stamina (shows "STAMINA xN" on strong monsters and flashes when low); a small pink ring with a heart is taming. The bottom stamina bar is gone.
- **Screenshot notes:**
  - Tutorial text bar removed; the tutorial now uses short GOAL lines and a big world arrow.
  - Joystick hidden (it still works anywhere on the left).
  - Carry text bar removed; the Interact/Buy button is centred above the hotbar.
  - NPCs are smaller (1.85 m); the "Steer left/right" hint and the training text box were removed.

## Iteration 23 (2026-11-13) – Bottom banner strip

- A full-width 100 px strip at the bottom is reserved for the banner ad (`GameUI.BannerH`). It shows an "AD banner" placeholder until the ad SDK is integrated.
- Everything that sat at the bottom moved up above it: the HUD and run HUD roots, the hotbar, the JUMP button and label, the centred interact button, and the joystick touch area.
- The MREC slot still shows only while a panel is open.

## Iteration 24 (2026-11-13) – Tutorial like the reference video

- **GOAL panel removed.** The tutorial now works like the video:
  - A thin dark hint bar at the top with one short line, sized to the text: "Cross the START ZONE!", "Catch the X!", "Jump onto the X!", "Stay on the X to catch it!", "Jump off!", "GO TO YOUR PEN TO DEPOSIT", "Ride your Monster Machine!", "Train for more ⚡ Stamina!".
  - The "!" + distance marker and the yellow ring sit on the target.
  - White chevrons scroll along the ground from you to the target (the START ZONE, your pen, the machine, or the next monster).
  - The button to press gets a glowing green square with a bouncing white arrow: JUMP when a jump would land on a monster, and the centre button at the machine step.
- **Run-only hints** (catch/jump/stay on) keep showing after the tutorial.
- **Removed redundant messages:** "GO! Press JUMP...", "Catch a monster! Press JUMP...", "Hold on! Fill the pink heart!".
- **Centre interact button** moved 100 px higher.

## Iteration 25 (2026-11-13) – Tutorial spotlight + slow motion

- **Spotlight:** while the tutorial asks you to press a button (JUMP when a jump would land on a monster, or the centre button at the machine), the screen fades to dark except a hole around that button (`GameUI.UpdateFocus`).
  - 4 black panels sized to the screen, alpha 0.95 (linear colour space, so 0.72 only looked ~40% darker).
  - The dark panels block taps, so only that button (and its key) works.
  - The hint line stays on top.
- **Slow motion:** `TutorialManager.UpdateSlowMotion` eases `timeScale` to 0.2 (scaling `fixedDeltaTime` with it) while the spotlight is on during a run, and back to 1 as soon as it ends. Checked: 0.2 while prompting, 1.0 once you're on the monster.
- **PlayCapture caveat:** it renders the canvas in camera mode, where oversized UI rects get clipped. Use `ScreenCapture.CaptureScreenshot` to check overlay effects.

## Iteration 26 (2026-11-13) – Tutorial waits for the tap

- **The spotlight prompt is sticky:** once a jump would land, it stays until the player presses JUMP, even if the monster drifts out of range. While waiting, time is near-frozen at 0.05x (was 0.2x), so the player has all the time needed.
- **Flow checked:** the first tap jumps, a second prompt asks for the slam tap, the second tap lands on the monster, and speed returns to 1.0 immediately.

## Iteration 27 (2026-11-13) – Short guided tutorial run + scale bug

- **Bug fixed:** the player (and NPCs) grew after every Ride/Stop on a monster machine.
  - The machine root is scaled 1.25x, and parenting with `worldPositionStays=false` multiplied the player's scale; unparenting kept it.
  - Fix: parent with `worldPositionStays=true` and reset `localScale` on stop. Checked: still 1.000 after 3 rides.
- **Tutorial run (step 1), short like the user asked:**
  - An easy, slow monster spawns just ahead (`HerdSpawner.SpawnTutorial`; caught in about 1.1 s via `PetAgent.CaptureTimeOverride`).
  - Spotlight + near-freeze on JUMP with "Tap JUMP to jump!", then again in the air with "Tap JUMP to land on it!", then "Hold on!".
  - The cycle repeats once with a second monster spawned 8 m ahead of your mount.
  - Stamina doesn't drain during this run (`RunController.NoDrain`).
  - After 2 catches: "Nice! Taking them home...", then `RunController.FinishToHome()` takes you home without a results popup, and the tutorial continues at step 3 ("GO TO YOUR PEN TO DEPOSIT") and the machine steps.
- Auto-played end to end: 2 jump/land cycles, home, deposit, machine step.

## Iteration 28 (2026-11-13) – Machine seat on the back

- **Problem:** riders on monster machines floated above the back. The seat was `0.8 x` the pet's world height, set as a local position under the 1.25x machine root (so it was scaled up again), and fluffy tails inflated the height.
- **Fix:** `MachineStation.SeatOnPet` casts 5 rays down onto temporary mesh colliders of the rocking pet and puts the stand point at the median back hit, in world space. Checked on the Kitsune machine: the rider sits on the back.

## Iteration 29 (2026-11-13) – Tutorial pacing, upgrade boards, leaderboard, ledge, shorter view

- **Tutorial pacing:**
  - After each jump/land tap the player gets ~2 s at normal speed to watch before the next prompt.
  - Pen step: "Carry your monster to your pen!", then at the pen "Tap PLACE to put it in your pen!" with the spotlight on the button.
  - Machine step: "Go to your Monster Machine!" (with trail), "Tap RIDE to train!" (spotlight), then "Stay on it: ⚡ Stamina goes up!".
- **Upgrade signs** outside your pen, like the original (`UpgradeBoard` world-canvas sign + `IUpgradeBoard`):
  - "Machine Upgrade": next tier with "+2 > +5 Stamina/s", or "x1.00 > x1.25"; green price.
  - "Pen Upgrade" (`PenUpgradeStation`): "Level 1 > Level 2", "5 > 7 slots"; red price.
  - Tapping buys directly.
- **Leaderboard** "Top Earners" by the START ZONE: 8 rows (you + other players). Every 30 s earnings change and rows slide to their new ranks with a flash; "Updates in Ns".
- **Ledge:** the catching track is 3 m lower than the ranch and START ZONE (`MapGenerator.TrackDrop`), with a white cliff face under the pad edge. Monsters run out from the foot of the ledge.
- **View distance:** fog 12–85 m (was 35–175) and camera far clip 100 m, like the reference.

## Iteration 30 (2026-11-13) – Run before the first jump, no fog at home, dust

- **First tutorial run:** you first run ~25 m past the START ZONE ("Run forward!"); then the easy monster spawns and the JUMP spotlight appears (`TutorialManager.TutReady`). Measured: the prompt showed at about 27 m.
- **No fog around the ranch:** `ZoneAtmosphere` pushes the fog to 400–500 m at home and rolls it in to 12–85 m within ~1 s on the track. At home only the camera far clip (100 m) limits the view.
- **Upgrade signs** got a solid dark back panel, so they no longer show mirrored text from behind.
- **Dust under running monsters** (like the reference): `FxFactory.AttachDust` makes big soft beige puffs emitted by distance (so only while moving), sized to the monster, with an alpha-blended soft-circle material (`Sprites/Default`). The additive glow material vanished on the bright grass.

## Iteration 31 (2026-11-13) – User's Mixamo clips (jump-off + lasso throw)

- The `Assets/_Game/Anim` FBX files are Generic Mixamo clips ("mixamorig:" bone names), while the player rig has prefix-less bones and a generic avatar, so they can't play in the Animator directly.
- `PlayerClipAnim` samples each clip on a hidden copy of its own skeleton and copies local rotations by stripped bone name onto the player, blended over the Animator pose (`[DefaultExecutionOrder(200)]`):
  - "Nhảy Khỏi Monster" (4.5 s, in place): full body (25 bones), looped while airborne and not diving.
  - "Ném dây" (2.2 s): upper body only (Spine and children, 14 bones), played once at 1.6x when the dive/lasso at a monster starts.
- Assigned by `GameSceneBuilder`. Checked with side shots in the air and during the dive.

## Iteration 32 (2026-11-13) – Lasso held in the hand

- `LassoRope` ran its LateUpdate before the sitting pose and the clip poses, so the rope started where the hand had been earlier in the frame. It now runs at `[DefaultExecutionOrder(500)]`, after every pose.
- The rope starts at a palm grip point (60% from RightHand to RightHandMiddle1), found on the player's own model only.
- While swinging the lasso during a run, the right arm holds the throw clip's hand-up frame (`PlayerClipAnim.swingPoseTime` = 0.7 s, right-shoulder chain only), so the rope rises from the raised hand to the spinning loop.

## Iteration 33 (2026-11-13) – Sign posts, particle warning spam

- **Upgrade signs:** the post stood in front of the board and reached above its bottom edge, covering the price. It is now 1.8 m tall, ending at the board's bottom edge, and sits behind it (local z -0.12).
- **Aura VFX** spammed "Particle Velocity curves must all be in the same mode" every frame, because the y axis used a random range while x and z were constants. `FxFactory.Vel` now sets every velocity and orbital axis in two-constants mode. Checked: 0 warnings.

## Iteration 34 (2026-11-13) – Upgrade label, 8 machine tiers, warnings, panel layering

- **Machine sign:** the prompt is always "Upgrade".
- **8 machine tiers**, each with a cooler monster on the rocker: Kitsune 2/s (free), Cerberus 5/s $15K, Ice Dragon 12/s $250K, Cosmic Dragon 30/s $5M, Phoenix 75/s $80M, Lava Dragon 180/s $1.5B, Lunar Dragon 450/s $30B, Arch Angel 1100/s $600B. The multiplier boost only comes after the last tier. Checked: upgrading swapped Kitsune → Cerberus.
- **Global warnings:** `GameManager.Warn` / `WarnMoney` show a red shaking banner ("Not enough money! Need $X more", "Requirements not met: ...", "... is already MAX", "Pen is full!", "Finish your run first!") with the fail sound.
  - `Spend` uses it, so every purchase does: machine, pen, aura, zone, shop.
  - Zone lock reasons, the travel rows and the station signs use it too.
- **Panel layering:** the pets side panel moves under the panel root (above the HUD) and is opaque. While any panel or the side panel is open, the centre interact button and the tutorial hint are hidden, so nothing pokes through.
- **Upgrade signs** refresh every 0.5 s, because they had drawn before the player machine initialised ("Boost $500" instead of "Cerberus $15K").

## Iteration 35 (2026-11-13) – Cash cheat, machine monsters grow per tier

- **Settings cheat row:** +$100K / +$10M / +$1B / +$1T (for testing; remove before release).
- **Machine tier pets got smaller with upgrades:** every tier was normalised to 3.4 m horizontal length, so winged and long monsters (Lunar Dragon is 7.8 long and 2.3 tall) shrank.
- Now each tier targets 3.6 m x (1 + 0.22 x tier), measured by bulk (geometric mean of the 3 extents x 1.35), so every upgrade is visibly bigger. Checked by capturing all 8 tiers.
- Bigger still (user feedback): the tier target is now 4.5 m x (1 + 0.35 x tier), about 4.5 m at tier 1 and ~15.5 m at tier 8.

## Iteration 36 (2026-11-14): Steal-an-Egg UI + gameplay list
- UI sprites: Resources/UI/Egg (cut from StealAnEgg_Atlas_1-4, 9-slice borders on frame_*_shop etc.); GameUI.Egg.cs (ES loader).
- HUD: left icon tiles SHOP / PETS / INDEX; centred reset + meteor countdown pills (lower during runs); rare spawn / herd reset / meteor -> one small TopNotice line.
- SHOP rebuilt like the Trail Shop ref: purple header, Boosts / Auras / Machines tabs, horizontal cards, grey price + orange FREE (0/1) rewarded-ad button; the Aura stall opens the Auras tab.
- Upgrade boards (House/Pen + Machine): blue board, purple header, grey $ + orange FREE (0/1); on-screen FREE ad button next to Upgrade (GameData.adUpgradeKeys, one per level).
- Removed: level-up banner, Pen button + Pen panel, Run Over screen (falls -> Revive, decline -> straight home), Stop button while training (moving exits).
- Monsters x3 speed, herd size 7; revive free then rewarded ad.
- Tutorial: starts riding at once (BeginRunNow, starter slowed to 12 m/s), auto-revive on a miss, new step 6 "buy an Aura" (SHOP tile -> Auras tab -> price spotlight); green highlight removed (spotlight hole only).

## Iteration 37 (2026-11-14): catch rules, revive bar, full Egg UI pass
- Monster speed 2x original (was 3x); starter 20 m/s.
- Lasso any monster (no target bias against stronger ones); jumping off a monster you haven't tamed = stomped; stomp uses a side cinematic camera (CameraRig.Cinematic).
- Always monsters around: keeps >=3 wild within 55 m ahead, recycles runaways; 4 fresh ones spawn around you on revive.
- Revive: compact top bar like the ref (heart countdown ring 8 s, "Keep riding!", green Revive FREE / ad button).
- View distance: track fog 35-175 m, far clip 200 (track) / 450 (home: whole ranch bowl visible).
- UI: runtime Egg skin (UISkinSO copy), Lego sprite names redirected to Egg sprites, all windows purple header + red X, text x1.15, tiles with blue backgrounds + count badges, Egg pills/interact/gear, Index/pets side panels restyled.
- Overlaps: warning banner below the tutorial line, TUTORIAL COMPLETE banner higher + tap to close + unscaled timer, toast above the action buttons, countdown hidden while the revive bar is up; home spotlight no longer blocks taps and steps aside at stations.

## Iteration 38 (2026-11-14): bucked off, breakables, roll, monster sounds
- Out of stamina on your own / a tamed monster: it bucks you up into a normal jump, so you can dive onto another monster (untamed one still stomps).
- Fall to the ground: forward roll (one full turn, sliding on, 0.65 s), then the revive bar / home.
- BreakableSpawner: rocks, crystals, cacti, bones, coral (shatter into chunks) and bushes / dry plants (vanish in a puff) kept ahead on the track per biome; break.ogg + small shake when your monster or you hit one.
- Monster sounds: creature clips from the asset folder (Assets/_Game/Audio/Monsters) mapped per monster by keyword (AssignRoars), played once when you land on it; tame success = sfx_home_sparkle "ting".

## Iteration 39 (2026-11-14): aura VFX prefabs
- Auras now use the hand-made prefabs from the VFX session (Resources/VFX/Auras/<auraId>, materials/textures in Art/AuraVFX); FxFactory.CreateAura loads them first (half the particles on the lowest quality), the code-built 4-layer aura stays as fallback. Checked Silver, Golden, Divine in game.

## Iteration 40 (2026-11-14): UI fixes + rare sprinters
- Fixed: warning banner crashed GameUI.Update every frame (CanvasGroup ?? bug), which left Upgrade/FREE buttons stuck after walking away.
- Offline earnings popup like the ref (blue bar, OFFLINE EARNINGS, purple Claim x3 ad + green Claim!).
- Reset countdown only at home; SHOP/INDEX lowered; Fuse label raised clear of the machine label; held hotbar slot = green frame + bigger.
- Jumping off early never stomps; stomp only when stamina hits 0. Rarer monsters +7% speed per rarity step; every 25-45 s one or two top-rarity monsters sprint past at ~2x your speed.

## Iteration 41 (2026-11-14): revive layout, Fuse label, tutorial pacing
- Revive: ref's layout in our Egg style (ad slot left; card right: "Revive", question, pulsing heart, purple Ads button, "No thanks!" after 2 s); rewarded ad only.
- Fuse label: station label bounds now skip VFX/highlight children (a ring 42 m away had pulled it onto the ride machine).
- Tutorial: training goal reached -> off the machine, so the SHOP step shows at once; Tutorial Complete = headline only; no hint text after the tutorial; hunt slowed (ride 40 m first, monster 16 m ahead, land prompt only after the top of the leap, 3.5 s watch after landing).

## Iteration 42 (2026-11-15): interstitial, machine-upgrade tutorial, home trail, faster taming
- Fixed: rewarded ads were refused while knocked down (Down counted as "riding"), so the revive Ads button did nothing.
- Revive "No thanks!" -> interstitial ad placeholder (AdService.ShowInterstitial), then home.
- Tutorial: new step 6 "Upgrade your Monster Machine" (cash granted, hand on Upgrade); aura = step 7; complete = 8 (old saves at 7 with an aura migrate to 8).
- After the tutorial: white chevrons on the ground lead from home to the START ZONE when you have nothing to carry.
- Taming fills 1.8x faster on monsters you can ride (too-strong ones unchanged).
- Revive icon: user's winged heart (Resources/UI/Generated/ic_revive.png).

## Iteration 43 (2026-11-15): loading screen, game name
- LoadingScreen.cs: shown at start (key art full screen, logo top-right, tip + progress bar, fade out once the game is ready, at least 2.2 s). Images in Resources/UI/Loading.
- Product name = "Ride a Monster: Catch & Tame" (was "Ride a Dino").
- App icon pending: the icon image wasn't saved to disk; drop it in Assets/_Game/Art/AppIcon/.

## Iteration 44 (2026-11-15): riding back over the start line
- Fixed: going back over the START line ended the run but ExitToHome snapped the camera 180° (Teleport -> SnapBehind), so the held stick walked you straight back over the line and a new run started at once. Camera yaw is now kept on the way home, and a new run can't start for 1.2 s. Camera z-clamp no longer treats zone 0's back edge as a wall.
- Loading: 0 -> 70% over 2.5 s, hold 2 s, 70 -> 100% over 1.2 s (dt capped), new key art, logo right side vertically centred, no pulse.

## Iteration 45 (2026-11-16): first launch into the hunt, machine facing, place all
- Tutorial step 0: first launch goes straight into the hunt (BeginRunNow) once the loading screen is done.
- Monster Machines (player + NPC houses) turned 180°: back to their base, facing out.
- Pen: one tap places every carried monster ("Place all (N)"), tutorial and normal play.

## Iteration 46 (2026-11-19): brighter, more vivid colours
- Sun 0.8 -> 1.15 (warmer), shadows 0.45 -> 0.6; trilight ambient brighter and tinted (sky blue / warm ground).
- Colour grading: saturation 12 -> 30, contrast 8 -> 18, exposure 0.12.
- Track haze: tinted toward the sky colour (more saturated, not near-white), fog 45-190 m. Before/after: Docs/colour_before_after.png.
- Reverted on user request (too bright): all lighting/grading/haze values back to the pre-iteration-46 settings.

## Iteration 47 (2026-11-19): colours like the reference
- Sky: deep blue zenith (0.22,0.52,0.76) / light cyan horizon at home + Plains/Forest/Jungle; same exposure as before (not brighter), saturation 12 -> 26, contrast 8 -> 18, ambient slightly bluer and darker ground, sun 0.85 with stronger shadows -> richer monster colours.
- Map details (no Blender needed: existing meshes): 46 unlit white clouds over home and track, 70 grass tufts + 14 small rocks on the plaza (clear of stations and the START path). Comparison: Docs/look_vs_reference.png.

## Iteration 48 (2026-11-19): monster toy shading, Blender grass/rocks, size variety
- RippedLit: _MonsterLook (set per renderer by DinoFactory.ApplyMonsterLook, also machine pets): soft 2-step shading, no grey ambient, +18% saturation, faint rim; toned down once on request.
- Blender (scene RAM_Props): 2 grass tufts + 3 rocks, vertex coloured, exported to Art/Props/RAM_*.fbx; placed last in the build: clusters around the player's pen fence + plaza (122 total), own white-base vertex-colour material (PropVertexColor.mat).
- Sizes: per-species size class from name (55% 0.8-1.1x, 30% 1.25-1.6x, 15% 1.75-2.3x), bosses x1.7, more Big/Giant/Huge rolls (22/7/2.5%); modelLength now 4.5-23 m.
