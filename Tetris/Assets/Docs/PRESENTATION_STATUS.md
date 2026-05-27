# Prototype Presentation Status

## In-Game Presentation

### Temporary

These are temporary implementation assets or temporary visual delivery methods for the current playable prototype:

- Arena background, walls, and center line are runtime-generated placeholders.
- All block disc sprites are runtime-generated circle sprites.
- All shape visuals are runtime-generated tetromino-style pattern sprites based on block shape data.
- Attack and health labels currently use runtime-created `TextMesh` numeric labels without `ATK` / `HP` prefixes.
- The aiming line is a runtime `LineRenderer` placeholder.
- Current hit feedback is limited to motion and HP number changes; no formal VFX or animation set is in place yet.
- Pre-round selection panel, round result panel, final result panel, and the damage bar chart all use runtime IMGUI temporary UI.
- Current map differentiation is still temporary prototype presentation: name, summary, palette, and spawn spread are already different, but fixed map elements and formal layout art are not in place yet.
- Current movement tuning is still prototype tuning and may continue to change for feel.
- Block colors, shadow layers, and shape scale are still prototype presentation tuning rather than final shipped art.
- The lineup selection screen is still temporary IMGUI prototype UI, but now uses a larger fixed 3x3 graphical grid with a fixed bottom confirm button.
- The combat event panel is temporary debug-style feedback used to verify hits, effects, and synergies during prototype development.
- The per-piece status text above blocks (`ACT/RDY/DOT/LOCK/SAFE`) is also temporary prototype feedback for development and verification.
- Current map elements and layouts are runtime-generated prototype content rather than final Prefab-authored maps.
- A temporary Unity Editor prefab-generation workflow is now in place for maps and map elements, with a runtime registry path via `Resources/MapPrefabRegistry`; the editor now auto-generates missing prefab assets on load.
- The HUD now also exposes whether the current map is coming from the prefab registry or from the built-in fallback dataset.
- The lobby and first-time guide are currently implemented as temporary IMGUI prototype UI in the main scene.
- The first-time guide is currently remembered via local PlayerPrefs in prototype form.
- The round-history side panel is temporary prototype UI used to make the best-of-five match easier to read.
- The lobby now also includes a manual "view guide" entry so the tutorial can be reopened after the first run.

### Formal Direction Already Locked

These are treated as the formal structural direction and should be preserved when replacing temporary visuals:

- Block presentation uses a layered structure: `BaseDisc` + `PieceVisual` + stat labels.
- Team identity is communicated from the base disc layer.
- Shape recognition is communicated from the upper visual layer instead of collider silhouette.
- Attack and health remain visible directly under the block during battle.
- The project should continue to avoid shipping plain single-color circles as final in-game presentation.
- Match flow should continue to preserve the rule sequence: priority selection -> first-turn/map allocation -> round result -> match result.
- During a single action, enemy HP loss should be attributed to the currently launched attacker, not to whichever side happens to have higher instantaneous collision speed.
- Piece shapes should stay inside the circular base disc instead of visually overflowing beyond it.

## Current Scope

- Current prototype scope now covers a playable best-of-five match slice with pre-round choice flow.
- Current prototype also includes a first pass of single-block effects and fixed synergy rules.
- Current prototype now includes pre-battle 9-pick-3 lineup selection and lineup reveal before battle.
- Current prototype now includes a temporary event feed to help validate combat effects and synergies.
- Current prototype now includes temporary per-piece status markers to show action readiness and ongoing effects.
- Current prototype now includes runtime versions of pillars, spike pillars, vortexes, speed zones, bounce walls, black holes, slow zones, ice zones, and breakable walls across all 10 maps.
- Current prototype now also includes authoring components and editor tooling for map prefabs, spawn points, and map-element prefabs.
- Current prototype now includes a minimum lobby and first-time guide flow before entering round setup.
- Current prototype now includes a visible round-history feed across the match.
- It is not yet the final art delivery for the game.
- Any later formal art replacement should swap visuals without breaking gameplay code, hierarchy, or readable combat UI.
