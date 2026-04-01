# ISee Documentation

ISee is an AR-assisted driving prototype for XREAL devices. It captures camera frames, runs OpenCV-based detections, and displays in-view warnings.

## Start Here

- [Introduction](docs/introduction.md)
- [Getting Started](docs/getting-started.md)
- [AR Camera Pipeline](docs/camera-pipeline.md)
- [Detection Modules](docs/detectors.md)
- [Plane Detection](docs/plane-detection.md)
- [Popup System](docs/popup-system.md)
- [S3 Upload and Storage](docs/s3-storage.md)

## Project Scope

Core implementation scripts are in `Assets/Scripts`.

This documentation focuses on:

- camera frame acquisition and processing
- detector architecture and extension points
- UI alert behavior
- AR plane logging utilities
- cloud upload integration points

## Source Locations

- Script directory: `Assets/Scripts`
- DocFX configuration: `DocFX/docfx.json`
- Docs table of contents: `DocFX/docs/toc.yml`

For API reference generation, DocFX scans C# project files (`*.csproj`) from the repository root.
