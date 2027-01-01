# Optional seven-ultimate BMR reference V2 candidate

## Scope and compatibility
This read-only geometry reference reuses the same already-computed GenericAOEs active risky samples used by the public BSD BMR fork's own AI hint path. No extra ActiveAOEs evaluation, independent Draw rules, encounter timers or invented geometry. UCoB continues to use its original V1 endpoint, switch and display. The six additional duties have separate default-off V2 switches and require both Draw master and that duty's master switch and actual local-player in-combat duty scope. An older BMR lacking V2 returns no V2 frame. Never fallback to another fight's geometry. No persistent data, additional network access, automatic movement or player targeting.

Provider baseline: public tag xaiver-bmr-7.5.8.3911 at 41645ba84f6c69fdd270f415f910bd4e2b204b31. Consumer baseline: XaiverDraw 0.1.25, f4f8f97311c5b62974f5551694ca24b2effe970d. The tested modules are as follows. Native zero-based phase counts are source layouts, not a claim about named encounter phases or mechanism completeness.

| Zone | Exact module | Native phases | Source-authored floor/bounds |
|---|---|---:|---|
| 733 | UCOB | 6 | circle; legacy V1 remains actual Draw choice |
| 777 | UWU | 5 | custom polygon, circle transition |
| 887 | TEA | 4 | custom polygon |
| 968 | DSW1 | 2 | square |
| 968 | DSW2 | 7 | custom polygon, square transitions |
| 1122 | TOP | 6 | circle |
| 1238 | FRU | 4 | custom polygon with a temporary hole |
| 1363 | DMU | 5 | circle, authored Y=0.1 |

Provider accepts only a known exact module/territory and phase layout, current player/effective phase/state, and same-frame single-floor bounds. Empty or invalid snapshots clear; identity, territory, module, state, world time, bounds, plane, combat and freshness changes fail closed. No custom distance functions, arena projection layers, hidden/non-risky/inverted components, unknown shape types or non-finite/out-of-bounds primitives. An over-limit frame exports nothing. Plane source 0 is the current player-height sample; source 1 is the module's explicit bounds Y. The receiver uses a 0.5-Y cross-plugin sample discrepancy guard (display policy, not a game mechanic), and a fixed small visual Y offset. No inferred terrain clipping or safe spots.

## Native geometry
Wire endpoint XaiverBossModReborn.Draw.ReferenceV2, version 2, explicit territory/player/module/native-phase/state/plane/shape fields. Five source primitive shapes: circle, donut, cone, rectangle, cross. A rectangle with signed back retains exact native range [-back,front], e.g. TOP forward rectangle 40/-4 begins at +4 ends +40. Cross uses the native union of two perpendicular arms, drawn as a closed twelve-edge exterior; actual TEA Wormhole Sacrament, FRU Diamond Dust Frigid Needle, DSW2 Wroth Flames and TOP source definitions have this type. Existing V1 shape parsing remains unchanged. Native independent rules reserve line budget first; optional V2 renders only a complete prefix of shapes, never partial outlines. Color and opt-in remain independently recognizable.

## Boundaries
This is a broad reference transport from current BMR source, not a completed handcrafted seven-ultimate catalog or a count of 260 mechanics. It intentionally excludes assignments, safe paths, tower capacities and unsupported custom geometry, and does not guarantee a native primitive is currently emitted by every phase. No game execution or live graphical acceptance in this isolated development candidate. Source-linked producer, receiver and paired wire tests exercise synthetic native state only; Windows API/packaging and coordinated BMR/Draw builds still required before deployment. No reverse engineering or proprietary YAP DLL use.

## Source fingerprints
- `BossMod/Integrations/DrawReference.cs`: `8d1638bbf69554c51672c91af3b57809eb33939e`
- `BossMod/Integrations/IPCProvider.cs`: `435847b3d19f94bcfe910db8e6308fd2729e41ea`
- `BossMod/Encounters/BossModule.cs`: `6d67113df8338814de5793d80251b2d9b6337105`
- `BossMod/Encounters/Components/GenericAOEs.cs`: `c9a76dc1903eb41921a3c6fb91a33ca4f84b6605`
- `BossMod/Modules/Stormblood/Ultimate/UCOB/UCOB.cs`: `085f2f8fe2d9eb85ce5596bf910c75536cdb355e`
- `BossMod/Modules/Stormblood/Ultimate/UWU/UWU.cs`: `c6500c3d5105a24c8a9ca0f0fbb66ec7c7d96d52`
- `BossMod/Modules/Shadowbringers/Ultimate/TEA/TEA.cs`: `4c28a416632f608144b1e8d9b91078bbfe588cec`
- `BossMod/Modules/Endwalker/Ultimate/DSW1/DSW1.cs`: `4eec0e7fdedf58a90353b5fb8f852f7fc3f59ee8`
- `BossMod/Modules/Endwalker/Ultimate/DSW2/DSW2.cs`: `2d6192275c65b1ff1fe7c0db10f72d3e0d6eeaf2`
- `BossMod/Modules/Endwalker/Ultimate/TOP/TOP.cs`: `f8a9612e21fae8a2040482001d3730329eb4611a`
- `BossMod/Modules/Dawntrail/Ultimate/FRU/FRU.cs`: `488308af10cf536fdb2d52abde9b6c3ce39661fe`
- `BossMod/Modules/Dawntrail/Ultimate/DMU/DMU.cs`: `7bec16abbcc41dba79873248dd5d49049bb2c2dd`
