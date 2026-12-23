<!-- FrameWork Knowledge v1 56cd735beba21d7fedb1a583afd13a8c8ddc6c8919d3f11c625b857ec5633b15 -->
# UI.Widgets

- UI/Widgets/CurrencyBarWidget.cs #d25dd6b23a06 CurrencyBarWidget Bind Unbind Refresh SetValue FormatNumber
- UI/Widgets/LoadingScreenWidget.cs #3c7f0a566c76 LoadingScreenWidget Show Hide SetProgress
- UI/Widgets/SettingsPopupWidget.cs #af5baf10fb9c SettingsPopupWidget SetState

## API contracts
- @CurrencyBarWidget|~thanh tiền,hiển thị vàng,hiển thị xu,currency bar|Dùng char[] buffer (SetCharArray) không tạo string.
- @LoadingScreenWidget|màn hình tải,thanh tiến độ,loading screen|Chỉ cập nhật UI khi tiến độ thay đổi.
- @SettingsPopupWidget|popup cài đặt,tắt nhạc,tắt âm,tắt rung,settings popup|Bind qua C# event, không gắn cứng singleton.

## Test nhắc tên kiểu
- Tests/Runtime/GameplayStage2Tests.cs
