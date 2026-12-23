using System;
using System.Collections.Generic;
using System.Linq;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        static partial void AddRecipes(Dictionary<string, string> docs, string[] installed)
        {
            var lines = new List<string>
            {
                "# Gameplay Blueprints (AI-Ready)",
                "",
                "Dùng làm mẫu lắp ráp chuẩn khi tạo game mới hoặc thêm tính năng từ FrameWork. " +
                "Luôn kiểm tra `Performance Contract` trước khi bàn giao."
            };
            var paths = Catalog();

            void Recipe(string title, string group, string flow, string perf, string game, params string[] sources)
            {
                if (!Resolve(group).All(installed.Contains)) return;
                lines.Add("\n## " + title);
                lines.Add("- **Flow:** " + flow);
                lines.Add("- **Performance Contract:** " + perf);
                lines.Add("- **Game implements:** " + game);
                lines.Add("- **Sources:**");
                foreach (string file in sources)
                {
                    var path = paths.FirstOrDefault(p => p.EndsWith("/" + file + ".cs", StringComparison.Ordinal));
                    if (path != null) lines.Add("  - " + path);
                }
            }

            Recipe("App Skeleton (GameFlow + Input)", "Core",
                "Gắn GameFlowService vào GameBootstrap. Tạo IInputReader (UnityInputReader hoặc ManualInputReader) theo InputProfile phù hợp (Pointer / TapDragSwipe / Joystick). Điều phối Boot -> Menu -> LoadLevel -> Countdown -> Playing -> Pause -> Win/Lose -> Revive -> NextLevel.",
                "0 byte GC trong GameFlowController.Tick và IInputReader.Poll. Không tạo Update() rời rạc để quản lý state màn chơi.",
                "scene đích, điều kiện thắng/thua, UI từng màn và liên kết VirtualMove từ joystick UI.",
                "GameBootstrap", "GameFlowController", "GameFlowService", "IInputReader", "UnityInputReader");

            Recipe("Save Unification (ISaveContributor + Migration)", "Foundation",
                "Mọi module economy/meta implement ISaveContributor với SaveKey và SaveVersion riêng. Đăng ký vào một SaveContributorHost gắn SaveService (hoặc IKeyValueStore/PlayerPrefs cho game nhỏ) kèm SaveMigrationPipeline.",
                "Chỉ Serialize/Capture tại checkpoint hoặc AutoSaveAsync. Không ghi đĩa mỗi frame. Không dùng hậu tố .__ver cho key nghiệp vụ.",
                "schema payload từng module, các bước migration v1->v2->v3 và khóa profile.",
                "SaveService", "ISaveContributor", "SaveContributorHost", "SaveMigrationPipeline", "IKeyValueStore");

            Recipe("2D Character Movement & Targeting", "Gameplay",
                "Gắn MovementController kèm Steering2DMovement (mặt phẳng XY, tự dùng Rigidbody2D nếu có). Dùng TargetScanner ở chế độ TargetScanPhysics.Physics2D để tìm mục tiêu theo range, teamMask và line of sight.",
                "Warmup TargetScanner trước combat. Không dùng GetComponent trong Update. Tái sử dụng buffer ScanNonAlloc.",
                "sprite/animation, tốc độ, AI chọn mục tiêu và hành động tấn công.",
                "MovementController", "Steering2DMovement", "TargetScanner", "Hfsm");

            Recipe("Projectile & Melee Combat (2D/3D)", "Features",
                "Đạn dùng Projectile (kế thừa PoolItem, IPoolable) truyền DamageInfo tới IDamageable/Hurtbox. Đòn cận chiến dùng Hitbox.BeginSwing/EndSwing chống hit trùng bằng HashSet<IDamageable>.",
                "Thuê/trả Projectile qua PoolManager, tuyệt đối không Instantiate/Destroy mỗi lần bắn. Cache Transform.",
                "prefab đạn, sát thương, cooldown, VFX/Feedback khi trúng.",
                "IDamageable", "PoolManager", "Projectile", "HitboxHurtbox", "Cooldown", "Feedback");

            Recipe("Trigger Volume & Interactable", "Features",
                "Gắn TriggerVolume (2D/3D) nối IInteractable, ConditionSet (tùy chọn), cooldown và oneShot. Tương thích với IndicatorTarget hoặc gọi trực tiếp TryInteract.",
                "Dùng layer mask để lọc ngay ở physics. Tái sử dụng ConditionContext.",
                "hành động khi kích hoạt (mở cửa, nhặt quà, checkpoint, vùng sát thương).",
                "IInteractable", "TriggerVolume", "ConditionSet", "IndicatorTarget");

            Recipe("UI Widgets (Currency / Loading / Settings)", "Base",
                "Bind CurrencyBarWidget qua Func<long> hoặc SetValue, LoadingScreenWidget theo SceneService.Progress, và SettingsPopupWidget qua event Music/SFX/Haptics tới AudioManager/HapticManager.",
                "CurrencyBarWidget dùng char[] buffer (SetCharArray) không tạo string. Chỉ cập nhật UI khi giá trị thay đổi.",
                "prefab giao diện theo theme game, icon tiền tệ và nguồn dữ liệu.",
                "CurrencyBarWidget", "LoadingScreenWidget", "SettingsPopupWidget", "AudioManager", "HapticManager");

            Recipe("Enemy", "Features",
                "Thuê PoolItem, khởi tạo StatService và BuffService riêng. HFSM chọn mục tiêu bằng TargetScanner rồi điều khiển MovementController. Khi chết, dọn buff và trả object.",
                "Không để modifier/buff rò rỉ giữa các lượt thuê pool. Dùng CreatePreplaced nếu biết trước trần số lượng.",
                "state, sát thương, dữ liệu quái và quy tắc rơi đồ.",
                "FeaturesPlayground", "GameplayPlayground", "Hfsm", "TargetScanner");

            Recipe("Shop", "Integrations",
                "Dùng WalletService trên cùng InventoryService. PurchaseService xác minh giao dịch qua provider và chỉ xác nhận sau khi ghi ví.",
                "Giữ ID giao dịch ổn định, không cấp thưởng hai lần khi retry/recover.",
                "catalog, backend xác minh, giá và giao diện.",
                "IntegrationPlayground", "PurchaseService", "WalletService");

            Recipe("Survival", "Features",
                "WaveSpawner dùng pool. Cập nhật SpatialGrid khi quái đi lại và xóa khi despawn. Dọn modifier trước khi thuê lại.",
                "Giới hạn maxAlive và dùng SpatialGrid thay vì quét O(N^2) toàn bộ quái.",
                "lịch wave, độ khó và điều kiện thắng.",
                "FeaturesPlayground", "GameplayPlayground", "WaveSpawner");

            Recipe("Building", "Base",
                "PlacementController kiểm tra footprint trước khi đặt. Lưu ID, ô và hướng xoay qua PlacementLayout. Kiểm tra lại ô khi tải.",
                "Dùng TryReserveCurrent khi kết hợp pool với parent inactive.",
                "giá, hoàn tiền và lưu layout.",
                "ObjectPlacementPlayground", "PlacementController", "PlacementLayout");

            Recipe("Daily Reward", "Base",
                "DailyLoginManager cung cấp IRewardSource. RewardService xử lý journal vào InventoryService. Khôi phục phần thưởng dở dang trước khi nhận tiếp.",
                "Dành SaveKey riêng cho từng manager và giữ hậu tố .pending/.sequence.",
                "lịch quà, khóa lưu riêng và UI.",
                "RewardPlayground", "RewardService", "DailyLoginManager");

            docs["GAMEPLAY_RECIPES.md"] = string.Join("\n", lines);
        }
    }
}
