# HFSM

Khung máy trạng thái phân cấp C# cho gameplay và AI. Trong Unity, đặt thư mục `HFSM` cùng các file `.meta` dưới assembly `FrameWork`, rồi dùng `using FrameWork;`. Nếu script game nằm trong asmdef riêng, thêm reference `FrameWork`. Ngoài Unity, có thể dùng riêng `Hfsm.cs` và `HfsmState.cs`.

## Dùng nhanh

Đăng ký state cha trước state con. Đặt `initial: true` cho nhánh mặc định. Host gọi `Update(deltaTime)` đúng một lần mỗi frame hoặc mỗi tick.

Ví dụ dưới đây có hai trạng thái con cùng nhóm `Grounded`. Gọi `SetMoving` từ bộ điều khiển khi trạng thái di chuyển thay đổi.

```csharp
using FrameWork;
using UnityEngine;

public sealed class PlayerStateMachine : MonoBehaviour
{
    private Hfsm<PlayerStateMachine> machine;
    private readonly Grounded grounded = new Grounded();
    private readonly Idle idle = new Idle();
    private readonly Run run = new Run();

    private void Awake()
    {
        machine = new Hfsm<PlayerStateMachine>(this);
        machine.AddState(grounded);
        machine.AddState(idle, grounded, initial: true);
        machine.AddState(run, grounded);
    }

    private void OnEnable() => machine.Start(grounded);
    private void Update() => machine.Update(Time.deltaTime);
    private void OnDisable() => machine.Stop();

    public void SetMoving(bool moving)
    {
        if (moving) machine.ChangeState(run, "Move started");
        else machine.ChangeState(idle, "Move stopped");
    }

    private sealed class Grounded : HfsmState<PlayerStateMachine>
    {
        protected override void Update(Hfsm<PlayerStateMachine> machine, float deltaTime)
        {
            // Cập nhật logic chung cho cả Idle và Run.
        }
    }

    private sealed class Idle : HfsmState<PlayerStateMachine> { }

    private sealed class Run : HfsmState<PlayerStateMachine>
    {
        protected override void Enter(Hfsm<PlayerStateMachine> machine) { }
        protected override void Update(Hfsm<PlayerStateMachine> machine, float deltaTime) { }
        protected override void Exit(Hfsm<PlayerStateMachine> machine) { }
    }
}
```

## Quy tắc chuyển state

- `Start(grounded)` gọi `Enter` từ cha xuống con mặc định. `Update` cũng chạy từ cha xuống con.
- `Idle → Run` gọi `Idle.Exit` rồi `Run.Enter`. `Grounded` vẫn hoạt động. `Stop()` gọi `Exit` từ state sâu nhất lên gốc.
- Khi đổi từ callback, máy xử lý yêu cầu sau callback hoặc sau khi hoàn tất transition đang chạy. Nếu một callback đặt nhiều yêu cầu, yêu cầu cuối có hiệu lực. Khi state cha yêu cầu đổi sang nhánh khác trong `Update`, state con cũ bỏ qua tick đó.
- Dùng `CurrentState`, `PreviousState`, `LastTransitionReason`, `IsInState(state)` hoặc event `Transitioned` để debug. Event chạy sau khi nhánh đích đã vào đầy đủ.
- Gọi từ một luồng. Tạo máy và các state một lần rồi tái sử dụng. Bộ đệm đường dẫn được cấp phát ở lần `Start` đầu. Callback và code tạo chuỗi lý do động tự chịu chi phí cấp phát.
- Nếu callback ném lỗi, exception đi về host và yêu cầu đang chờ bị bỏ. `CurrentState` giữ node sâu nhất còn hoạt động, kể cả node có `Enter` vừa lỗi. Host có thể gọi `Stop()` để dọn nhánh vẫn còn hoạt động.

## Nhiều bot trong Unity

1. Thêm **Bot Tick Manager** vào một GameObject đang bật trong scene. Mặc định manager xử lý tối đa 12 lượt suy nghĩ mỗi frame. Có thể gán manager cụ thể trên từng bot nếu scene có nhiều manager.
2. Tạo script kế thừa `BotBrain<TContext>` và gắn vào prefab bot.
3. Trong `CreateContext()`, lấy những component mà state cần. Trong `ConfigureStates(machine)`, đăng ký state một lần rồi trả state ban đầu.

```csharp
using FrameWork;
using UnityEngine;

public sealed class GuardBrain : BotBrain<GuardBrain>
{
    private readonly Patrol patrol = new Patrol();
    private readonly Chase chase = new Chase();

    protected override GuardBrain CreateContext() => this;

    protected override HfsmState<GuardBrain> ConfigureStates(Hfsm<GuardBrain> machine)
    {
        machine.AddState(patrol);
        machine.AddState(chase);
        return patrol;
    }

    public void SetTarget(Transform target)
    {
        if (Machine == null) return;
        if (target != null) Machine.ChangeState(chase, "Target acquired");
        else Machine.ChangeState(patrol, "Target lost");
    }

    private sealed class Patrol : HfsmState<GuardBrain> { }

    private sealed class Chase : HfsmState<GuardBrain>
    {
        protected override void Update(Hfsm<GuardBrain> machine, float deltaTime)
        {
            // Kiểm tra mục tiêu hoặc yêu cầu cập nhật đường đi khi cần.
        }
    }
}
```

- Bot tự đăng ký khi bật và hủy đăng ký khi tắt. Pool có thể dùng `SetActive` như bình thường. HFSM và state được giữ lại giữa các lần lấy bot.
- **Think Interval** là khoảng tối thiểu giữa hai lượt suy nghĩ, tính theo giây. Có thể đặt bot gần = `0.1` và bot xa = `0.3` từ code. Giá trị `0` dùng giới hạn lượt mỗi frame. Manager chia lượt theo vòng, nên khoảng thực tế có thể dài hơn khi đông bot.
- State nhận thời gian đã trôi qua từ lượt trước. Lượt đầu tính từ lúc đăng ký. Mặc định dùng thời gian gameplay, có tùy chọn **Use Unscaled Time** nếu AI phải tiếp tục khi pause.
- Dùng component riêng để điều khiển movement qua `Update` hoặc `FixedUpdate`. Lượt AI dành cho quyết định, cảm biến và chọn đích. Sự kiện như sát thương hoặc mất mục tiêu có thể gọi `Machine.ChangeState(...)` ngay.
- Có thể đọc `BotCount` và `LastFrameTickCount` để kiểm tra giới hạn khi stress test. Với bot chuyển sang scene khác, gọi `SetTickManager` để gắn với manager mới.



## Theo dõi chuyển trạng thái

Gọi machine.EnableHistory(32) trước Start. Mở Tools > FrameWork > HFSM Monitor để xem trạng thái và lý do chuyển. GetHistory(0) là bản ghi mới nhất. HistoryCount giới hạn số bản ghi đọc được. Gọi EnableHistory(0) để tắt và xóa lịch sử. Mặc định tắt. Bộ đệm vòng chỉ cấp phát khi cấu hình.
