using NUnit.Framework;

namespace ISeeNUnit;

public class S3ScriptTests
{
    [Test]
    public void S3Integration_ContainsLifecycleHooksForStartupAndFrameUpdates()
    {
        var src = ScriptTestHelpers.ReadScript("S3Integration.cs");
        ScriptTestHelpers.AssertContains(src,
            "void Start()",
            "void Update()",
            "CognitoAWSCredentials");
    }

    [Test]
    public void S3Uploader_ConstructsSigV4CanonicalRequestAndAuthorizationHeader()
    {
        var src = ScriptTestHelpers.ReadScript("S3Uploader.cs");
        ScriptTestHelpers.AssertContains(src,
            "canonicalRequest =",
            "stringToSign =",
            "Authorization",
            "GetSignatureKey(secKey, dateStamp, region, \"s3\")");
    }

    [Test]
    public void S3Uploader_HasHashAndHmacHelpersForSigV4()
    {
        var src = ScriptTestHelpers.ReadScript("S3Uploader.cs");
        ScriptTestHelpers.AssertContains(src,
            "string HashSHA256(byte[] data)",
            "byte[] HmacSHA256(byte[] key, string data)",
            "string ToHexString(byte[] data)");
    }
}

