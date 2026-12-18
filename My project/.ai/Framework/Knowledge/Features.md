<!-- FrameWork Knowledge v1 9cefa122cde878cf5a0f39813ab9b8fc95577b1482e288471c9b1d0ee9c3bea3 -->
# Features

Tra WaveSpawner, ShopService, QuestService, ProductionQueue hoặc WalletService theo hành vi. Tách cấu hình TemplatePlayground khỏi dữ liệu thật.

- Features/ActionTemplates.cs #320ade857454 ActionTemplates Act Tick Draw
- Features/AssemblyInfo.cs #2c6a93d5bdca
- Features/BalanceSimulator.cs #daa1a4903a2b BalanceConfig BalanceResult BalanceSimulator Run
- Features/BuffService.cs #1cb2f48c0d0c BuffPolicy BuffKind BuffService Apply Remove Tick Dispose
- Features/Combat.cs #2c1900517f2b Combatant TakeDamage Heal Revive Ability TryCast
- Features/DeviceBenchmark.cs #16243a3439e8 DeviceBenchmark Report Percentile
- Features/EconomyTemplates.cs #976a8c3b39aa EconomyTemplates Tick Act
- Features/Editor/BalanceWindow.cs #b9c6fd6fdd6a BalanceWindow Open
- Features/Editor/FrameWork.Features.Editor.asmdef #1b95bc2bed33
- Features/Editor/WheelSimulation.cs #728ad25f92a6 WheelSimulation Draw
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
- Features/WalletService.cs #0e4f911cba4c WalletService GetBalance TrySpend GetHistory Credit AchievementService IsClaimed Claim
- Features/WaveDemoItem.cs #6fc93589f07c WaveDemoItem
- Features/WaveSpawner.cs #95962a60d161 WaveSpawner StartWave Tick Clear

## Test nhắc tên kiểu
- Tests/Editor/WheelSimulationTests.cs
- Tests/Runtime/BalanceTests.cs
- Tests/Runtime/CombatInteractionTests.cs
- Tests/Runtime/DeviceBenchmarkTests.cs
- Tests/Runtime/QuestProductionTests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tests/Runtime/ShopProgressionTests.cs
- Tests/Runtime/TemplateTests.cs
- Tools/Common/Tests/Editor/ToolWindowSmokeTests.cs
- Tools/Installer/Tests/DevelopmentTests.cs
