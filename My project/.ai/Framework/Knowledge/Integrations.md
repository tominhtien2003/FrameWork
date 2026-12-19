<!-- FrameWork Knowledge v1 3b15be0ea5af66632c3aa192c490e4cb8f004f2ca93b31a570845801e6f80b62 -->
# Integrations

Đối chiếu provider của PurchaseService, RewardedAds và AnalyticsService. Không coi kết quả provider giả là giao dịch thật.

- Integrations/AnalyticsService.cs #80715820a911 IAnalyticsProvider AnalyticsService Track IRemoteConfigProvider RemoteConfigService RefreshAsync
- Integrations/FrameWork.Integrations.asmdef #0cab4c728795
- Integrations/Integration Playground.unity
- Integrations/IntegrationPlayground.cs #8bd0d7438bb5 IntegrationPlayground ShowAsync VerifyAsync ConfirmAsync Track FetchAsync
- Integrations/PurchaseService.cs #58cb5441119a Purchase IStoreProvider IPurchaseLauncher PurchaseService BuyAsync ProcessAsync Dispose
- Integrations/README.md
- Integrations/RewardedAds.cs #197ace007181 IAdProvider RewardedAds ShowAsync Dispose WheelAdsBridge

## API contracts
- @RewardedAds|quảng cáo,video thưởng,xem video,xem quảng cáo,quảng cáo thưởng,quảng cáo có thưởng,rewarded ads|Kiểm tra hủy, callback trùng và provider.
- @PurchaseService|mua gói,giao dịch cửa hàng,mua trong ứng dụng,mua bằng tiền thật,khôi phục giao dịch,hóa đơn,iap|Kiểm tra xác nhận và giao dịch lặp bằng sandbox.
- @AnalyticsService|thống kê,theo dõi sự kiện,thống kê lượt,ghi log sự kiện,gửi sự kiện,ghi nhận sự kiện,analytics|Kiểm tra provider, tránh dữ liệu cá nhân.
- @RemoteConfigService|remote config,cấu hình từ xa|Dự phòng khi offline.

## Test nhắc tên kiểu
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tools/Installer/Tests/HubTests.cs
- Tools/Installer/Tests/ReleaseTests.cs
