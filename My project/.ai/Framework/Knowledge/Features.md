<!-- FrameWork Knowledge v1 b50fd9a8a6ca874c6e63082a9353e5e03404c7d273142f279a844cd9dd63d61f -->
# Features

Dùng PrefabFactory.Generate với ActorConfig cho Player, Melee, Turret 3D. Dùng Projectile, Hitbox/Hurtbox và TriggerVolume cho 2D/3D nối IDamageable/IInteractable. Tra WaveSpawner, ShopService, QuestService, ProductionQueue hoặc WalletService theo hành vi. Tách cấu hình TemplatePlayground khỏi dữ liệu thật.

- Features/ActionTemplates.cs #320ade857454 ActionTemplates Act Tick Draw
- Features/ActorConfig.cs #605210b8ce1f ActorRole ActorConfig Error
- Features/AssemblyInfo.cs #2c6a93d5bdca
- Features/BalanceSimulator.cs #daa1a4903a2b BalanceConfig BalanceResult BalanceSimulator Run
- Features/BuffService.cs #1cb2f48c0d0c BuffPolicy BuffKind BuffService Apply Remove Tick Dispose
- Features/Combat.cs #1e803ccfa3bf Combatant TakeDamage Heal Revive Ability TryCast
- Features/DeviceBenchmark.cs #16243a3439e8 DeviceBenchmark Report Percentile
- Features/EconomyTemplates.cs #976a8c3b39aa EconomyTemplates Tick Act
- Features/Editor/BalanceWindow.cs #b9c6fd6fdd6a BalanceWindow Open
- Features/Editor/FrameWork.Features.Editor.asmdef #b202696c25ec
- Features/Editor/PrefabFactory.cs #dc1ebc9626c0 PrefabFactory Open Preview Generate PrefabReferencesAreValid
- Features/Editor/WheelSimulation.cs #728ad25f92a6 WheelSimulation Draw
- Features/FactoryActor.cs #4d4beed08624 FactoryActor Error Configure OnGet OnReturn TakeDamage
- Features/Features Playground.unity
- Features/FeaturesPlayground.cs #53592725f06f FeaturesPlayground
- Features/FrameWork.Features.asmdef #02fe1aa0543d
- Features/HitboxHurtbox.cs #747fde60d742 Hurtbox SetOwner TakeDamage Hitbox BeginSwing EndSwing
- Features/InteractionService.cs #4560dd146919 InteractionService TryInteract
- Features/ProductionQueue.cs #574e81703375 CraftRecipe TryCraft ProductionQueue TryEnqueue TryCollect Save Restore
- Features/Progression.cs #90f1eb3e1d16 Progression AddXp IsUnlocked UpgradeService TryUpgrade LootTable Entry Roll
- Features/Projectile.cs #e89077ec197b Projectile Launch OnGet OnReturn OnSpawned OnDespawned
- Features/QuestService.cs #2a1d1561ac9a QuestService IsComplete TryComplete OfflineRewardService MarkDeparture TryClaim
- Features/README.md
- Features/ShopService.cs #65ec6fb7b6cb ShopService Completed TryBuy TrySell
- Features/TemplatePlayground.cs #e562a63ebf7c ITemplateGame TemplatePlayground Create ReadPreset
- Features/Tests/Editor/FrameWork.PrefabFactory.Editor.Tests.asmdef #5bb7abda9241
- Features/Tests/Editor/PrefabFactoryTests.cs #766816c6884d
- Features/TriggerVolume.cs #0465d3e319a1 TriggerVolume SetConditionContext ResetVolume CanInteract TryInteract
- Features/WalletService.cs #0e4f911cba4c WalletService GetBalance TrySpend GetHistory Credit AchievementService IsClaimed Claim
- Features/WaveDemoItem.cs #6fc93589f07c WaveDemoItem
- Features/WaveSpawner.cs #95962a60d161 WaveSpawner StartWave Tick Clear

## API contracts
- @Combatant|~sát thương,~tấn công,đánh trúng,gây damage,đánh quái,hấp thụ,nhận đòn,mất máu,trừ máu,~hồi máu,~hồi sinh,hp,~phòng thủ,~chí mạng,giáp,đánh thường,health system,gây sát thương,nhận sát thương,~tính sát thương,đòn tấn công,tính damage,đòn đánh|Heal không hồi sinh. Dùng Revive nếu đã chết.
- @Ability|~kỹ năng,chiêu thức,tung chiêu,tiêu hao mana,tầm đánh,mana,skill|Kiểm tra TryCast, mana, khoảng cách và giờ trong game,đồng hồ.
- @WaveSpawner|~mỗi đợt,đợt sinh,từng đợt,đợt tấn công,đợt kẻ địch,đợt tiếp theo,làn sóng,wave,đợt địch,đợt lính,đợt quái,sinh quái,quái theo đợt,quái xuất hiện|Truyền pool, vùng và seed. Tick theo thời gian game.
- @PrefabFactory|tạo prefab,prefab factory,trụ súng,cận chiến,quái cận chiến,enemy cận chiến,trụ phòng thủ|Chỉ Editor, tạo Player thụ động, Melee hoặc Turret 3D.
- @BuffService|hiệu ứng tạm thời,tăng sức mạnh,cộng dồn hiệu ứng,debuff,bùa lợi,buff|Chọn Refresh hoặc Stack và gọi Tick.
- @WalletService|~vàng,~xu,~kim cương,tiền tệ,ví tiền,gold manager,cộng tiền,trừ tiền,coin,trừ n xu,cộng n xu,trừ n vàng,cộng n vàng,trừ xu,cộng xu,trừ vàng,cộng vàng|Dùng ID giao dịch ổn định, kiểm tra thử lại.
- @ShopService|mua đồ,mua vật phẩm,mua bằng,mua bán,shop,gian hàng,~cửa hàng,cửa hàng bán,mua tại cửa hàng,mở cửa hàng|Kiểm tra thiếu tiền và túi đầy.
- @LootTable|rơi đồ,rơi vật phẩm,tỉ lệ rơi,tỷ lệ rơi,rơi vàng,rớt đồ,chiến lợi phẩm,loot,ngẫu nhiên theo trọng số|Phân biệt chọn kết quả với cấp thưởng.
- @QuestService|~nhiệm vụ,chuỗi nhiệm vụ,quest,nhiệm vụ chính|Tách tiến độ và nhận thưởng.
- @OfflineRewardService|offline,~vắng mặt,~ngoại tuyến,khi quay lại,khi vắng mặt,người chơi vắng mặt,thu nhập offline,thưởng ngoại tuyến,thu nhập ngoại tuyến|Kiểm tra giới hạn thời gian và nhận lặp.
- @CraftRecipe|~ghép,lò rèn,~nguyên liệu,rèn đồ,~chế tạo,ghép đồ,công thức,craft,chế tạo vật phẩm,công thức chế tạo,ghép nguyên liệu|Kiểm tra nguyên liệu và kết quả khi đầy túi.
- @ProductionQueue|sản xuất,hàng đợi sản xuất,xưởng,hàng chờ,nhà máy|Xử lý thiếu nguyên liệu và sản phẩm chưa thu.
- @Progression|thăng cấp,tăng cấp,level,lên cấp,kinh nghiệm,~cấp độ,xp,level up,tăng cấp độ,mở cấp độ|Kiểm tra giới hạn cấp.
- @UpgradeService|nâng cấp,cường hóa|Kiểm tra chi phí và cấp tối đa.
- @AchievementService|thành tựu,thành tích|Tách mở khóa và nhận thưởng.
- @InteractionService|~tương tác,~mở rương,nhặt đồ,thực hiện tương tác,tương tác với|Xác nhận mục tiêu còn hợp lệ trước khi áp dụng.
- @Projectile|~đạn,~viên đạn,bắn đạn,đạn 2d,đạn 3d,xuyên thấu|Kế thừa PoolItem và IPoolable, trả về PoolManager khi hoàn tất.
- @Hitbox|vùng đánh,cận chiến,chém,hitbox,swing|Gọi BeginSwing/EndSwing để chống hit trùng trong một đợt.
- @Hurtbox|vùng nhận đòn,headshot,nhân sát thương,hurtbox|Chuyển tiếp DamageInfo tới IDamageable sở hữu.
- @TriggerVolume|vùng kích hoạt,cổng kích hoạt,~bẫy,checkpoint,trigger 2d,trigger 3d|Hỗ trợ ConditionSet, cooldown và oneShot.

## Test nhắc tên kiểu
- Features/Tests/Editor/PrefabFactoryTests.cs
- Tests/Editor/WheelSimulationTests.cs
- Tests/Runtime/BalanceTests.cs
- Tests/Runtime/CombatInteractionTests.cs
- Tests/Runtime/DeviceBenchmarkTests.cs
- Tests/Runtime/FactoryActorTests.cs
- Tests/Runtime/GameplayStage2Tests.cs
- Tests/Runtime/QuestProductionTests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tests/Runtime/ShopProgressionTests.cs
- Tests/Runtime/TemplateTests.cs
- Tools/Common/Tests/Editor/ToolWindowSmokeTests.cs
- Tools/Installer/Tests/DependencyGraphTests.cs
- Tools/Installer/Tests/DevelopmentTests.cs
