<!-- FrameWork Knowledge v1 12e14e0cc28e94fc2581715ff11232972fce3c913d3af59bd1c20163ef093011 -->
# EventBus

Lưu EventSubscription<TEvent> và Dispose khi ngừng nghe. Sự kiện phải là struct triển khai IGameEvent.

- EventBus/EventBus.cs #954f2c737e60 EventBus Subscribe Unsubscribe Publish Clear ClearAll GetSubscriberCount
- EventBus/EventBusDelegates.cs #014cd231589b GameEventHandler
- EventBus/EventBusRegistry.cs #c47d9103b922 Register ClearAll
- EventBus/EventChannel.cs #c9ebb39cfe21 Subscribe Unsubscribe Publish Clear
- EventBus/EventSubscription.cs #ed94413284cb EventSubscription Dispose
- EventBus/IEventChannel.cs #435aa093ac44
- EventBus/IGameEvent.cs #d24133f30a86 IGameEvent
