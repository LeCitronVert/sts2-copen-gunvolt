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
- [ ] Merchant scene shrunk (scale 4 → 2) and Gunvolt drawn behind Copen with `show_behind_parent` instead of `z_index = -1` (which may have hidden him behind the room background). Tune in `scenes/copen_gunvolt_merchant.tscn`.
- [ ] Dying out of combat (event, merchant, rest site): the game-over screen plays the KO explosion (hurt, white, bubbles) like a death in combat. At the merchant both Copen and Gunvolt explode.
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
- [ ] Out of combat, if HP loss (event…) takes the Tagged-In one to 0, the partner Tags-In instead of a game over (no Anthem roll, no KO animation). The KO'd one stays at 0 HP (heals don't reach them) and gets back up with 1 HP after the next combat. Game over only if the partner was already KO'd.
- [ ] Rest heals: each character heals 30% of their own max HP (Copen 12 of 40, Gunvolt 9 of 30), whoever is Tagged-In. Smith can still only be picked once per rest site.
- [ ] ⚠️ todo: losing max HP out of combat while the active one is at full also removes that HP from the partner's current HP.

## 3. EP (Gunvolt)

- [ ] Starts each fight at 50 (Indigo Duo); max 100 + 10 per Talk with Gunvolt; +20 at the start of every turn from turn 2.
- [ ] "EP X:" cards spend X. With less than X: they spend what's left, resolve, then you enter Overheat.
- [ ] Overheat: EP cards can't be played until EP is full again (Overheat power on the creature).
- [ ] Other characters always have enough EP but Overheat for 1 turn per 20 EP (rounded up).
- [ ] Gauge: bar right under the buffs/debuffs list (moves down when a new row of powers appears), ticks every 20 EP, blue > 50%, yellow > 20%, red below or while Overheated; brighter while Gunvolt is Tagged-In.
- [ ] Hovering the EP bar shows a tip with the current EP, plus an Overheated line while Overheated (no raw {Ep} variables).

## 4. Kudos (Copen)

- [ ] Starts each fight at 100 (Indigo Duo) + 50 per Talk with Copen.
- [ ] +5 per unblocked damage dealt, +20 per debuff applied to an enemy, +20 per buff gained (any Tagged-In character).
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
- [ ] **EX Skill**: "EX Skill." on top of the card. Exhausts, consumes all Kudos after its effect, Copen's cut-in only if played with Kudos. Upgrades once and can have several copies, like a normal card (only Oversurge has unlimited upgrades / one copy).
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
- Stellar Spark's "ApeX 300/600" are bonuses, not requirements (the card says it can be used without Kudos).
- IP cards Tag-In their character ("Tags-In: Copen" in the sheet). Every copy of an IP is its own instance (own icon, own 3 squares), like Kirin.
- Kudos are now gained for buffs from power cards (Break Shift etc.), but not from the Level Up powers re-applied each fight.
- Bullit Shift's Strength goes to whoever is Tagged-In (Razor cards Tag-In Copen first, so normally Copen).
- Break Shift and Bullit Shift together: Break Shift wins (no conversion at all).
- Level bonuses also work for other characters who get the cards (always active for them).
- "Copen: Sure. Impress me." had the speaker name in the line; I removed it.
- The IP sprites face whatever way the sheet has them; their position behind the duo is a first guess (`ImagePulseVisuals.OnSummoned`).

---

## Batch 2 (2026-12-01): every card with art + Kirin chats

- [ ] Re-export the `.pck` with MegaDot: new card art (`card_portraits/`), IP sprites/icons, `images/fx/` (skill animations), `cutins/kirin*.png`, `cutins/lola_darkness.png`, `portraits/kirin_portrait.png`, `sprites/lola_darkness_idle.png`, `audio/beyond_the_blue.mp3` and `audio/beyond_probability.mp3` (43 MB each). All need importing first. Re-run `python3 tools/import_batch2.py` if the source files change.

### Rules shared by the new cards
- [ ] Replays (Shadowstriker, Septimal Burst, Azure Striker) pay EP and show the cut-in only on the first play; EX Skills consume Kudos after the last play.
- [ ] **EP All** (Grand Strizer, Galvanic Patch): uses all current EP and spends it (Septimal Surge: half of it; Infinite Surge: none, but still uses it all). Can't be played while Overheated. Never Overheats for the duo; other characters count as 100 EP (5 turns of Overheat).
- [ ] Newly summoned IPs pop in for about a second (so the passive ones show up at least once).

### Gunvolt (Oversurge: Tags-In Gunvolt, "Lv.X" upgrades)
- [ ] **Astrasphere** (C, 1) EP 20: 1 damage to ALL ×3. Lv: +1 dmg, +1 EP. Three orbs orbit Gunvolt, then fly through the enemies.
- [ ] **Luxcalibur** (C, 2) EP 20: 10 damage. Lv: +2/+2 EP. Blade appears in front of Gunvolt and slices right.
- [ ] **Voltaic Chains** (R, 3) EP 30: 14 to ALL. Lv: +3/+4 EP. Chains snap in over each enemy, light up, bolt.
- [ ] **Grand Strizer** (R, 3, EX Skill) EP All: 1 + EP/10 + Copen's Kudos/100. Lv: EP divisor −1 and Kudos divisor −10 (min 1), then +3 base per level. In-combat preview. Luxcalibur-style animation.
- [ ] **Crashbolt** (C, 1) EP 10: 4 to the first enemy, then 3, 2… down the line. Lv: +1/+2 EP. Column behind Gunvolt, then on each enemy.
- [ ] **Dragonsphere** (C, 0): 1 damage, +3 per Lv. Gunvolt's cast animation, then the sphere on the enemy.
- [ ] **Shadowstriker** (U, 2) EP 40: next card this turn played +1 time (Lv: +1 time, +5 EP). Two muted blue doubles stand at his sides until then.
- [ ] **Septimal Surge** (U, 2): EP costs halved (rounded up) for 2 turns (+1/Lv).
- [ ] **Galvanic Patch** (U, 1) EP All: heal EP/10 (+1 per Lv).
- [ ] **Septimal Burst** (U, 2, Power) EP 40: Oversurge Attacks played +1 time (Lv: +1, +5 EP).
- [ ] **Infinite Surge** (R, 2, Power): EP costs 0 and Kudos can't be lost for 2 turns (+1/Lv).
- [ ] **Lock-On Flashfield** (Ancient, 0): Flashfield, +2 Block per Lv only. Upgrading any other Oversurge card (smith, gaining a copy, in combat) also upgrades it (deck one if the other was in the deck, else the ones in combat).
- [ ] **Septimal Shield** (R, 1): Copen and Gunvolt gain 1 (2) Buffer each (the partner's waits for their Tag-In).
- [ ] **Handmade Necklace** (U, 2→1): Gunvolt takes 1 less damage from enemies, +1 less per Tagged enemy.
- [ ] **Beyond the Blue** (U, 1, Song): +1 energy now and at the start of the next 3 (5) turns. Lumen fully visible, her song replaces the music; paused while Copen is Tagged-In, resumes on Gunvolt's return.

### Copen
- [ ] **Darkness Trigger** (Ancient, 0, EX Skill): 2 Strength + 1 (2) per 100 Kudos. End of turn: random curse with Retain in hand. Lola turns into her Darkness Trigger form and sings "Beyond Probability" (Song: paused while Gunvolt is Tagged-In); cut-in uses her in deep purple.
- [ ] **Anchor Nexus** (C, 1, Power): +1 (2) damage against enemies without Block.
- [ ] **Photon Detonator** (U, 1→0): this turn, each attack hit makes the enemy lose 2 HP (blue explosion).
- [ ] **Muse's Kiss** (R, 3, EX Skill): target loses Strength = Kudos/10. Upgrade: Retain.
- [ ] **Cryo-Flash** (R, 2): Slow on ALL enemies, Exhaust. Upgrade: Innate.

### Image Pulses
- [ ] **Nori** (U, 1, Copen): start of turn +1 (2) Vigor. **Mytyl** (R, 2, Copen) / **Joule** (R, 2, Gunvolt): end of turn heal 1 (2).
- [ ] **Zonda** (C, 2): odd turns end: 1 (2) Weak to ALL (female sprite); even turns start: 1 (2) Vigor (male sprite).
- [ ] **Muse Zonda** (R, 2): incoming damage −20% (30%), Anthem can't roll.
- [ ] **Asimov** (U, 2→1): Copen in: +20 to every Kudos gain; Gunvolt in: +10 EP per card played. Per copy.
- [ ] **Asimov, Azure Striker** (R, 2, Gunvolt): Oversurge cards played once more but Exhaust (Flashfield included).
- [ ] **Nova** (R, 3→2, Gunvolt): attack damage + EP% (100 EP = double). **MOTHER** (R, 3→2, Copen): attack damage + Kudos/10 %.
- [ ] **Kirin** (U, 2, Gunvolt): at the start of the 5th turn after equipping, her cut-in (always shown), then 92nd Rite - Divine Ruin Arc (50/60 to ALL) is auto-played and Kirin goes to the Discard Pile. **Kirin XX** (R, 2): same after 8 turns, Pale Mist Refined 99/120, Kirin's sprite tinted cold.
- [ ] **ZedΩ** (R, 2): end of turn heal 3 if under 30% HP; start of turn: −3 Block on enemies with Block, +3 Vigor, +3 Block (all 4 upgraded).

### Rest chats
- [ ] Gunvolt: "Kirin" (IP: Kirin in deck) and "Kirin XX" (IP: Kirin XX in deck) conversations, after the low-HP ones. Kirin uses `dialogues/kirin.png` (face position guessed).

### Decisions I made (batch 2)
- ⚠️ todo: Kirin's countdown runs whoever is Tagged-In, and the Rite fires even if Copen is in.
- ⚠️ todo: Muse's Kiss past Lv.2 and Darkness Trigger past Lv.2 (+1 per 100 Kudos per level) aren't in the sheet.
- ⚠️ todo: Septimal Surge / Infinite Surge / Shadowstriker / Septimal Burst / Photon Detonator are shared by both characters (they're about EP or "this turn"); Anchor Nexus, Handmade Necklace, Darkness Trigger and Beyond the Blue belong to the character who played them.
- ⚠️ todo: "Hit 1 additional time" (Septimal Burst) is done as replaying the card (the whole attack again).
- Zonda's and Asimov's EP for other characters: they always "have" EP, so Nova counts as 100% for them.

## Batch 3 (2026-12-01): Gunvolt's Strikes, Copen's EX Skills, songs

Re-export the `.pck` first (new card art, `cutins/luxia.png`, `audio/memoria_of_he.mp3`, `indigo_destiny.mp3`, `boundless_myth.mp3`; `python3 tools/import_batch3.py` re-imports them).

- [ ] **Naga / Mizuchi / Technos / Orochi / Vasuki / Dullahan Strike**: Tag-In Gunvolt, Strike tag. Naga strips ALL Block first. Vasuki deals the target's total damage (Block included) to every other enemy, unpowered.
- [ ] ⚠️ todo: "Tag 1" on the multi-target Strikes: Naga Tags every enemy, Mizuchi Tags each enemy it hit once.
- [ ] **Twin Shredder** (ApeX 300), **CoLoSSAL MAELSTROM** (EX, +10 (12) per 100 Kudos), **Orbital Edge** (EX, + each enemy's Vulnerable, then removed), **Shroud Spear** (EX, Strength loss = Vulnerable for 1 (2) enemy turns, given back after).
- [ ] **Rising Cyclone**, **Doomsday Charge** (Kudos/5 → /4; Kudos lost if the target survives), **Gatling Blitz** (spends 50 Kudos per hit, the hits' own Kudos count; safety stop at 200 hits).
- [ ] **Whirling Chopper**: draws as many cards as it Exhausted and gives that much energy.
- [ ] **Rolling Ripper** / **Optic Barrier**: Strength / Thorns until the end of your turn (they swap out with Copen like other buffs).
- [ ] **Lightning Assault** (Oversurge, no EP): the enemy loses Strength equal to the unblocked damage until the end of its turn. ⚠️ todo: upgrade read as +1 damage per level.
- [ ] **Voltaic Buster** (Oversurge, no cut-in): charges = missing EP − 50 (+ bonus); can only target an enemy with HP below its charges, and kills it (bosses included). ⚠️ todo: upgrades take 10 off the −50 until it's 0, then +3 charges per level. Other characters have no missing EP. Cinematic: Gunvolt dashes in and pushes the enemy, flies off the top, 1.5 s later comes back grabbing it (random: left→right, right→left or top→bottom), stops halfway while the enemy hits the edge of the screen and explodes (blue electric burst from the berserk sheet), then hops down and goes home. If the kill is prevented, the enemy's visuals come back.
- [ ] **Arc Unleash** (Oversurge): Copen's Attacks pay 10 EP when played and deal +1 (per level) damage; while Overheated they're normal. Short on EP = Overheat after the card.
- [ ] **Memoria of He**: Lumen's song (Gunvolt only, paused while he's out): Strike cards x2 damage.
- [ ] **Indigo Duet**: song for both (not paused). Every card Tag-In gives the incoming character 1 (2) Strength + 1 Dexterity. Lola shows her idol form. Plays "Indigo Destiny". The Tag-In after a KO triggers it too.
- [ ] **Djinn's Wish**: Luxia's cut-in (always), "Boundless Myth"; 3 Vigor each turn until the next KO, which then always triggers Anthem (even with Muse Zonda) without using up the Talk chance. Removed from the deck when played.
- [ ] **Lumen** (new sprite sheet, one frame + her wings, bobbing, no animation) floats behind Gunvolt, while she sings for him: Beyond the Blue, Memoria of He, Fateful Reincarnation, Indigo Duet (while he's Tagged-In) and his Anthem. Fades in/out. Position/scale to tune in `DuoVisuals.cs`.
- [ ] **Fateful Reincarnation**: "Fateful Reincarnation" starts, then ~1.2 s later Lumen's cut-in (always shown, titled "Anthem"); for 3 turns (paused while Gunvolt is out) he deals x2 damage, EP costs 0, can't lose HP, has the Anthem aura and is berserk, floating. Upgrade: Retain.
- [ ] When it ends: Gunvolt is KO'd (Anthem / Djinn's Wish can't save him; if Copen is already KO'd he stays up and dies with everyone), Copen Tags-In, then **Vanishing World** auto-plays, "Vanishing World" playing: berserk Gunvolt teleports to the middle, short pause, the "VANISHING WORLD" cut-in, a white fade into the "white world" (a key colour behind the creatures + a full-screen shader pass: everything in the room is solid black on white, whatever it is), he turns into the Primal Dragon (`sprites/dragon_gv.png`, Lumen's wings behind), then 4 waves of the base game's fire bursts on every character and all over the screen, black too; then it kills EVERYONE, players first, still in the white world. Death prevention works (Fairy in a Bottle, Anthem, Djinn's Wish...). The game's sounds (death cries, game-over sting) are muted from the explosions on.
- [ ] Game over from it: the cutscene plays out, then the screen fades to full white, then black, and the game returns to the title under it (no run-end screen); the black fades out on the title. Only if someone survived does it flash white and fade back to the fight. 
- [ ] Another character playing it: no KO first; they teleport to the middle, attack 4 times while the screen goes white, explosions, then they dissolve (black specks drifting off, Thanos style) before the kill.
- [ ] The Primal Dragon is your `dragon_gv.png`, flipped to face the enemies, Lumen's wings spread behind; black on the white screen, then back to its colours as it fades away. Berserk Gunvolt is one complete frame (crouched float with his cape), bobbing.
- [ ] Not done: power icons for the new powers (placeholder).
- [ ] Known: the release loader build fails on the other game branch in `DuoVisuals.cs` (`ToggleIsInteractable`, `AnimDisableUi`, `AnimEnableUi`), from the architect-cutscene fix, not this batch.

## Batch 4 (2026-12-01): Dogvolt & co., Copen's last cards, Gunvolt's items, multiplayer cards

Re-export the `.pck` first (new card art, `sprites/dogvolt_idle.png`, `pupvolt_idle.png`, `ip_quinn_idle.png`, `ip_xiao_wu_idle.png`, `ip_lola_bot_idle.png` and their power icons; `python3 tools/import_batch4.py` re-imports them).

- [ ] **Dogvolt**: Gunvolt can't Tag-In (his Tag-In cards are unplayable) for 3 turns, or until Copen is KO'd (then he takes over as usual). Dog Gunvolt stands behind Copen. Upgrade: Retain.
- [ ] **Pupvolt**: Gunvolt can't Tag-In for the rest of the fight; every card that Tags him in (hand, draw, discard) is Exhausted; Copen deals x2 damage. Copen KO'd = lost (Anthem / Djinn's Wish can still revive him). Puppy Gunvolt flies behind Copen. ⚠️ todo: "Gunvolt's cards" read as the cards that Tag-In Gunvolt.
- [ ] **Avenger Form**: auto-plays when drawn; upgraded, also from the Draw Pile before the first hand. Copen absorbs damage with Gunvolt's EP (same rules as Gunvolt). End of each of your turns (while Copen is in), Gunvolt casts and grants in turn: x2 Kudos + 20 EP / 1 Strength + 1 Dexterity / every IP heals 1 hit + 10 Block. Copen KO'd with it on = every Avenger Form leaves the deck. ⚠️ todo: the sheet's base text says "when the fight starts, or when it enters play" and the upgrade "at the start of the fight": read as base = when drawn, upgraded = also at the start.
- [ ] **Mighty GV**: never joins the deck: picking it upgrades every Oversurge card in the deck 3 (5) times (Lock-On Flashfield follows). Played in a fight (generated): same, plus the copies in that fight.
- [ ] **Blaster Master**: Copen's Razor cards deal x2 (x3) damage (not IP: Copen, Adept Slayer's Razor damage).
- [ ] **Phantom Scythe** (Razor 14/16, then Doom = Vulnerable, Vulnerable removed), **Rising Inferno** (10/12; 3/5 Debilitate if the target has 10+ Vulnerable), **Spiral Dune** (every enemy loses 1 Strength per debuff until the end of its turn; counted before it applies), **Dual Cutter** (only targets an enemy with Vulnerable and 3 Tags; unplayable without one).
- [ ] **Neon Ray** (EX): 10 damage to a random enemy per 100 Kudos. ⚠️ todo: no upgrade in the sheet, so it can't be upgraded.
- [ ] **Fatal Round** (EX): 30 (35) per condition met (10 Vulnerable / 600+ Kudos / target at 30% HP or under). Its ApeX 600 counts for max Kudos.
- [ ] **Vector Scrapper**: this turn, Block = unblocked attack damage dealt. Upgrade: no Exhaust.
- [ ] **Mistic Noct**: Copen gets his own EP pool = 50% (75%) of Gunvolt's EP (Gunvolt keeps his), absorbing damage at the same rate, gone at the start of your next turn. ⚠️ todo: read as a copy, not taken from Gunvolt.
- [ ] **QUILL Signet**: Overheated = +40 (+60) EP per turn instead of +20. **Prevasion Chain**: EP spent per damage absorbed -25% (-30%), stacks to -75% (3 → 2.25 EP per damage, rounded up per hit).
- [ ] **IP: Quinn** (no card art yet: placeholder): whenever Gunvolt Tags-In (card or KO), Copen gets 20 Kudos and Gunvolt 10 EP. **IP: Xiao Wu**: Gunvolt losing HP deals that much (x2) to ALL enemies; when the IP goes (destroyed or not), all of it again. **IP: Lola Bot**: start of turn, the top EX Skill of the Draw Pile goes to your hand at -1 cost this combat. Sprites flipped to face the enemies; Lola Bot drawn at 35% (to tune: `SpriteScale`). ⚠️ todo: check Quinn's facing.
- [ ] **Cychronicle** (multiplayer only): every player gets the song power: 1 card now and at the start of the next 3 (5) turns. Plays "Indigo Destiny"; Lumen / Lola (idol) show up.
- [ ] **Mission Control** (multiplayer only): other players get your active IPs' self effects: Kohaku (Block + Kudos), Nori and Zonda (Vigor), Mytyl / Joule (heal), Zed (heal, Vigor, Block), Muse Zonda (damage reduction), Nova / MOTHER (damage %, from your EP / Kudos). Effects on enemies, and Asimov / Azure Striker / Kirin / Quinn / Xiao Wu / Lola Bot, aren't shared.
- [ ] Not done: power icons for the new non-IP powers (placeholder).

## Batch 5 (2026-12-04): card animations, Lola, balance

New images (re-export the `.pck`): `images/fx/flashfield_(1|2|3).png` (the first three sprites of Gunvolt's effects sheet, mirrored into discs), `images/fx/explosion_(small|big).png` (from `gv_effects.png`), made by `tools/import_batch6.py`. Everything else is drawn in C#.

- [ ] **Lola**: in every animation below that uses her, the duo's own Lola leaves her spot and comes back to it (changing form with a flash if needed). For other characters (or with Gunvolt Tagged-In) a Lola is summoned with the Valkyrs' teleport and leaves the same way. Same for Lola's songs on other characters (Darkness Trigger: dark form; Indigo Duet / Cychronicle: idol form) for as long as the song lasts.
- [ ] **Flashfield / Lock-On Flashfield**: electric bubble around Gunvolt, tinted blue, gone after 0.7 s.
- [ ] **Bullit Dash**: Copen dashes into the enemy, damage on impact, back to his place.
- [ ] **Lv.+ cards / Mighty GV**: "LV+!!!" (Copen pink / Gunvolt blue) or "OVRSG UP!" (blue) above the character for 0.5 s, only if that character is on screen (Tagged-In in combat; merchant and rest site out of combat). ⚠️ todo: out of combat in multiplayer only the local player's notice shows.
- [ ] **Sprinting Through Darkness**: while Gunvolt is Tagged-In and gathering, a blue Kudos display above him (his gathered Kudos, his hit squares, his credits).
- [ ] **Stellar Spark**: Lola goes in front of Copen and shoots Gunvolt's lightning strip at every enemy (base game lightning on the hit), then goes back.
- [ ] **Septimal Surge**: blue rising particles (Lurking Intensity's, in blue). **Septimal Burst**: azure Super Form aura + glow. Both only while Gunvolt is Tagged-In.
- [ ] **Galvanic Patch**: two green aura pulses, Gunvolt tinted green.
- [ ] **Infinite Surge**: round honeycomb bubble around the duo while it lasts.
- [ ] **Twin Shredder**: Copen runs off left, robot Lola flies off the top; they cross through the enemies (damage) and come back.
- [ ] **Colossal Maelstrom**: Lola turns Darkness Trigger, then 6 faster and faster crossing passes with afterimages (enemies flinch), then the "true" hit (purple big slash) deals the damage.
- [ ] **Photon Detonator**: an orange explosion on each proc.
- [ ] **Muse's Kiss**: Lola flies to the enemy, touches it, a heart pops out. Strength loss now lasts **3 turns** (the enemy's 3 turn ends; re-applying restarts the count).
- [ ] **Doomsday Charge**: Copen charges in and bounces back; a big explosion on the enemy is the hit (no slash anymore).
- [ ] **Gatling Blitz**: Lola flies between Copen and the enemy, one light pellet per hit with recoil. Now **ApeX 25**, each repeat +25 (25, 50, 75...). Hit effect changed from slash to blunt.
- [ ] **Optic Barrier**: Lola stays in front of Copen with a honeycomb barrier (Shion's Defensive one) while the Thorns last; other Lola animations meanwhile start and end there.
- [ ] **Avenger Form**: Copen's eyes flash red. ⚠️ todo: eye position guessed (`SkillFx.AvengerEyes`).
- [ ] **Mighty GV**: see Lv.+ above.
- [ ] **Spiral Dune**: sand and wind whirling around each affected enemy, which shakes a little left/right until it wears off. Now counts **every debuff stack** (2 Weak + 3 Vulnerable = 5; negative Strength counts; Muse's Kiss / Spiral Dune's own trackers don't, they mirror a Strength loss already counted).
- [ ] **Phantom Scythe**: giant slash in green.
- [ ] **Neon Ray**: Lola comes down in front of Copen, turns left and fires a blue laser off screen; per hit it comes back from the right edge into the enemy.

## Batch 6 (2026-12-08): Shion mod's Architect finale

- [ ] With ShionTheBruiser installed, reach the Act 4 finale as Copen & Gunvolt and play Final X-Shredder: blue then red "Final X-Shredder" cut-ins, Lumen's cut-in, Lola fires 3 Neon Rays, Voltaic Chains, Astrasphere 3 times, Twin Shredder dash with a hit stop, then 30 slashes. Lola and Copen end back in place.
- [ ] Without ShionTheBruiser: nothing changes (Visuals/StrifeFinaleInterop.cs is only called from that mod).

Later change (2026-12-08): Final X-Shredder redone to follow the spec (Visuals/SkillFxFinale.cs)
- [ ] One cut-in with both of them (copen_gunvolt.png): Copen's crimson frame around Gunvolt's blue grid and banner, "Final X-Shredder".
- [ ] Lumen, Lola, Copen and Gunvolt (the one not Tagged-In shown next to the other) appear together; Copen and Gunvolt run off the left of the screen.
- [ ] Lumen sings (rings of light) and the Architect is pulled to the middle of the screen.
- [ ] Lola teleports to 4 spots around the screen, firing a Neon Ray at him from each.
- [ ] Gunvolt appears under him and casts; 8 giant Voltaic Chains shoot in from off screen and light up; a ring of 9 big Astraspheres orbits in and out of him 3 times (a hit each time), then flies off.
- [ ] Copen (from the left) and Lola Idol (from the right) dash through him: a black impact frame with a white slash and a hit stop; they stop past him while 30 slashes (blue/red flashes) hit him; then everyone goes back to their place, Lola back to normal.
- [ ] 12 damage numbers in all.
- [ ] Not a player in the run (the Shion mod spawns the duo for the finale): the full Final X-Shredder still plays, with whoever its visuals show as Tagged-In, the other one next to them, and a Lola summoned with a teleport (she teleports away after).


## Batch 7 (2026-12-08): Final X-Shredder fixes

- [ ] Duo not in the party (spawned by the Shion mod): Gunvolt is the one who appears below the Architect and casts (it was Copen: every sprite path contains "StsGunvoltCopen", so the Tagged-In check always read "Gunvolt").
- [ ] Same for a player's duo, whichever is Tagged-In.
- [ ] Last part: Copen and Lola do their Colossal Maelstrom. Lola reappears, takes her Darkness Trigger form, then they tear through the Architect from both sides 6 times, faster each pass, with afterimages, and end with the big purple slash and hit stop.
- [ ] The damage numbers still add up (12 hits in all); everyone goes back to their place afterwards.

**Decisions I made**
- The Maelstrom replaces the Idol dash, the impact frame and the 30 slashes (the impact-frame helper is left unused).

## Batch 8 (2026-12-08): Copen's dash, Lola's teleports

Setup
- [ ] Re-export the pck (new images/sprites/copen_dash.png; scenes/copen_frames.tres has a "dash" animation).

- [ ] Copen has a dash animation: his low jet dash from his sprite sheet, 7 frames, looping, facing right.
- [ ] Colossal Maelstrom: he dashes off the screen and through the enemies in his dash pose, then attacks on the final hit.
- [ ] Final X-Shredder: Copen dashes off screen with his dash pose, and dashes through the Architect with it during the Maelstrom part (attack on the true hit).
- [ ] Final X-Shredder, Neon Rays: Lola's teleports are visible (blue flash where she leaves and where she lands, a bit slower), drawn above everything.

**Decisions I made**
- Dash frames: the 7 low jet-dash poses on copen_sprite_sheet.png (x 696-1012, y 414-463), mirrored; stray specks from neighboring sprites erased.
- tools/build_duo_frames.py now builds "dash" too and reads cast from copen_cast.png (it read copen_attack.png, which its own first run had replaced). Re-running it leaves every other strip identical (checked pixel by pixel).

## Batch 9 (2026-12-08): Act 4 Tag-In, spawned Berserk Gunvolt

- [ ] Shion mod's Act 4 Architect fight, in Super Form: Tag-In to the member who started tagged out. Super Form, Rings (and later the Finish This power) stay on, and the music stays on the Architect fight track instead of going back to the Act 4 music.
- [ ] Tag back and forth a few times: Rings count and Super Form unchanged; your other buffs still swap as before.
- [ ] Finish This finale with the duo not in the party: about half the time the spawned duo shows Berserk Gunvolt (berserk frames, bobbing), and he's the one under the Architect for Final X-Shredder.

**Decisions I made**
- Every power from the Shion mod's Act 4 (its Strife namespace) is shared between the two members, like IDuoSharedPower, matched by namespace so there's still no hard dependency.

## Batch 10 (2026-12-08): shared normal buffs, Tag wears off, partner damage forecast

- [ ] Gain Strength / Dexterity / Thorns / Vigor (e.g. a potion or Lightning Assault), then Tag-In: they stay on the incoming character.
- [ ] Named buffs still swap: Blaster Master, Anthem, Memoria of He, Beyond the Blue, Fateful Reincarnation, Darkness Trigger, Avenger Form... leave with their character and come back on Tag-In. Shared Songs (Cychronicle, Indigo Duet, Djinn's Wish) and Image Pulses behave as before.
- [ ] Septimal Shield: "Gain 2 (3) Buffer", once; the Buffer is shared, so it stays through Tag-Ins.
- [ ] Gunvolt hits a Tagged enemy with a card that doesn't apply Tag (e.g. Dullahan Strike, an Oversurge card with Angelic Adept): Block as before, then the enemy loses 1 Tag per hit. Multi-hit cards lose 1 per hit that gives Block.
- [ ] Cards that apply Tag (Gunvolt Strikes with Tag, Flashfield, Lock-On Flashfield, Crashbolt) don't remove Tags when they give Block.
- [ ] Tag's tooltip mentions the Tag loss.
- [ ] Damage forecast: with Copen in, a "Tags-In Gunvolt" attack shows Gunvolt's damage (doubled by Fateful Reincarnation, Memoria of He on Strikes, his Lv. bonus) and ignores Copen's Blaster Master. Same the other way: a "Tags-In Copen" Razor attack with Blaster Master on Copen shows the boost while Gunvolt is in.
- [ ] Hover an enemy and an all-enemies card: the numbers match what is actually dealt after the Tag-In.

**Decisions I made**
- "Named" buffs = this mod's own buff powers that aren't IDuoSharedPower. Everything else (game buffs, other mods' powers, including the Shion mod's Act 4 ones) is shared, so the Strife namespace special case is gone.
- Temporary Strength from this mod (Lightning Assault, Muse's Kiss, Rolling Ripper, Spiral Dune, Optic Barrier's Thorns) is shared too, like the stat it lends.
- Gunvolt Strikes count as cards that apply Tag when they have a Tag value (so not Dullahan Strike).
- The forecast only changes cards that Tag-In the partner. It doesn't count effects that trigger on the Tag-In itself (Indigo Duet's Strength).

## Batch 11 (2026-12-08): config descriptions, dropdown label

- [ ] Character select, Copen & Gunvolt, CONFIG: each setting has its description written under it (what every cut-in option does, what fast mode chats change).
- [ ] The cut-in dropdown's selected option is readable (gold text), and so are the options in the open list.
- [ ] Mod Configuration menu (main menu): the same descriptions show as hover tips on each setting.
- [ ] Image Pulses: with Kohaku (a Copen IP) up, Tag-In Gunvolt and take unblocked attack damage: Kohaku keeps all her squares. Gunvolt's IPs and IPs for both still lose one. Same the other way with a Gunvolt IP while Copen is in.

## Batch 12 (2026-12-08): superbosses Nova & Asimov

- [ ] Re-export the `.pck`: new `images/sprites/boss_*`, `images/portraits/boss_*`, `images/cutins/boss_*`, `images/powers/mind_melder_power.png` (+ big), `audio/{nova,asimov}_{battle,dialogue}.mp3`, `scenes/boss_{nova,asimov}.tscn` + `_frames.tres`, and the new `events.json`, `monsters.json`, `encounters.json`.
- [ ] After the last Act 3 boss, with no death prevention used all run (Lizard Tail, Fairy in a Bottle, Anthem, Shion's Endure...; the duo's KO Tag-In doesn't count), the crossroads opens in the Architect's room instead of the Architect: the Talk chat (duo / Shion / narration) plays, then **Rush for the Architect** / **Check the ominous presence.**
- [ ] Rush leads to the Architect as usual (the act change vote is reset so it isn't ignored as a repeat).
- [ ] Check: heal 30% Max HP, an upgraded Rare card reward, then the cutscene (transparent Talk chat, dialogue music), then the fight with the battle music and the **STRIKE** banner instead of "Battle Start".
- [ ] Nova (multiplayer): hidden until he floats down mid-cutscene; one line per party character (others: "(Class)..."). Asimov (singleplayer): in his normal form during the cutscene, then transforms (Crashbolt + white flash) as his battle music starts. Shion gets the normal or Berserk script, 50/50.
- [ ] Boss: gray segment on the health bar below 33%; damage past it is reduced logarithmically; instant kills stop at the threshold; reaching it makes his next intent "???" (Septimal Surge with his cut-in and chant, Boss removed, phase 2).
- [ ] Nova: Mind Melder first (cut-in + chant, then the card-heist animation); shared base draw split between players; a Psycho Fusion in every hand each turn (playing one exhausts all; +3 Strength per player still holding one at end of turn). Septimal Surge: Psycho Fusion +1 cost, double damage.
- [ ] Asimov: starts with 3 Strength/Dexterity, Prevasion (+1 Dex if his Block holds through your turn), Greed Snatcher (+1 Str on unblocked damage). Charge turns: +1/+1 with a Crashbolt on him. Afterimages when he fully blocks a hit. Septimal Surge: Str/Dex doubled, Plating = their sum; phase 2 uses Astrasphere / Luxcalibur / Crashbolt with Gunvolt's cut-in chants.
- [ ] The superboss's rewards lead to the Architect; his music fades out when the fight ends.
- [ ] ⚠️ todo: all HP/damage/block values are first guesses (Nova 460/480 HP, Asimov 560/590) — tune.
- [ ] ⚠️ todo: dialogue portrait face points for Nova/Asimov and for other characters' select art are guesses (`Events/SuperbossEvent.cs`).
- [ ] Psycho Fusion art: your Nova art, cropped on his face (`card_portraits/psycho_fusion.png` + `big/`).
- [ ] ⚠️ todo: loc left as TODO: non-skill move titles in `monsters.json`, the encounters' `loss` lines. Event title "An Ominous Presence" is mine — rename it if you want.
- [ ] ⚠️ todo: multiplayer untested. Each client watches the cutscene at its own pace and enters the fight when its own cutscene ends.
- [ ] Nova's Mind Melder heist: the flying cards are each player's real cards (top of draw pile, then discard, then hand), small; card backs only if a player has none.

## Batch 13 (2026-12-09): vanilla event/relic support

- [ ] Re-export the `.pck` (new keys in `events.json` and `relics.json`).
- [ ] Colorful Philosophers can offer **Indigo**: obtain Copen & Gunvolt cards (not offered while playing them, like the vanilla pools).
- [ ] Sea Glass from Orobas can roll Copen & Gunvolt: its text names "Copen & Gunvolt".
- [ ] ⚠️ todo: Sea Glass's name for them (`SEA_GLASS.STSGUNVOLTCOPEN-COPEN_GUNVOLT.title` in `relics.json`) is TODO; Shion's are "Tough Glass", "Quirky Glass", etc.
