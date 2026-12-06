namespace Account.Infrastructure.Configuration;

public class ObjectStorageOptions
{
    public const string SectionName = "ObjectStorage";
    
    public string Endpoint { get; init; } = "127.0.0.1:9000";
    public string AccessKey { get; init; } = string.Empty;
    public string SecretKey { get; init; } = string.Empty;
    public bool UseSsl { get; init; }
    public string DefaultBucket { get; init; } = "account-avatars";
}