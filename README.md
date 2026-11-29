# Squad Rush / Iron Gate

3D Hybrid-Casual Gate Shooter (Unity 6 URP, Portrait 9:16, Android & iOS).

## Status
- [x] **Phase 1**: folder structure, `GameManager` state machine, generic `ObjectPooler`, `SquadController` (auto-run + drag + spiral formation + centralized auto-fire), `SoldierUnit`, `Bullet`
- [ ] Phase 2: Gates, Weapon Barrels, `WeaponDataSO`, army merging (>35)
- [ ] Phase 3: Enemies, Boss, `LevelDataSO`, `LevelGenerator`
- [ ] Phase 4: Save, economy, upgrades, win streak, UI
- [ ] Phase 5: Ads / IAP / Analytics service interfaces

## Setup
See [SETUP_PHASE1.md](SETUP_PHASE1.md).

## Structure
```
Assets/_Project/
  Scripts/Core      GameManager, PointerInput, CameraFollow, IDamageable
  Scripts/Pooling   ObjectPooler, PooledObject, IPoolable
  Scripts/Player    SquadController, SoldierUnit, Bullet
  Scripts/Level     (Phase 2–3)
  Scripts/Enemies   (Phase 3)
  Scripts/Services  (Phase 5)
  Scripts/UI        (Phase 4)
  Scripts/Dev       TargetDummy (test only)
  Scripts/Editor    SquadRushSetup (Tools → Squad Rush → Build Test Scene)
  Prefabs/ Materials/ ScriptableObjects/ Scenes/
```

## Rules
- No `Instantiate`/`Destroy` during gameplay: everything goes through `ObjectPooler`.
- Units have no `Update()`; `SquadController` ticks them in one loop.
- Bullets use SphereCast (no Rigidbody/Collider).
