<!-- FrameWork Knowledge v1 e502ba5660449909ac45e8f723264cf60e5076b492e3d46daa8d02e40598797e -->
# Features

Dùng PrefabFactory.Generate với ActorConfig cho Player, Melee, Turret 3D. Tra WaveSpawner, ShopService, QuestService, ProductionQueue hoặc WalletService theo hành vi. Tách cấu hình TemplatePlayground khỏi dữ liệu thật.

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
- Features/InteractionService.cs #4560dd146919 InteractionService TryInteract
- Features/ProductionQueue.cs #574e81703375 CraftRecipe TryCraft ProductionQueue TryEnqueue TryCollect Save Restore
- Features/Progression.cs #90f1eb3e1d16 Progression AddXp IsUnlocked UpgradeService TryUpgrade LootTable Entry Roll
- Features/QuestService.cs #2a1d1561ac9a QuestService IsComplete TryComplete OfflineRewardService MarkDeparture TryClaim
- Features/README.md
- Features/ShopService.cs #65ec6fb7b6cb ShopService Completed TryBuy TrySell
- Features/TemplatePlayground.cs #e562a63ebf7c ITemplateGame TemplatePlayground Create ReadPreset
- Features/Tests/Editor/FrameWork.PrefabFactory.Editor.Tests.asmdef #5bb7abda9241
- Features/Tests/Editor/PrefabFactoryTests.cs #766816c6884d
- Features/WalletService.cs #0e4f911cba4c WalletService GetBalance TrySpend GetHistory Credit AchievementService IsClaimed Claim
- Features/WaveDemoItem.cs #6fc93589f07c WaveDemoItem
- Features/WaveSpawner.cs #95962a60d161 WaveSpawner StartWave Tick Clear

## API contracts
- @Combatant|sát thương,tấn công,đánh trúng,gây damage,đánh quái,hấp thụ,nhận đòn,mất máu,trừ máu,hồi máu,hồi sinh,hp,phòng thủ,chí mạng,giáp,đánh thường,health system|Heal không hồi sinh. Dùng Revive nếu đã chết.
- @Ability|kỹ năng,chiêu thức,tung chiêu,tiêu hao mana,tầm đánh,mana,skill|Kiểm tra TryCast, mana, khoảng cách và giờ trong game,đồng hồ.
- @WaveSpawner|mỗi đợt,đợt sinh,từng đợt,đợt tấn công,đợt kẻ địch,đợt tiếp theo,làn sóng,wave,đợt địch,đợt lính,đợt quái,sinh quái,quái theo đợt,quái xuất hiện|Truyền pool, vùng và seed. Tick theo thời gian game.
- @PrefabFactory|tạo prefab,prefab factory,trụ súng,cận chiến,quái cận chiến,enemy cận chiến,trụ phòng thủ|Chỉ Editor, tạo Player thụ động, Melee hoặc Turret 3D.
- @BuffService|hiệu ứng tạm thời,tăng sức mạnh,cộng dồn hiệu ứng,debuff,bùa lợi,buff|Chọn Refresh hoặc Stack và gọi Tick.
- @WalletService|vàng,xu,kim cương,tiền tệ,ví tiền,gold manager,cộng tiền,trừ tiền,coin|Dùng ID giao dịch ổn định, kiểm tra thử lại.
- @ShopService|mua đồ,mua vật phẩm,mua bằng,mua bán,shop,gian hàng,cửa hàng|Kiểm tra thiếu tiền và túi đầy.
- @LootTable|rơi đồ,rơi vật phẩm,tỉ lệ rơi,tỷ lệ rơi,rơi vàng,rớt đồ,chiến lợi phẩm,loot,ngẫu nhiên theo trọng số|Phân biệt chọn kết quả với cấp thưởng.
- @QuestService|nhiệm vụ,chuỗi nhiệm vụ,quest,nhiệm vụ chính|Tách tiến độ và nhận thưởng.
- @OfflineRewardService|offline,vắng mặt,ngoại tuyến,khi quay lại|Kiểm tra giới hạn thời gian và nhận lặp.
- @CraftRecipe|ghép,lò rèn,nguyên liệu,rèn đồ,chế tạo,ghép đồ,công thức,craft|Kiểm tra nguyên liệu và kết quả khi đầy túi.
- @ProductionQueue|sản xuất,hàng đợi sản xuất,xưởng,hàng chờ,nhà máy|Xử lý thiếu nguyên liệu và sản phẩm chưa thu.
- @Progression|thăng cấp,tăng cấp,level,lên cấp,kinh nghiệm,cấp độ,xp,level up|Kiểm tra giới hạn cấp.
- @UpgradeService|nâng cấp,cường hóa|Kiểm tra chi phí và cấp tối đa.
- @AchievementService|thành tựu,thành tích|Tách mở khóa và nhận thưởng.
- @InteractionService|tương tác,mở rương,nhặt đồ|Xác nhận mục tiêu còn hợp lệ trước khi áp dụng.

## Test nhắc tên kiểu
- Features/Tests/Editor/PrefabFactoryTests.cs
- Tests/Editor/WheelSimulationTests.cs
- Tests/Runtime/BalanceTests.cs
- Tests/Runtime/CombatInteractionTests.cs
- Tests/Runtime/DeviceBenchmarkTests.cs
- Tests/Runtime/FactoryActorTests.cs
- Tests/Runtime/QuestProductionTests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tests/Runtime/ShopProgressionTests.cs
- Tests/Runtime/TemplateTests.cs
- Tools/Common/Tests/Editor/ToolWindowSmokeTests.cs
- Tools/Installer/Tests/DependencyGraphTests.cs
- Tools/Installer/Tests/DevelopmentTests.cs
