<!-- FrameWork Knowledge v1 7952164c8dd0ab8e037bf428ae298e59611749e870cbefdedf582fde0fb05346 -->
# UI

Tra UIManager, UIService và UI/Widgets (CurrencyBarWidget, LoadingScreenWidget, SettingsPopupWidget) trước khi mở UIView hoặc UIPopup. Kiểm tra transition và callback khi đóng. Khi thiết kế hoặc rà UX, dùng unity-game-uiux nếu có.

- UI/BGNotìy.png
- UI/ButtonPrefabCustom.prefab
- UI/NotifyMess.prefab
- UI/UIAnimationRunner.cs #22adda663580
- UI/UIButtonCustom.cs #536d525e50d0 ApplyEffectType UIButtonCustom OnPointerDown OnPointerEnter OnPointerUp OnPointerExit
- UI/UIFade.cs #58c9f6202004 UIFade FadeIn FadeOut Transition TransitionRoutine
- UI/UIFadeTransition.cs #b8011a119750 UIFadeTransition PlayShow PlayHide
- UI/UIFallbackEasing.cs #c09a5993e626 UIFallbackEase
- UI/UIManager.cs #edf0bb4a80ba UIManager PopupRequest Initialize CollectChildViews Unregister TryGet Get Show Hide
- UI/UINotify.cs #ba871535c1d5 UINotify Notify Enqueue
- UI/UINotifyMess.cs #2763b64e0bd7 UINotifyMess
- UI/UIPopup.cs #6b98688e9354 UIPopup RequestClose
- UI/UIScaleMotion.cs #0cac5b5a1615 UIScaleMotion Show Hide ShowImmediate HideImmediate SetVisible RefreshShownScale
- UI/UIScaleTransition.cs #c7e6b219f2f0 UIScaleTransition PlayShow PlayHide SnapShown SnapHidden Stop
- UI/UIService.cs #c150f04cc7f0 UIService TryGet Get Show Hide
- UI/UISlideMotion.cs #9f0fa3104561 UISlideEdge UISlideDistanceMode UISlideMotion Show Hide ShowImmediate HideImmediate SetVisible RefreshShownPosition
- UI/UISlideTransition.cs #f8c3618f719e UISlideTransition PlayShow PlayHide SnapShown SnapHidden Stop
- UI/UIState.cs #5ec41e576a2a UIState PopupOpenMode
- UI/UITransition.cs #322af1c8de2f UITransition Stop PlayShow PlayHide SnapShown SnapHidden
- UI/UIView.cs #0825afd88698 UIView Show Hide
- UI.FloatingText.md
- UI.RewardFly.md
- UI.Setup.md
- UI.Tools.md
- UI.Wheel Lucky.md
- UI.Widgets.md
