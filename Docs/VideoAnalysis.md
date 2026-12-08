# Reference video analysis (Ride A Dino guide, KC5iiD8iHYc)

Method: scene-change keyframes (224 frames), 1 fps around every run, and a narration transcript (faster-whisper, `Docs/VideoTranscript_KC5iiD8iHYc.txt`). The extracted frames were deleted afterwards.

## Core loop

1. You cross the START ZONE **on foot** (no starter pet), with the lasso swinging over your head.
   - A guide marker shows "!" and the distance above the target ("Catch the Dodo! 109m").
2. Press **Jump** (Space, up arrow). In the air the button turns into a down arrow.
   - A big yellow dashed ring sits under the targeted pet ("Aim at the Dodo!").
3. Land on the pet and stay on it to tame it ("Stay on the Dodo to catch it!").
   - Next to the pet are a pink dot and a **green radial ring** (taming progress).
4. When taming finishes: hearts burst and an "IT'S YOURS!" banner shows the pet icon top-left. The left side counts "N SECURED".
5. A pet that is too strong shows a **red ring and "Not enough stamina"**, both when you aim at it and while you ride past. You are bucked off ("SLAM!").
6. Going back through the start zone shows "GREAT RUN! You caught N dinos!", then "GO TO YOUR PEN TO DEPOSIT".
   - You carry the pet **over your head** with both arms.
   - The hotbar shows the caught pets (Q key).
7. In the pen: "X is in your pen!". The pet stands there earning $/s.
   - "Press E to ride your X" picks it as your mount for the next run.

## Progression

- **Dino Machine:** a spring rider in your pen with an "Upgrade Machine" sign showing the next tier, e.g. Compy +2 → +5 Stamina/s for $15K.
  - Upgrading changes the rocking pet (for example Compy → Parasaurolophus).
  - While training, "+0.4 ⚡" floats up.
- **Auras:** Silver ×1.5 ($100) up to Divine ×4.
- **Fuse:** 3 of the same dino make the biggest one grow a size.
- **Jurassic Airlines:** unlocks zones.
- **Herds:** "ALL HERDS RESET!" every few minutes, sometimes with secret spawns.

## Pet labels

Size tag (TINY / BIG / GIANT / HUGE, plus a red "new!"), rarity in its colour, name, "Required ⚡N".

## Track

- Bright lime lego floor with sparse props: grass blades, pebbles, pink flower patches, beige stepped block towers and a few trees.
- Grey/white lego walls with green ledges, floating green ledges, bunting flags and dust clouds behind the herd.
- Slipstream behind other players.

## Cross-check with web guides (Bloxodes wiki and beginner guide, Roonby guide; Oct 2026)

- **Run start:** on foot in the starting zone, with no starter dino. **Game: matches** (since iteration 7).
- **Taming:**
  - The green Stamina meter drains while you ride; the pink heart fills while you stay on.
  - If the heart fills you catch the dino; if stamina empties first you are thrown off and the dino escapes.
  - Jumping to another dino refills stamina.
  - **Game: matches.** On failure the game also adds a stomp animation (user request).
- **Required:** your Stamina must be **higher than** the Required value. **Game: fixed** (was `>=`).
- **Start values:** players start with 20 stamina and no aura (the video HUD shows 20). **Game: fixed** (base was 10, and Silver was free).
- **Dino Machine:** first purchase for $300.
  - The video shows the tiers Dodo +2/s → Compy +5/s ($15K) → Parasaurolophus +12/s ($250K).
  - **Game: tiers set to 2 / 5 / 12 / 30 per second**, costing $300 / $15K / $250K / $5M.
- **Auras:** 11 tiers, Silver ×1.5 ($100) up to Divine ×4 ($5Qa). One is equipped at a time, and they do not stack. **Game: replaced** the old 7-tier list with the wiki's 11.
- **Fuse:** 3 dinos of the same type, 50% chance. On success the biggest grows one size; on failure all three are consumed. **Game: fixed** (on failure it used to keep one).
- **Pen:** only Active slots earn, and "Equip Best" fills them. **Game: matches.**
- **Index:** first catches can be claimed for cash and a permanent stamina bonus. **Game: matches.**
- **Not in the guides:** our flight and dive between pets (the user asked for it earlier), and our zone layout (the wiki lists 10 eras; we use the 13 Steal-Escape zones/pets, as the user asked).
