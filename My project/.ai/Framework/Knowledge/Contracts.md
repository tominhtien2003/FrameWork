<!-- FrameWork Knowledge v1 e836c7449a0ee22abb721a80eef67d08c838e9ae39748c8604fc3756ae37c6b1 -->
# Contracts

Dùng ITimeSource (UnityTimeSource/ManualTimeSource), IGameRandom (SeededGameRandom), IDamageable, IInteractable và IPoolable trong FrameWork.Core để dùng chung 2D/3D và test deterministic.

- Contracts/FrameWork.Core.asmref #ad425709b8a7
- Contracts/IDamageable.cs #f30f83c06fb3 DamageInfo IDamageable
- Contracts/IGameRandom.cs #2241a0b94eaa IGameRandom SeededGameRandom Reset NextUInt64 NextInt NextFloat Range Chance
- Contracts/IInteractable.cs #572e55f6ebb3 InteractionContext IInteractable IPoolable
- Contracts/ITimeSource.cs #940e3b8c40da ITimeSource UnityTimeSource ManualTimeSource Advance SetUtcNow

## API contracts
- @ITimeSource|nguồn thời gian,giờ utc,time source,manual time|Dùng ManualTimeSource cho mô phỏng và unit test.
- @IGameRandom|ngẫu nhiên có seed,seeded random,deterministic random|Dùng SeededGameRandom thay UnityEngine.Random khi cần replay/test.
- @IDamageable|nhận sát thương,máu chung,damageable,damage info|Truyền DamageInfo bằng in để tránh copy/boxing.
- @IInteractable|tương tác chung,interactable,interaction context|Dùng chung cho 2D/3D với TriggerVolume hoặc Indicator.

## Test nhắc tên kiểu
- Tests/Runtime/CoreBaseStage1Tests.cs
- Tests/Runtime/GameplayStage2Tests.cs
