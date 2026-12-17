# Gameplay tùy chọn

- BuffService nhận StatService. Apply số âm để giảm chỉ số, Refresh thay cường độ và thời gian, Stack giới hạn số cộng dồn. Gọi Tick với delta gameplay. Dùng Remove hoặc Dispose để tháo modifier. Không xóa modifier do buff sở hữu từ bên ngoài.
- WaveSpawner nhận ComponentPool, giới hạn số đang sống, seed. StartWave nhận số lượng, khoảng cách thời gian và Bounds. Tick trả số spawn. Khi game trả object rồi thuê lại, Clear chỉ thu hồi đúng lượt do wave tạo.
- WalletService bọc InventoryService. Mỗi giao dịch Credit cần ID ổn định duy nhất. Cùng ID khác payload bị từ chối. GetHistory(0) trả thay đổi gần nhất. Chỉ giữ 100 thay đổi. Biên nhận chống trùng không bị cắt theo lịch sử.
- AchievementService.Claim nhận ID cố định, ConditionSet, ConditionContext, mã tiền và số lượng. Không tiêu điều kiện trước khi cấp. Biên nhận là cờ đã nhận, ghi cùng số dư. Nếu túi đầy, gọi lại với điều kiện còn hợp lệ. Dùng ID mới cho mốc mới.
- Dành tiền tố fw.credit/, fw.achievement/ và fw.iap/ riêng cho receipt. Theo dõi kích thước snapshot nếu có nhiều giao dịch. PlayerPrefs cục bộ không thay thế xác thực và đối soát trên server.
- Mở Features Playground. Dữ liệu demo dùng khóa fw.features.demo.v1.

## Combat và tương tác

Tạo Combatant(maxHp, defense, mana) từ chỉ số hiện tại. TakeDamage trả HP mất thực tế, nhân đôi sát thương chí mạng trước khi trừ giáp. Heal không hồi sinh. Gọi Revive khi đã chết. Mỗi nhân vật giữ một Ability(damage, manaCost, cooldown, range) riêng cho từng kỹ năng. Truyền khoảng cách, thời gian giây tăng dần và kết quả chí mạng vào TryCast. Khi thành công, game có thể phát Feedback hoặc áp BuffService.

Một InteractionService cho mỗi người điều khiển. TryInteract nhận actor, IndicatorTarget và chỉ số action, hoặc hai vị trí, tầm, điều kiện và hành động. Dùng ConditionSet.Evaluate trong điều kiện. Dùng lại delegate khi kiểm tra thường xuyên.

## Progression, nâng cấp, cửa hàng và loot

Progression nhận các mốc XP tích lũy từ cấp 2. Lưu XP tại game. UpgradeService dùng TryCraft với item cấp chỉ tăng, không đưa item cấp vào shop. ShopService lấy giá cả gói, giới hạn, kỳ không âm từ game. Đơn bắt đầu ở 1 cho mỗi kỳ, offer và chiều mua/bán. Gửi lại cùng số khi thử lại. Completed trả số đã xử lý của kỳ hiện hành. Giá sau giảm làm tròn lên. LootTable nhận seed, số lượt bảo đảm hiếm và các Entry theo nhóm. Pity và XP trong bộ nhớ phiên.

## Quest, thưởng ngoại tuyến và sản xuất

QuestService dùng WalletService. Cấu hình prerequisite cho nhiệm vụ sau và exclusiveWith hai chiều cho hai nhánh loại trừ nhau. Kiểm tra điều kiện đồng bộ trước khi cấp.

OfflineRewardService dùng giây Unix đáng tin cậy. TryClaim khi vào game, lần đầu chỉ lưu mốc. MarkDeparture khi rời game sau lần nhận thành công. Nếu ví đầy, thử lại TryClaim trước khi ghi mốc rời. Chỉ cấp khi có mốc rời chưa sử dụng, tối đa capSeconds. Nếu game tắt đột ngột trước khi ghi mốc, không suy đoán thời gian vắng mặt.

CraftRecipe chỉ chế tạo trực tiếp nếu Seconds bằng 0. Dùng ProductionQueue cho công thức có thời gian. TryEnqueue nhận giây UTC. TryCollect trừ nguyên liệu khi nhận thành phẩm. Lưu Save() vào profile sau mỗi thay đổi, Restore khi queue rỗng. Dùng key riêng cho mỗi dây chuyền. Giữ ID phiên bản công thức cũ đến khi xử lý hết đơn.

## Mô phỏng cân bằng

Tools/FrameWork/Game Balance Simulator so sánh hai cấu hình A và B. Đặt cùng seed để tái hiện kết quả. Mỗi trận độc lập, nhân vật đầy máu và đánh trước. Mặc định 10.000 trận. Giới hạn 10 triệu lượt. Gán LuckyWheelConfig để mô phỏng theo số trận của A. Kết quả là dự báo theo mô hình, không ghi thưởng.

## Bảy mẫu chơi thử

Trong project có Features, dùng Game Generator tạo game mới. Mở Scenes/Main.unity rồi Play. Ba mẫu thời gian thực có tám chặng. Survivor bắn trước khi mục tiêu tới, Tower Defense xây và nâng tháp, Runner đổi làn. Idle Tycoon chạy hai mẻ để nâng cấp. Farming trồng rồi bán lúa. RPG luyện cấp, nhận ấn và mở kho. Merge ghép đá thành ngọc rồi đúc vương miện.

Các mẫu là vòng chơi ngắn dùng IMGUI. Cột preset trong bảng Start chọn trò chơi. num_level dành cho game mở rộng. Khóa demo có GUID riêng và được xóa khi chơi lại hoặc hủy object bình thường.
