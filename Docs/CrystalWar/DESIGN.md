# Crystal War: design

Owner order 2026-11-28 (sprint CW1, Heartshard Siege). This page is the design the whole Crystal War arc is built
against. Sprint CW1 builds the first three keeps; later sprints add the rest (section 8). Every name here is invented.

Nothing on this page has been run in Unity. It describes what the code is meant to do; what was actually checked is in
`Docs/CrystalWar/STATUS.md` and `Docs/CrystalWar/CW1_HEARTSHARD_SIEGE.md`.

## 1. Canon

When the Heart of the Crystal Manor broke, eight lesser shards were dug out of the city by the eight syndicates. Each
syndicate built a keep around its Heartshard, and the shard is the source of that syndicate's signature power.

The Third Eye is the Manor's key, so Malik can siphon an echo of a Heartshard and carry it home. At the Hearthspire core
he infuses the echo as a Strain: a lasting variation of one power. The syndicate keeps its shard. Siphoning takes an
echo, it does not steal the shard.

The story missions, the endings and every saved id stay exactly as they are. The war sits beside the story; it never
blocks or changes a story mission.

## 2. Families

Each Heartshard belongs to one of four families. The family decides the Resonance mark its power leaves and the gun
element it matches.

| Family | Mark | Gun element |
|---|---|---|
| Ember | Kindled | Ember |
| Storm | Stormlit | Volt |
| Void | Unmoored | Void |
| Glass | Glassbound | Frost |

## 3. The eight keeps

| Syndicate | Family | Signature power | Strain | What the Strain does |
|---|---|---|---|---|
| Ember Court | Ember | Ember Chain | Chainflare | A burst on a Kindled target throws Kindled onto the two nearest enemies. |
| Static Saints | Storm | Static Lance | Overclock | A burst on a Stormlit target refunds 30 percent of the crystal bar. |
| Brass Tower Union | Void | Gravity Well | Event Horizon | A burst on an Unmoored target becomes a three second singularity that drags enemies in, then throws them. |
| Glass Jury | Glass | Glass Sight | Mirrorskin | Glassbound enemies pass 20 percent of the damage they take to allies within 6 m. |
| Quartz Kings | Ember | Quartz Ward | Flarequartz | Hits the ward absorbs answer with a burning shard that leaves Kindled. |
| Roof Oni | Storm | Roc Call | Twin Roc | A second strike on the nearest marked target. |
| Mirage Lotus | Void | Mirage Step | Afterimage | A decoy that draws fire, then bursts and leaves Unmoored. |
| Canal Choir | Glass | Canal Mend | Tidemend | Also heals the active Bond and leaves Glassbound within 8 m. |

Sprint CW1 builds the first three: the Ember Court keep Cinderhall, the Static Saints keep Staticfane and the Brass Tower
Union keep Anchorhold. All eight Strain ids are reserved from the start, so saves never need a rename.

## 4. The siege

A siege has five beats.

1. **Scout.** Each keep shows on the map and the minimap. Coming close raises the alert: a banner names the keep, the
   garrison wakes and the HUD shows the ward and the pylons.
2. **Breach.** Fight in through the gate. The garrison is the syndicate's own crew (riflemen, rushers, heavies,
   marksmen, an engineer), one champion captain and turrets on the walls.
3. **Overload the ward.** A dome of crystal light covers the Heartshard. Three or four ward pylons in the courtyard feed
   it. Each pylon has its own health and a glowing weak point. When the last pylon falls, the dome shatters.
4. **Siphon.** Stand in the shard ring around the Heartshard. The siphon takes 75 seconds of standing in the ring. It
   pauses when Malik steps out and never resets. Waves of the syndicate's crew come at him while he channels; their
   drops are reduced, so the channel cannot be farmed.
5. **Claim or Shatter.** When the siphon is full, a panel pauses the game like a shop and asks for the choice.
   - **Claim**: the keep flies Malik's colours (banners and a beacon in his colour, a tinted mark on the map). It pays
     tribute every in-game day in the game's existing money and materials, stored at the keep. The syndicate comes back
     for it later: one counterattack on the War Clock.
   - **Shatter**: one large loot burst, a large reputation loss with that syndicate and a gain with its rival. The keep
     rebuilds after seven in-game days.

Either way, the first siphon of each keep grants its Strain echo and one guaranteed loot gun. The echo is carried home
and infused at the Hearthspire core. Infused Strains go into the Resonator's two sockets; only socketed Strains act.

A failed or abandoned siege costs nothing: walk away and the ward returns after ten minutes away.

The war opens in Free Roam at once and in the story after the prologue.

## 5. The wave director

The waves follow a pacing loop: build up, a short peak of 3 to 5 seconds, a fade, then a relax of 30 to 45 seconds
before the next build up. The director estimates how hard the fight is from the damage Malik takes and the kills near
him, and spends a threat budget: a base, times the city tier, times the keep level, times a party multiplier that stays
at 1 until co-op. It never spawns past the body cap of the current graphics quality.

## 6. Fairness, in every mode

- Nothing earned is ever taken: Strains, levels and Bonds stay.
- A loss costs at most 25 percent of the tribute stored at that place.
- Every attack is announced, at least two in-game hours ahead.
- An aftershock ward of one in-game day follows any attack, so attacks never chain.
- No attack starts during a story mission or during another siege.
- Enemies scale with gear score and city tier inside the quality caps.

## 7. Multiplayer boundary

Every rule lives in a deterministic book with request methods and seeded randomness. A view only displays; it never
writes state. `Docs/BUILD_02I_MULTIPLAYER_BOUNDARY.md` stays the rule book. Nothing in this arc is networked.

## 8. Later sprints

| Sprint | What it adds |
|---|---|
| CW2 | The other five keeps, all eight Strains, six Fusions (a burst where the gun's family differs from the mark's) and the full Resonator |
| CW3 | Working Hearthspire modules and Shatter Nights |
| CW4 | Bonds with crystal hearts and Link Strikes |
| CW5 | Gunfeel |
| CW6 | The War Clock with syndicates fighting each other |
| Later | Co-op |
