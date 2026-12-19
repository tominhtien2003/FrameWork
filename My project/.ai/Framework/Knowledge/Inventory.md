<!-- FrameWork Knowledge v1 450e1c5278dd66a2f12c94ed50a84f9f92ef23223738718c2bf3b06da3a3ddc4 -->
# Inventory

Tra InventoryService.ContainsDefinition và giới hạn túi trước khi cấp. Kiểm tra biên nhận khi thử lại.

- Inventory/Equipment.cs #347495ab1555 ItemInstance Damage Equipment Get TryEquip Unequip
- Inventory/InventoryService.cs #614004a811f7 InventoryService GetHistory HasReceipt ContainsDefinition GetAmount TryAdd TrySpend TryCraft LastOfflineUtc TryCreditOffline LastExchange TryExchange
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
