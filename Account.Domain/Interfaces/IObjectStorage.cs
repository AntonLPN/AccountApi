namespace Account.Domain.Interfaces;

public interface IObjectStorage
{
    // Create
    Task UploadAsync(
        string bucketName,
        string objectKey,
        Stream content,
        long contentLength,
        string contentType,
        CancellationToken cancellationToken);

    // Read
    Task<StoredObjectResult?> GetAsync(
        string bucketName,
        string objectKey,
        CancellationToken cancellationToken);

    Task<bool> ExistsAsync(
        string bucketName,
        string objectKey,
        CancellationToken cancellationToken);

    // Update (перезапись по тому же ключу)
    Task UpdateAsync(
        string bucketName,
        string objectKey,
        Stream content,
        long contentLength,
        string contentType,
        CancellationToken cancellationToken);

    // Delete
    Task DeleteAsync(
        string bucketName,
        string objectKey,
        CancellationToken cancellationToken);
}

public sealed record StoredObjectResult(
    Stream Content,
    string ContentType,
    long ContentLength,
    DateTime? LastModifiedUtc);