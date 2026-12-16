# Melody Android — gameplay reference, 2026-12-16

Sources: vidIQ completed analyses of https://www.youtube.com/watch?v=CeibuM_5_K4 and https://www.youtube.com/watch?v=zw-33zrXsrQ. These are automated video summaries, not verified frame captures.

## Observations
- First-person bar exploration, framed pictures, gramophone, deck menu, dialogue and tutorial toast (A 00:35–03:24; B 00:00–02:39).
- Three-glass selection, inspect/check, change, view hand, lock in, pour, drink, intoxication update and reaction (A 03:24–05:18; B 02:40–04:30). Player loses on exceeding limit; opponent releases a soul on defeat.
- HUD: score/bottles top center, player meter left, opponent meter right, round/hand information upper right; bottom action controls. Exact coordinates require frame verification.
- Exploration between rounds grants cards and passives; paintings, spirits, gramophone and keys (A 06:20–11:36, 24:26–34:00). Reported cards: Check, Double-Fist, Cool Off. Reported modifiers: Double, Sudden Death, Trick Tax, Water Chaser. Exact formulas not established.
- Later levels escalate difficulty and unlock endings. Summaries disagree on true-ending labels and progression counts; do not treat these as verified.

## Implementation decisions (proposed, not observations)
- Preserve original blue-haired Melody design; use approved Kathleen CC0 VRM as base, preserve humanoid skeleton and expressions, adapt hair/clips/outfit. Keep source and license provenance.
- Landscape both directions, safe-area HUD, touch movement and drag camera, interact button, pause and deck panels. Separate exploration and match state machines.
- Implement deterministic match rules with explicit card effects, modifiers, save progression, and original narrative/ending assets. Do not invent reference formulas as facts.
- Mobile target: 30 FPS baseline, baked lighting where practical, limited dynamic lights, compressed textures, pooled effects. Profile on actual Android device.

## Acceptance
- Real rigged character imported and visible in Unity, idle/drink/reaction animations and facial expressions verified.
- Exploration, tutorial, match, card use, win/loss, progression and save/load playable end to end.
- Both landscape rotations, no clipped HUD, touch controls and pause tested.
- Rule tests pass; actual Unity scene screenshots and device performance recorded. No paid cloud build without approval.
