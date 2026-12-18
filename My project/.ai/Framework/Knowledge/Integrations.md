<!-- FrameWork Knowledge v1 1dc3392e24f2209ccb16e90bf39d9a25eb66aa984fcc508be51bb8420b351360 -->
# Integrations

Đối chiếu provider của PurchaseService, RewardedAds và AnalyticsService. Không coi kết quả provider giả là giao dịch thật.

- Integrations/AnalyticsService.cs #80715820a911 IAnalyticsProvider AnalyticsService Track IRemoteConfigProvider RemoteConfigService RefreshAsync
- Integrations/FrameWork.Integrations.asmdef #0cab4c728795
- Integrations/Integration Playground.unity
- Integrations/IntegrationPlayground.cs #8bd0d7438bb5 IntegrationPlayground ShowAsync VerifyAsync ConfirmAsync Track FetchAsync
- Integrations/PurchaseService.cs #58cb5441119a Purchase IStoreProvider IPurchaseLauncher PurchaseService BuyAsync ProcessAsync Dispose
- Integrations/README.md
- Integrations/RewardedAds.cs #197ace007181 IAdProvider RewardedAds ShowAsync Dispose WheelAdsBridge

## Test nhắc tên kiểu
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tools/Installer/Tests/HubTests.cs
- Tools/Installer/Tests/ReleaseTests.cs
