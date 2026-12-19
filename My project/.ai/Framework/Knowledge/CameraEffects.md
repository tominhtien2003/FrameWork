<!-- FrameWork Knowledge v1 378c0f14a12778ac87db160f2a38e948d7684a7b4f2800150763ca619a23badb -->
# CameraEffects

Giữ CameraShakeHandle để Stop đúng hiệu ứng. Kiểm tra CameraAspectFitter nếu thay đổi tỷ lệ.

- CameraEffects/CameraAspectFitter.cs #238f180d9a32 CameraAspectFitter FitMode Apply CalculateScale
- CameraEffects/CameraShake.cs #2246231c1bd2 CameraShake Play Light Medium Heavy Stop StopTarget StopAll
- CameraEffects/CameraShake.md
- CameraEffects/CameraShakeHandle.cs #a1cc6a4e15c0 CameraShakeHandle Stop Equals GetHashCode
- CameraEffects/CameraShakeLateRunner.cs #ada4265ced58
- CameraEffects/CameraShakeRunner.cs #806b2cb298f0

## API contracts
- @CameraShake|rung nhẹ máy quay,máy quay rung,rung khung hình,rung màn hình,rung camera,rung máy quay,camera rung,rung nhẹ camera,giật camera|Hủy hiệu ứng của chủ cũ.
- @CameraAspectFitter|tỷ lệ camera,khung hình camera|Thử nhiều tỉ lệ màn hình.

## Test nhắc tên kiểu
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RuntimeAllocationTests.cs
