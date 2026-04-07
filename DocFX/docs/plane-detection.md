# Plane Detection

Plane-related scripts are separate from the camera detection pipeline and rely on AR Foundation plane tracking.

## Scripts

- [`Assets/Scripts/PlaneDetection.cs`](../api/scripts/PlaneDetection.md)
- [`Assets/Scripts/PlaneDetectionLogger.cs`](../api/scripts/PlaneDetectionLogger.md)

## PlaneDetection Script

- Fetches `ARPlaneManager` in `Start`.
- In `Update`, checks whether the subsystem is running.
- Iterates `trackables` and logs detected plane IDs.

This script is useful as a baseline runtime check when validating AR plane availability.

## PlaneDetectionLogger Script

- Gets `ARPlaneManager` in `Awake`.
- Subscribes to `planesChanged` in `OnEnable`.
- Logs only newly added planes in `OnPlanesChanged`.

This event-driven pattern is usually preferred over full per-frame iteration when only change events are needed.

## Setup

1. Ensure your AR origin/session object has `ARPlaneManager`.
2. Attach one of the scripts above.
3. Enter Play Mode and confirm plane logs in the Console.
