<!-- FrameWork Knowledge v1 c3943ef1e36c98fb8f8601e852170f60bc3f0acfe5f3b1dde0528a3170c23f6a -->
# SpineAnimation

Kiểm tra runtime Spine và define FRAMEWORK_SPINE trước khi dùng SpineAnimationBase. Xác định đúng SkeletonAnimation hay SkeletonGraphic.

- SpineAnimation/FrameWork.SpineAnimation.asmdef #f01419b305b9
- SpineAnimation/README.md
- SpineAnimation/SpineAnimationBase.cs #094222bb4cfb SpineAnimationBase Initialize SetSkeletonDataAsset SetupSkin PlayAnim StopAnim Release

## API contracts
- @SpineAnimationBase|spine,hoạt ảnh xương|Cần Spine và define FRAMEWORK_SPINE. Chưa có backend thì dừng ở WAIT.
