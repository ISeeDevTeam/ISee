# S3 Upload and Storage

Cloud upload scripts are located in [`Assets/Scripts/S3Uploader.cs`](../api/scripts/S3Uploader.md) and [`Assets/Scripts/S3Integration.cs`](../api/scripts/S3Integration.md).

## S3Uploader

`S3Uploader` implements a direct upload path with temporary Cognito credentials:

1. Calls Cognito `GetId`.
2. Calls Cognito `GetCredentialsForIdentity`.
3. Signs an S3 `PUT` request with SigV4.
4. Uploads a screenshot file and reports status via `statusText`.

Inspector fields:

- `identityPoolId`
- `region`
- `bucketName`
- `statusText`

Public entry point:

- `UploadScreenshot(string filePath)`

## S3Integration

[`S3Integration.cs`](../api/scripts/S3Integration.md) currently contains scaffolded/commented setup code and no active runtime behavior.

## Security and Operations Notes

- Do not hardcode production secrets in source files.
- Use least-privilege IAM policies for the identity pool role.
- Validate CORS and bucket policies for mobile uploads.
- Prefer environment-specific configuration assets over editing script constants.
