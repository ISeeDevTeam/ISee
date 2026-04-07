# Popup System

UI notifications are managed by [`Assets/Scripts/PopupController.cs`](../api/scripts/PopupController.md).

## Purpose

`PopupController` provides:

- animated show and hide behavior
- optional auto-show after a delay
- optional dynamic background sizing to text
- optional canvas clamping and anchor-based placement
- helper methods to avoid repeated popup spam (`ShowIfNotVisible`)

## Detector Integration

Detector scripts can hold a `PopupController` reference and call:

- `Show(message)` when a detection first appears
- `ShowIfNotVisible(message)` for non-overlapping notifications

This pattern is used in [`HaarCascadeDetectorBase.cs`](../api/scripts/HaarCascadeDetectorBase.md) and [`FaceDetectorDNN.cs`](../api/scripts/FaceDetectorDNN.md).

## Key Configuration Areas

- **Timings**: `visibleTime`, `fadeDuration`, `showDuration`
- **Placement**: `anchorMode`, `anchorOffset`, `forceToCanvas`, `clampToCanvas`
- **Sizing**: `autoSizeBackground`, `paddingX`, `paddingY`, `maxTextWidth`
- **Auto-show**: `autoShowAfterRunning`, `autoShowDelay`, `autoShowMessage`

## Notes

[`PopupController.cs`](../api/scripts/PopupController.md) is large and combines animation, placement, and dynamic layout logic. If maintenance becomes difficult, consider splitting this into smaller UI components (animation, layout, trigger policy).
