Trace canvas scale, anchors, pivot and layout ownership before changing offsets. For FrameWork check UI.Setup, MobileSafeArea and CanvasScalerFitter. Apply insets once. Let decorative backgrounds bleed while controls stay inside safe bounds.

Test the narrowest and widest supported aspects with long localized labels and the largest counter. Check cutouts and orientation changes where supported. Verify touch area independently of icon size, overlap with joystick zones, scroll gestures and invisible raycast blockers.
