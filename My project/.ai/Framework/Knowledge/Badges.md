<!-- FrameWork Knowledge v1 a4aa389294a66a2af48a5f5c1f8da18c98dd2ed38244c58c26ece60e2673f1c6 -->
# Badges

Đối chiếu khóa BadgeCatalog trước khi dùng Badge.SetCount. Tránh giữ số đếm cũ khi chuyển profile.

- Badges/Badge.cs #c18465aa942c Badge Set SetCount GetCount IsActive Subscribe Reset
- Badges/BadgeCatalog.cs #2f869eafe495 BadgeCatalog CreateService GetAllKeys
- Badges/BadgeKeyAttribute.cs #74e3c8aab1ce BadgeKeyAttribute
- Badges/BadgeService.cs #4931e735bdca BadgeService Dispose GetState GetCount IsActive Set SetCount Subscribe Reset
- Badges/BadgeState.cs #918d6445da45 BadgeState
- Badges/BadgeView.cs #6974119dc9c5 BadgeDisplayMode BadgeView Bind Configure Unbind
- Badges/Generated/BadgeKeys.cs #4b14f99a4a68 BadgeKeys
- Badges/Integrations/DailyLoginBadge.cs #ccf0d812d6f7 DailyLoginBadge Refresh
- Badges/Integrations/DailyTaskBadge.cs #fbaa502fb928 DailyTaskBadge Refresh
- Badges/README.md
- Badges/Resources/BadgeCatalog.asset

## API contracts
- @BadgeService|chấm tròn,dấu chấm đỏ,dấu chấm,chấm nhỏ,dấu đỏ,chấm thông báo,báo đỏ,badge|Kiểm tra trạng thái khi hết mục có thể nhận.

## Test nhắc tên kiểu
- Tests/Runtime/FeatureViewTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RoadmapPhase2Tests.cs
- Tests/Runtime/RuntimeAllocationTests.cs
