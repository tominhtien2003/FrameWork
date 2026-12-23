using System;

namespace FrameWork.Installer
{
    public enum GameGenrePresetId
    {
        CasualPuzzle,
        ActionSurvivor,
        TowerDefense,
        IdleTycoon,
        RpgMeta
    }

    public sealed class GameGenrePreset
    {
        public GameGenrePresetId Id { get; }
        public string DisplayName { get; }
        public string Summary { get; }
        public string[] RequiredGroups { get; }
        public string DefaultInputProfile { get; }
        public string[] RecommendedBlueprints { get; }
        public string[] RecommendedWidgets { get; }

        public GameGenrePreset(
            GameGenrePresetId id,
            string displayName,
            string summary,
            string[] requiredGroups,
            string defaultInputProfile,
            string[] recommendedBlueprints,
            string[] recommendedWidgets)
        {
            Id = id;
            DisplayName = displayName;
            Summary = summary;
            RequiredGroups = requiredGroups;
            DefaultInputProfile = defaultInputProfile;
            RecommendedBlueprints = recommendedBlueprints;
            RecommendedWidgets = recommendedWidgets;
        }
    }

    /// <summary>
    /// Danh mục preset theo thể loại game để Hub và AI chọn nhanh bộ module,
    /// InputProfile, Blueprint và Widget phù hợp ngay từ đầu dự án.
    /// </summary>
    public static class GenrePresets
    {
        public static readonly GameGenrePreset[] All =
        {
            new GameGenrePreset(
                GameGenrePresetId.CasualPuzzle,
                "Casual / Puzzle",
                "Game màn chơi ngắn, chạm/kéo/vuốt, lưu tiến độ gọn nhẹ.",
                new[] { "Core", "Gameplay", "Foundation", "Base" },
                "TapDragSwipe",
                new[] { "App Skeleton (GameFlow + Input)", "Save Unification (ISaveContributor + Migration)", "UI Widgets (Currency / Loading / Settings)", "Daily Reward" },
                new[] { "CurrencyBarWidget", "LoadingScreenWidget", "SettingsPopupWidget" }),

            new GameGenrePreset(
                GameGenrePresetId.ActionSurvivor,
                "Action / Survivor (2D/3D)",
                "Di chuyển joystick, đợt quái, đạn/va chạm, pooling cao.",
                new[] { "Core", "Gameplay", "Foundation", "Base", "Features" },
                "Joystick",
                new[] { "App Skeleton (GameFlow + Input)", "2D Character Movement & Targeting", "Projectile & Melee Combat (2D/3D)", "Survival", "Enemy" },
                new[] { "CurrencyBarWidget", "LoadingScreenWidget", "SettingsPopupWidget" }),

            new GameGenrePreset(
                GameGenrePresetId.TowerDefense,
                "Tower Defense / Strategy",
                "Đặt công trình trên lưới, wave spawner, target scanner và đạn.",
                new[] { "Core", "Gameplay", "Foundation", "Base", "Features" },
                "Pointer",
                new[] { "App Skeleton (GameFlow + Input)", "Building", "Survival", "Projectile & Melee Combat (2D/3D)" },
                new[] { "CurrencyBarWidget", "LoadingScreenWidget", "SettingsPopupWidget" }),

            new GameGenrePreset(
                GameGenrePresetId.IdleTycoon,
                "Idle / Tycoon",
                "Kinh tế, offline reward, sản xuất, nâng cấp và save/IAP.",
                new[] { "Core", "Gameplay", "Foundation", "Base", "Features", "Integrations" },
                "Pointer",
                new[] { "App Skeleton (GameFlow + Input)", "Save Unification (ISaveContributor + Migration)", "Shop", "Daily Reward" },
                new[] { "CurrencyBarWidget", "LoadingScreenWidget", "SettingsPopupWidget" }),

            new GameGenrePreset(
                GameGenrePresetId.RpgMeta,
                "RPG / Meta Live-Ops",
                "Chỉ số, túi đồ, quest, combat, trigger volume, shop và cloud save.",
                new[] { "Core", "Gameplay", "Foundation", "Base", "Features", "Integrations" },
                "Joystick",
                new[] { "App Skeleton (GameFlow + Input)", "Save Unification (ISaveContributor + Migration)", "Projectile & Melee Combat (2D/3D)", "Trigger Volume & Interactable", "Shop", "Daily Reward" },
                new[] { "CurrencyBarWidget", "LoadingScreenWidget", "SettingsPopupWidget" })
        };

        public static GameGenrePreset Get(GameGenrePresetId id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            throw new ArgumentOutOfRangeException(nameof(id));
        }
    }
}
