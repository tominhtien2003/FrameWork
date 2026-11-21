# Spine Animation Base

`SpineAnimationBase` là component dùng trực tiếp hoặc kế thừa cho từng nhân vật. Dùng `SkeletonAnimation` cho nhân vật trong scene, hoặc `SkeletonGraphic` cho nhân vật trong Canvas.

## Bật module

1. Import **spine-unity 4.2** và skeleton export từ Spine Editor cùng phiên bản runtime.
2. Chọn `FrameWork.SpineAnimation.asmdef`. Thêm `spine-csharp` và `spine-unity` trong **Assembly Definition References**, rồi bấm **Apply**.
3. Trong **Project Settings > Player > Other Settings > Scripting Define Symbols**, thêm `FRAMEWORK_SPINE` cho build target cần dùng. Nếu code game có asmdef riêng, thêm reference tới `FrameWork.SpineAnimation` và chỉ biên dịch code gọi Spine trên các target đã bật module.
4. Gắn component hoặc lớp con lên nhân vật. Gán đúng một renderer và gán `SkeletonDataAsset` trên renderer.

Assembly và toàn bộ script, kể cả `using Spine;` và `using Spine.Unity;`, đều được bảo vệ bởi `FRAMEWORK_SPINE`. Khi tắt define, Unity bỏ qua module. Xem [tài liệu component spine-unity 4.2](https://esotericsoftware.com/spine-unity-main-components-4.2).

## Cách gọi từ lớp con

```csharp
using FrameWork;

public sealed class HeroSpine : SpineAnimationBase
{
    private void Start()
    {
        if (Initialize())
            PlayAnim("idle", loop: true);
    }

    public void Attack()
    {
        PlayAnim("attack", loop: false, forceRestart: true,
            onComplete: () => PlayAnim("idle", loop: true));
    }
}
```

Đổi tên animation theo skeleton của bạn.

- `Initialize()` dùng asset đã gán trên renderer. `SetSkeletonDataAsset(asset)` đổi asset lúc chạy và tự khởi tạo lại. Skin khởi đầu cấu hình trên renderer cần tồn tại trong asset thay thế, hoặc để trống.
- `SetupSkin(name)` đổi skin và reset slot về setup pose. Trả `false` nếu tên không tồn tại hoặc chưa khởi tạo.
- `PlayAnim()` dùng track 0. Gọi lại cùng clip đang phát với cùng chế độ loop sẽ dùng lại track. Clip one-shot đã hoàn tất có thể phát lại. `forceRestart` reset pose và bỏ thời gian mix.
- `onComplete` chỉ chạy khi one-shot hoàn tất. Dừng, ngắt clip, disable component hoặc đổi asset sẽ hủy callback đang chờ. Khi override `OnDisable()`, gọi `base.OnDisable()`.
- `StopAnim(true)` dừng track 0 và trả về setup pose. `Release()` gỡ callback và bỏ tham chiếu đã cache. Gọi `Initialize()` trước khi dùng lại sau `Release()`.
