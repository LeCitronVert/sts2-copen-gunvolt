# Beta test checklist: Copen & Gunvolt (proof of concept)

Everything compiles (`dotnet build`, 0 errors, every localization key present). **Nothing has been tested in game yet.**

Tick a box once it behaves as described; write a short note under it if not. **⚠️ todo** = a value or rule I picked because the sheet didn't say.

---

## 0. Setup & smoke test

- [ ] Re-export the `.pck` with MegaDot (new: sprites, cut-ins, portraits, songs, `scenes/*.tscn`, `scenes/*.tres`, `scenes/gvc_visuals.gd`, `rest_site_ui.json`, `settings_ui.json`). The `.png`/`.mp3` files need importing first (opening the project in MegaDot does it).
- [ ] **Copen and Gunvolt** appear on character select, with the combined cut-in as the select screen background and the cut-in crop as the portrait.
- [ ] 3 energy, #4B0082 name, card backs and map drawing (card back HSV in `CopenGunvoltCardPool.cs` is still the template's 1/1/1).
- [ ] Copen starts Tagged-In with 40 HP; Gunvolt has 30 HP.
- [ ] Starting deck: 2 Cerberus Strike, 2 Razor Strike, 4 Defend, 1 Flashfield, 1 Bullit Dash. Starter relic: Indigo Duo.
- [ ] Known: card rewards and shops throw, since there are no Common/Uncommon/Rare cards yet (fine for the proof of concept).
- [ ] Merchant: Copen and Gunvolt both stand idling (Gunvolt a bit behind, to the right). Rest site: both stand idling next to the log, Copen closest to it (positions guessed from Shion's rest art, tune in `scenes/copen_gunvolt_rest.tscn`). The sheets have no separate idle loops, so both use their combat idle.
- [ ] The energy counter still borrows the Silent's.

## 0.5 Publishing (same setup as Shion)

- [ ] Pushing to `main` runs `.github/workflows/build-release.yml`: MegaDot 4.5.1-m.13 exports the `.pck`, the loader builds `StsGunvoltCopen.Live.dll` + `.Beta.dll`, and a `build-N` release gets `StsGunvoltCopen-universal.zip`.
- [ ] Locally: `dotnet build Loader/StsGunvoltCopen.Loader.csproj -c Release` deploys the universal build (both branches compile as of now).
- [ ] `ci/game-refs` (live v0.111.1) and `ci/game-refs-beta` are copies of Shion's; refresh them after game updates.
- [ ] Manifest `min_game_version` raised to 0.111.1 (was the template's 0.107.0), like Shion's.

## 1. Tag-In

- [ ] "Tags-In X" cards switch to X *before* their effect; the sprite swaps with a white flash.
- [ ] HP and max HP swap with the partner. Block and debuffs stay (shared); buffs stay with their owner and come back on the next Tag-In with the same amounts.
- [ ] Tag-In doesn't give Kudos for the buffs coming back.
- [ ] When the Tagged-In character hits 0 HP, the partner Tags-In immediately (no death animation). Cards that Tag-In the KO'd one can't be played.
- [ ] Both KO'd = run over.
- [ ] After combat, a KO'd partner gets back up with 1 HP. Who's Tagged-In carries over to the next fight.
- [ ] Other characters playing a Tag-In card (e.g. given by a colorless effect) just play it.
- [ ] ⚠️ todo: damage previews in hand use the *current* character's buffs, not the ones of the character the card will Tag-In.
- [ ] ⚠️ todo: no Tag-In voicelines yet (no audio provided).

## 2. HP out of combat

- [ ] Out of combat, heals, HP loss and max HP changes apply to both (partner can't drop below 1). In combat only the Tagged-In one is affected.
- [ ] ⚠️ todo: rest heals are scaled on the combined max HP (30% of 70 = 21) and then applied to *both* (literal reading of "scaled on combined max HP, applied to both"). Might be too strong.
- [ ] ⚠️ todo: losing max HP out of combat while the active one is at full also removes that HP from the partner's current HP.

## 3. EP (Gunvolt)

- [ ] Starts each fight at 50 (Indigo Duo) + 10 per Talk with Gunvolt; max 100; +20 at the start of every turn from turn 2.
- [ ] "EP X:" cards spend X. With less than X: they spend what's left, resolve, then you enter Overheat.
- [ ] Overheat: EP cards can't be played until EP is full again (Overheat power on the creature).
- [ ] Other characters always have enough EP but Overheat for 1 turn per 20 EP (rounded up).
- [ ] Gauge: bar right under the buffs/debuffs list (moves down when a new row of powers appears), ticks every 20 EP, blue > 50%, yellow > 20%, red below or while Overheated; brighter while Gunvolt is Tagged-In.
- [ ] Hovering the EP bar shows a tip with the current EP, plus an Overheated line while Overheated (no raw {Ep} variables).

## 4. Kudos (Copen)

- [ ] Starts each fight at 100 (Indigo Duo) + 50 per Talk with Copen.
- [ ] +10 per unblocked damage dealt, +20 per debuff applied to an enemy, +20 per buff gained (any Tagged-In character).
- [ ] The 3rd unblocked attack hit taken loses all Kudos. Squares under the counter: 3 pink, 2 yellow, 1 red.
- [ ] Hovering the Kudos counter shows a tip with current/max Kudos and the hits left.
- [ ] Max Kudos = the higher of (Act number) x 300 (+50 per Talk with Copen) and the highest ApeX in the deck.
- [ ] "ApeX X:" cards can't be played with fewer than X Kudos, and don't spend them.

## 5. Cards

- [ ] **Cerberus Strike**: Tags-In Gunvolt, 6 (9) damage, +10 EP.
- [ ] **Razor Strike**: Tags-In Copen, 6 (9) Razor damage. Razor Sliced = unblocked damage; every 3 stacks become 1 Vulnerable.
- [ ] **Defend**: 5 (8) Block, no Tag-In.
- [ ] **Flashfield**: 0 cost, Oversurge, Tags-In Gunvolt, EP 20: 7 Block + 1 Tag to ALL enemies; back to hand unless the play Overheated. Each level: +2 Block **and +2 EP cost**.
- [ ] **Bullit Dash**: Tags-In Copen, ApeX 100: 3 (6) damage; the next Razor card applies Razor Sliced twice.

## 6. Oversurge & Tag

- [ ] Oversurge cards can be upgraded any number of times (capped at 99, the save format's limit) and show "Name Lv.X".
- [ ] ⚠️ todo: naming is base = no suffix, first upgrade = "Lv.2" (base counts as Lv.1).
- [ ] Gaining a second copy of an Oversurge card upgrades the one in your deck instead (a pre-upgraded copy gives its levels too).
- [ ] Playing an Oversurge card shows Gunvolt's cut-in with the skill name, except Flashfield (setting below).
- [ ] Playing an ApeX card shows Copen's cut-in, except Bullit Dash.
- [ ] Cut-in colours: Gunvolt = gold frame over blue; Copen = white frame over crimson, red accent; Lola/Lumen = pink/cyan; other characters = built from their `NameColor`.
- [ ] Other characters playing a cut-in card show their own character select illustration (its background scene) in the cut-in. ⚠️ todo: the close-up aims at a guessed spot (upper right) since there's no face data.
- [ ] Test tokens: `card STSGUNVOLTCOPEN-GUNVOLT_CUTIN` / `card STSGUNVOLTCOPEN-COPEN_CUTIN` play the cut-in whatever the setting.
- [ ] Oversurge Attacks/Skills consume every Tag on the enemies *before* their effect (so Flashfield re-applies 1 Tag).
- [ ] Tag: -1 attack damage per Tag, max 3 Tags.

## 7. Indigo Duo / Indigo Destiny, rest sites

- [ ] 2 additional rest site actions (Indigo Destiny: 4, plus 100 EP and 300 Kudos). Touch of Orobas upgrades Indigo Duo into Indigo Destiny.
- [ ] Rest sites offer **Talk (Gunvolt)** and **Talk (Copen)**, with the gains above and +10% Anthem chance each (stacking).
- [ ] Talk plays the next chat line from the sheet in a dark band with the speaker's portrait (click or wait 7 s). Lines loop after the 7th.
- [ ] ⚠️ todo: only the Fast Mode chats exist. The "Fast mode rest site chats" setting falls back to them when off.

## 8. Anthem

- [ ] When a character would die: roll 10% per Talk with them. Success: revived with 1 HP, invincible for 3 enemy turns or until Tagged out, singer's cut-in (Lola for Copen, Lumen for Gunvolt), their song replaces the music (Igniter / Reincarnation).
- [ ] Lola floats next to the duo; she switches to her idol sprite during Copen's Anthem. Lumen appears behind Gunvolt during his.
- [ ] The song stops when Anthem ends, on Tag out and at the end of combat; the run music comes back.
- [ ] ⚠️ todo: "three turns" = counts down at the end of each enemy turn.

## 9. Settings (Mod Configuration)

- [ ] Skill cut-ins: Always / Cinematic / Once per skill and run / Never.
- [ ] ⚠️ todo: Cinematic only covers "always in Elites and Bosses". The "if it kills a normal encounter" case isn't done (the kill isn't known before the cut-in).

## 10. Visuals to tune

- [ ] Sprite scale (x4), feet position and hitbox (`scenes/copen_gunvolt_character.tscn`).
- [ ] Frame choice and order per animation (picked from the packed atlases and sorted by similarity, `idle`/`attack`/`cast`/`hit`; `die` reuses `hit`). Copen's sprites are mirrored (they face left in the sheet).
- [ ] HUD positions in `Visuals/DuoVisuals.cs`: Kudos above the head, EP arc under the feet, both heads + partner HP around the health bar, Lola, Lumen.
- [ ] Cut-in and rest chat layouts (`Visuals/CutinOverlay.cs`, `Visuals/RestChat.cs`).

## 11. UI pass (example designs)

- [ ] **Skill cut-in**: gold-framed window over a blue grid; ~1 s close-up on the face, then a flash and an elastic zoom-out to the whole art while the skill name slams in on a slanted banner. Face points per art are in `FacePoints` (`Visuals/CutinOverlay.cs`). The card waits ~2.2 s (1.2 s in Fast Mode).
- [ ] **Rest chat**: triangle-pattern backdrop, torn black ink panels, speaker in a jagged oval top left with the line typed out next to them, the one they talk to dimmed on the right, cyan energy streak between them. First click finishes the line, second closes. Portrait framing per speaker in `PortraitOf` (`Visuals/RestChat.cs`).
- [ ] **Character icon** (top bar portrait, run history..., map marker) and **character select button** (+ locked version): Copen's and GV's pixel heads split by a diagonal.
- [ ] **Top bar HP**: the heart shows the Tagged-In character's head; the partner's head + HP (or KO) sit below it, smaller. Updates within 0.25 s of a Tag-In.
- [ ] **Character select**: same head swap, with GV's 30/30 below. The art is fitted to the screen every frame: bottom-left corner pinned just past the screen corner, 113% screen height (top of Copen's hair off-screen), GV's face above the info panel. Tunables at the top of `scenes/char_select_art_fit.gd`.
- [ ] **Lola** faces the enemies and only shows while Copen is Tagged-In; **Lumen** only shows while GV is Tagged-In (faded, fully visible during his Anthem).
- [ ] ⚠️ todo: the heart icon is found as the first TextureRect inside the HP display (the game's scene isn't documented); if the wrong icon swaps, that lookup needs a node path.

## Not done yet (spec items without content)

- Song mechanics (keyword and hover tip exist; no cards use it). Only Anthem is in. (Image Pulse: done in section 12.)
- Tag-In voicelines, energy counter art.
- Relic and power icons (see `MISSING_IMAGES.tsv`).

## Decisions I made

- One player creature for the duo; Tag-In swaps HP/buffs with the stored partner. Block and **all** debuffs are shared (the sheet says "certain" debuffs).
- Kudos are tracked for every player (anyone can get ApeX cards); the gauges only show for the duo.
- Anthem is rolled before the partner Tags-In, so it can save the first KO too.
- The Kudos-loss hit counter persists through the fight and resets when Kudos are lost.

---

## 12. Spec pass 2 (new cards, statuses, dialogues)

Builds (live and beta), **not tested in game**.

### Setup
- [ ] Re-export the `.pck` with MegaDot (new: 15 card portraits in `card_portraits/` + `big/`, power icons in `powers/` + `powers/big/`, IP sprite strips `sprites/ip_*_idle.png`, localization).
- [ ] Card rewards and shops now work: there are Common/Uncommon/Rare cards.

### Statuses and keywords
- [ ] **Razor Sliced / Tag decay**: at the start of the enemy's turn, an enemy that got neither Razor Sliced nor Tag during your turn loses 1 of each (checked per enemy).
- [ ] **Kudos**: only Copen gains them now (Gunvolt Tagged-In gains nothing), unless Sprinting Through Darkness is active.
- [ ] **ApeX cut-in**: only at max Kudos, or when the hit looks lethal (base damage + Strength ≥ HP + Block).
- [ ] **EX Skill**: "EX Skill." on top of the card. Exhausts, consumes all Kudos after its effect, Copen's cut-in only if played with Kudos. Unlimited upgrades, one copy per deck (like Oversurge).
- [ ] **Image Pulse**: the card leaves play; the IP's character only teleports in behind the duo (Valkyr beam) at end of turn while its effect triggers, then teleports out; buff icon = their head with 3 squares under it (blue, yellow at 2, red at 1). Every unblocked attack hit empties one square on every active IP, and each IP pops in for a moment shaking in its new HP colour; at 0 the IP pops in, shakes red, shatters into shards, teleports out, and a copy of its card goes to the Discard Pile. "Image Pulse: Copen" IPs do nothing (and don't appear) while Gunvolt is Tagged-In.

### Cards
- [ ] **Razor Combo** (C, 2): Tags-In Copen, 3 Razor damage ×3, each hit applies its own Razor Sliced.
- [ ] **Continuous Slice** (U, X): Tags-In Copen, 5 Razor damage X times; in-combat preview of the hit count.
- [ ] **IP: Kohaku** (C, 1): end of turn: 2 Block + 20 Kudos.
- [ ] **IP: Null** (C, 1): end of turn: enemies with Razor Sliced lose 2 (3) HP.
- [ ] **IP: Copen, Adept Slayer** (U, 2): end of turn: 4 (5) damage + 4 (5) Razor Sliced to ALL enemies, every turn (not just once).
- [ ] **Copen / Gunvolt Lv.+1/+3/+5** (C/U/R, 0): never enter the deck. Taking one adds +1/3/5% (+2/4/6% upgraded) damage for that character for the rest of the run. Shown in fights as a Level Up power (provided icons). Played from elsewhere: same bonus.
- [ ] **Sprinting Through Darkness** (U, 2→1): while GV is Tagged-In, Kudos he earns go to his own pool ("KUDOS x (+y)"), with his own 3-hit counter. Copen Tagging-In takes them and resets GV's hits. Doesn't stack.
- [ ] **Break Shift** (R, 2→1): Razor Sliced never converts. Lost entirely at enemy turn start if not refreshed. Copen's Razor hits on an enemy with Razor Sliced deal that much ×stacks extra damage and consume it (before the new Razor Sliced is applied).
- [ ] **Bullit Shift** (R, 1): every 3 Razor Sliced give the player 1 (2) Strength instead of 1 Vulnerable.
- [ ] **Angelic Adept** (U, 1, upgrade: Innate): your Oversurge cards keep Tags; each Tag also lowers that enemy's attack damage by 10% per stack.
- [ ] **Stellar Spark** (U, 1, EX Skill): Tags-In Copen, 12 (13) damage to ALL enemies, +3 (4) at 300 Kudos and +3 (4) more at 600. In-combat preview of the total. Its 600 counts for max Kudos.

### Rest chats
- [ ] Fast mode ON: one short line per Talk, looping forever. In multiplayer, the Multiplayer lines replace the fast ones.
- [ ] Fast mode OFF: a long conversation never seen before (saved locally, across runs, in `user://StsGunvoltCopen_seen_chats.txt`), conditional ones first: both under 30% HP > that character under 30% > IP: Adept Slayer in deck > no conditions. Once all are seen, the one seen longest ago.
- [ ] Adept Slayer conversation opens with the card shown in the middle of the screen.
- [ ] Birthday conversation: the first Gunvolt and Lola lines are black silhouettes named "???".
- [ ] Lola (Idol) lines use her idol portrait (face position guessed in `PortraitOf`).

### Decisions I made
- ⚠️ todo: Razor Combo, Continuous Slice and IP: Kohaku have no upgrade in the sheet, so they can't be upgraded.
- ⚠️ todo: Stellar Spark past Lv.2 gets +1 base and +1 per ApeX bonus per level (the sheet only gives the first upgrade). EX Skills keep the "Name+N" naming (Lv.X is only specified for Oversurge).
- Stellar Spark's "ApeX 300/600" are bonuses, not requirements (the card says it can be used without Kudos).
- IP cards Tag-In their character ("Tags-In: Copen" in the sheet). A second copy of an active IP stacks on the same icon (effects trigger once per copy) and refills its squares.
- Kudos are now gained for buffs from power cards (Break Shift etc.), but not from the Level Up powers re-applied each fight.
- Bullit Shift's Strength goes to whoever is Tagged-In (Razor cards Tag-In Copen first, so normally Copen).
- Break Shift and Bullit Shift together: Break Shift wins (no conversion at all).
- Level bonuses also work for other characters who get the cards (always active for them).
- "Copen: Sure. Impress me." had the speaker name in the line; I removed it.
- The IP sprites face whatever way the sheet has them; their position behind the duo is a first guess (`ImagePulseVisuals.OnSummoned`).
