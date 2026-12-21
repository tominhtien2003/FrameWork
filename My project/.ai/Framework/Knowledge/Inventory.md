<!-- FrameWork Knowledge v1 075d9380a3e4d5305664a60ab0e0f0ff4a1bb0103aea1bc09f416f9965960843 -->
# Inventory

Tra InventoryService.ContainsDefinition và giới hạn túi trước khi cấp. Kiểm tra biên nhận khi thử lại.

- Inventory/Equipment.cs #347495ab1555 ItemInstance Damage Equipment Get TryEquip Unequip
- Inventory/InventoryService.cs #e890939f28e5 InventoryService GetHistory HasReceipt ContainsDefinition GetAmount TryAdd TrySpend TryCraft LastOfflineUtc TryCreditOffline LastExchange TryExchange
- Inventory/README.md

## API contracts
- @InventoryService|túi,ngăn,hết chỗ,bình thuốc,ngăn chứa,túi đồ,kho chứa,ô đồ,nhặt vật phẩm,ba lô,balo,túi đầy,kho đầy,ô trống,kho vật phẩm,xếp chồng,gộp chồng,vật phẩm,ngăn đồ,hành trang|Kiểm tra giới hạn và kết quả trước khi ghi nhận.
- @Equipment|khi mặc,khi tháo,mặc giáp,tháo đồ,trang bị,vũ khí|Kiểm tra slot và instance.

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/QuestProductionTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RewardPlaygroundTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tests/Runtime/ShopProgressionTests.cs
