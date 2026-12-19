<!-- FrameWork Knowledge v1 949a99c78e1efc4b6a0ee8a7936b5e8e926b36e68f080c7b7391beff687260d7 -->
# Commands

Chờ Task của CommandQueue.Enqueue để nhận lỗi từng lệnh. Phân biệt với WhenIdleAsync chờ hàng đợi rảnh.

- Commands/CommandQueue.cs #7181d769598f CommandQueue Enqueue WhenIdleAsync ClearPending CancelAll Dispose
- Commands/FrameWork.Core.asmref #07575c1f291a
- Commands/README.md

## API contracts
- @CommandQueue|xếp hàng lệnh,hàng đợi hành động,thực hiện lần lượt|Kiểm tra lỗi giữa chuỗi.

## Test nhắc tên kiểu
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RuntimeAllocationTests.cs
