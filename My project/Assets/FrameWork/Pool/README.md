# Pool

- Trong `ReturnAll`, `Get` trả null và `TryGet` trả false kể cả khi callback yêu cầu thuê lại. Khi dọn xong có thể thuê bình thường.
- `ForEachActive` chỉ thăm các lượt thuê còn hiệu lực từ đầu vòng duyệt. Item đã trả rồi thuê lại sẽ được xử lý ở lượt sau.

ComponentPool<T> tạo initialSize khi khởi tạo. Warmup(32) tạo đủ 32 slot, không tạo thêm 32 slot mỗi lần gọi. Capacity giới hạn số slot.

- Gọi ScheduleWarmup(64, 4) để tạo tối đa bốn slot mỗi tick cho tới khi đạt 64. PoolManager tự gọi UpdateAutoReturns(Time.time). Pool độc lập cần gọi phương thức này mỗi frame. ScheduleWarmup(0) hủy phần khởi tạo còn chờ.
- PeakActive ghi số lượng dùng đồng thời cao nhất. ExhaustionCount đếm lần không lấy được slot rảnh, kể cả khi ReuseOldest tìm được object thay thế. ResetStatistics() bắt đầu đo lại từ số active hiện tại.
- Bật WarnOnExhaustion để cảnh báo lần đầu cả khi dùng TryGet. Chọn ReturnNull cho gameplay cần giữ object đang dùng. Chỉ dùng ReuseOldest cho hiệu ứng có thể ngắt.
