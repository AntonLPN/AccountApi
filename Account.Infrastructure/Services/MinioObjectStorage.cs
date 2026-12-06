using System.Collections.Concurrent;
using Account.Domain.Interfaces;
using Account.Infrastructure.Configuration;
using Ardalis.GuardClauses;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;

namespace Account.Infrastructure.Services;

public sealed class MinioObjectStorage(
    IMinioClient client,
    IOptions<ObjectStorageOptions> options) : IObjectStorage
{
    private readonly ObjectStorageOptions _options = options.Value;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> BucketLocks = new();
    private static readonly ConcurrentDictionary<string, bool> EnsuredBuckets = new();

    public async Task UploadAsync(
        string bucketName,
        string objectKey,
        Stream content,
        long contentLength,
        string contentType,
        CancellationToken cancellationToken)
    {
        Guard.Against.NullOrEmpty(bucketName, nameof(bucketName));
        Guard.Against.NullOrEmpty(objectKey, nameof(objectKey));
        Guard.Against.Null(content, nameof(content));
        Guard.Against.Default(contentLength, nameof(contentLength));
        Guard.Against.NullOrEmpty(contentType, nameof(contentType));
        
        await EnsureBucketAsync(bucketName, cancellationToken);

        if (content.CanSeek && content.Position > 0)
            content.Position = 0;

        var args = new PutObjectArgs()
            .WithBucket(bucketName)
            .WithObject(objectKey)
            .WithStreamData(content)
            .WithObjectSize(contentLength)
            .WithContentType(contentType);

        await client.PutObjectAsync(args, cancellationToken);
    }

    public async Task<StoredObjectResult?> GetAsync(
        string bucketName,
        string objectKey,
        CancellationToken cancellationToken)
    {
        var bucket = string.IsNullOrWhiteSpace(bucketName) ? _options.DefaultBucket : bucketName;

        try
        {
            var stat = await client.StatObjectAsync(
                new StatObjectArgs().WithBucket(bucket).WithObject(objectKey),
                cancellationToken);

            var memoryStream =
                new MemoryStream(capacity: stat.Size > 0 && stat.Size < 10_000_000 ? (int)stat.Size : 65536);

            try
            {
                var getArgs = new GetObjectArgs()
                    .WithBucket(bucket)
                    .WithObject(objectKey)
                    .WithCallbackStream(stream => stream.CopyTo(memoryStream));

                await client.GetObjectAsync(getArgs, cancellationToken);
                memoryStream.Position = 0;

                var contentType = string.IsNullOrWhiteSpace(stat.ContentType)
                    ? "application/octet-stream"
                    : stat.ContentType;

                return new StoredObjectResult(
                    memoryStream,
                    contentType,
                    memoryStream.Length,
                    stat.LastModified);
            }
            catch
            {
                await memoryStream.DisposeAsync();
                throw;
            }
        }
        catch (ObjectNotFoundException)
        {
            return null;
        }
    }

    public async Task<bool> ExistsAsync(
        string bucketName,
        string objectKey,
        CancellationToken cancellationToken)
    {
        var bucket = string.IsNullOrWhiteSpace(bucketName) ? _options.DefaultBucket : bucketName;

        try
        {
            await client.StatObjectAsync(
                new StatObjectArgs().WithBucket(bucket).WithObject(objectKey),
                cancellationToken);
            return true;
        }
        catch (ObjectNotFoundException)
        {
            return false;
        }
    }

    public Task UpdateAsync(
        string bucketName,
        string objectKey,
        Stream content,
        long contentLength,
        string contentType,
        CancellationToken cancellationToken)
    {
        // В S3-хранилищах обновление содержимого объекта выполняется перезаписью (PutObject)
        return UploadAsync(bucketName, objectKey, content, contentLength, contentType, cancellationToken);
    }

    public async Task DeleteAsync(
        string bucketName,
        string objectKey,
        CancellationToken cancellationToken)
    {
        var bucket = string.IsNullOrWhiteSpace(bucketName) ? _options.DefaultBucket : bucketName;

        try
        {
            await client.RemoveObjectAsync(
                new RemoveObjectArgs().WithBucket(bucket).WithObject(objectKey),
                cancellationToken);
        }
        catch (ObjectNotFoundException)
        {
            // Уже отсутствует — идемпотентно игнорируем
        }
    }

    private async Task EnsureBucketAsync(string bucket, CancellationToken cancellationToken)
    {
        if (EnsuredBuckets.ContainsKey(bucket))
            return;

        var semaphore = BucketLocks.GetOrAdd(bucket, static _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        try
        {
            if (EnsuredBuckets.ContainsKey(bucket))
                return;

            var exists = await client.BucketExistsAsync(
                new BucketExistsArgs().WithBucket(bucket),
                cancellationToken);

            if (!exists)
            {
                await client.MakeBucketAsync(
                    new MakeBucketArgs().WithBucket(bucket),
                    cancellationToken);
            }

            EnsuredBuckets[bucket] = true;
        }
        finally
        {
            semaphore.Release();
        }
    }
}