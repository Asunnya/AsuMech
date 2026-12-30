# Dark Knight (DRK)

_✅ works · ⚠️ partial · ❌ not simulated · ➖ nothing to simulate (pure damage/heal/mitigation, or a native game button-swap)._

## Actions
| Action | ID | Status | Note |
|--------|----|:------:|------|
| Hard Slash | 3617 | ➖ | Linear combo state handled generically. |
| Syphon Strike | 3623 | ➖ | MP restore not a job gauge. |
| Unleash | 3621 | ➖ | AoE combo starter. |
| Grit | 3629 | ➖ | Tank stance. |
| Release Grit | 32068 | ➖ | |
| Unmend | 3624 | ➖ | |
| Souleater | 3632 | ✅ | +20 Blood (combo). |
| Flood of Darkness | 16466 | ✅ | Darkside gauge timer (+30s, max 60s). |
| Blood Weapon | 3625 | ⚠️ | Sub-Lv68, natively upgraded to Delirium; its own press grants nothing. |
| Shadow Wall | 3636 | ➖ | Mitigation. |
| Stalwart Soul | 16468 | ✅ | +20 Blood (combo). |
| Edge of Darkness | 16467 | ✅ | Darkside gauge timer (+30s, max 60s); consumes Dark Arts. |
| Dark Mind | 3634 | ➖ | Mitigation. |
| Living Dead | 3638 | ➖ | |
| Salted Earth | 3639 | ➖ | |
| Shadowstride | 36926 | ➖ | |
| Abyssal Drain | 3641 | ➖ | |
| Carve and Spit | 3643 | ➖ | |
| Bloodspiller | 7392 | ✅ | Spends 50 Blood (CostGauges). |
| Quietus | 7391 | ✅ | Spends 50 Blood (CostGauges). |
| Dark Missionary | 16471 | ➖ | Party mitigation. |
| Delirium | 7390 | ✅ | Delirium (3836) + Blood Weapon (742). |
| The Blackest Night | 7393 | ⚠️ | Dark Arts (752) granted on cast (sheet: on shield break); DarkArtsState gauge flag not set. |
| Flood of Shadow | 16469 | ✅ | Darkside gauge timer (+30s, max 60s); consumes Dark Arts. |
| Edge of Shadow | 16470 | ✅ | Darkside gauge timer (+30s, max 60s); consumes Dark Arts. |
| Living Shadow | 16472 | ✅ | Scorn (3837); ShadowTimer HUD not set. |
| Oblation | 25754 | ➖ | Mitigation. |
| Salt and Darkness | 25755 | ➖ | |
| Shadowbringer | 25757 | ➖ | Its Darkside gate reads the gauge timer (set). |
| Shadowed Vigil | 36927 | ➖ | Mitigation. |
| Scarlet Delirium | 36928 | ✅ | Consumes Delirium stack; route step +1 (DrkDeliriumStep). |
| Comeuppance | 36929 | ✅ | Route step 1→2. |
| Torcleaver | 36930 | ✅ | Ends route (step −2). |
| Impalement | 36931 | ✅ | Consumes Delirium stack (AoE swap). |
| Disesteem | 36932 | ✅ | Consumes Scorn (3837). |

## Traits
| Trait | Status | Note |
|-------|:------:|------|
| Enhanced Blackblood | ✅ | +10 Blood per weaponskill/spell while Blood Weapon (742) is up. |

## Role actions
Rampart, Low Blow, Provoke, Interject, Reprisal, Arm's Length, Shirk — all ➖.

## Not simulated
- **The Blackest Night Dark Arts.** Granted on cast rather than on full shield absorption, and only the status is set — the `DarkArtsState` gauge flag (HUD glow) stays dark; the status icon does show.
- **Living Shadow countdown.** The gauge's `ShadowTimer` isn't written.
