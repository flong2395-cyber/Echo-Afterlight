# EssencePower

`EssencePowerAbility` is the single runtime owner of the independent Essence resource and the
logical Seraph form. `PlayerAbilitySystem` adds it to Echo and ability id `10` is retained from
EssencePotion for save and asset compatibility.

## Runtime rules

- Confirmed `DamageableDummy` deaths publish one `Defeated` event with the killing `DamageInfo`.
  Essence is granted only when the attacker belongs to Echo, the ability is unlocked, and Seraph
  is not active. Each enemy prefab exposes `essenceReward` for balancing; the initial value is 10.
- R / gamepad left trigger activates Seraph only with 100/100 Essence and compatible player state.
- Seraph lasts at most 150 scaled gameplay seconds and drains 10% of maximum energy every 5
  scaled gameplay seconds. Paused time and hit-stop do not advance either clock.
- `PlayerHealth` routes absorbable incoming damage through `IIncomingDamageAbsorber`. Seraph
  spends energy, preserves the normal hit feedback/invulnerability/knockback path, and never
  transfers overflow from the exhausting hit into health. Explicit attempt-loss/death APIs remain
  outside this route.
- Holding S / gamepad down converts whole health units to equal energy units and never crosses
  one health or maximum energy. Shadow retains the inverse whole-unit conversion.
- `CancelForSeraph` fully ends Last Resort before Seraph begins. Last Resort refuses automatic
  activation while Seraph is active and its consumed-attempt flag is not rearmed.

## Persistence

- Save version 3 stores accumulated Essence alongside health and energy.
- Version 1 and 2 saves load Essence as zero. Ability id 10 and the original reward asset GUID are
  unchanged, so old EssencePotion unlocks and collected Resonance Chests become EssencePower.
- Seraph itself is never resumed on load. Activating it already spends Essence, so a save made
  during Seraph loads Normal with zero Essence.
- Losing an attempt or dying empties Essence and ends Seraph. Respawn therefore returns to Normal.
- Scene changes preserve the state only when the existing persistent Echo object is preserved;
  checkpoint saves use the rules above rather than reconstructing a partial transformation.

Seraph-specific animation events are exposed through `TransformationStarted` and
`SeraphStateChanged`. Until Seraph assets exist, `EchoIdleVisual` naturally uses Normal states
because Shadow is fully inactive.
