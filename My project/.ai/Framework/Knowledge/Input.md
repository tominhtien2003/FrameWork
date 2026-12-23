<!-- FrameWork Knowledge v1 73fd3efe276d16875a972efee3a162313cfcd26c21ec0d2c7cf5d6b0a544a5ea -->
# Input

Dùng IInputReader (UnityInputReader/ManualInputReader) với InputProfile (Pointer, TapDragSwipe, Joystick). Gán VirtualMove từ UI joystick.

- Input/FrameWork.Core.asmref #ad425709b8a7
- Input/IInputReader.cs #dfe783c9d61c InputProfile SwipeDirection PointerSample SwipeEvent InputSnapshot IInputReader
- Input/UnityInputReader.cs #71f6a8eb6900 UnityInputReader ResetState Poll ManualInputReader SetNext

## API contracts
- @UnityInputReader|đọc input,chạm màn hình,vuốt,kéo thả,joystick,bàn phím,input reader,swipe,tap,drag,virtual joystick|Chọn InputProfile phù hợp (Pointer/TapDragSwipe/Joystick) và dùng ManualInputReader khi test.

## Test nhắc tên kiểu
- Tests/Runtime/CoreBaseStage1Tests.cs
