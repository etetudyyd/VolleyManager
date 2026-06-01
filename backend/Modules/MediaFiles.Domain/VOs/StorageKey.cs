using System.Text.Json.Serialization;
using CSharpFunctionalExtensions;
using SharedKernel;

namespace MediaFiles.Domain.VOs;

public sealed record StorageKey
{
    public string Bucket { get; }
    public string Key { get; }
    public string Prefix { get; }
    public string Value { get; }
    public string FullPath { get; }

    [JsonConstructor]
    public StorageKey(string bucket, string key, string prefix, string value, string fullPath)
    {
        Bucket = bucket;
        Key = key;
        Prefix = prefix;
        Value = value;
        FullPath = fullPath;
    }

    private StorageKey(string bucket, string key, string prefix)
    {
        Bucket = bucket;
        Key = key;
        Prefix = prefix;
        Value = string.IsNullOrEmpty(Prefix) ? Key : $"{Prefix}/{Key}";
        FullPath = $"{Bucket}/{Value}";
    }

    public static Result<StorageKey, Error> Create(string bucket, string? prefix, string key)
    {
        if(string.IsNullOrWhiteSpace(bucket))
            return GeneralErrors.ValueIsInvalid("bucket");

        Result<string, Error> normalizedKeyResult = NormalizeSegment(key);
        if (normalizedKeyResult.IsFailure)
            return normalizedKeyResult.Error;

        Result<string, Error> normalizedPrefixResult = NormalizePrefix(prefix);
        if (normalizedPrefixResult.IsFailure)
            return normalizedPrefixResult.Error;

        return new StorageKey(bucket.Trim(), normalizedKeyResult.Value, normalizedPrefixResult.Value);
    }

    public Result<StorageKey, Error> AppendSegment(string value)
    {
        Result<string, Error> normalizedValueResult = NormalizeSegment(value);
        if (normalizedValueResult.IsFailure)
            return normalizedValueResult.Error;

        var appendedStorageKeyResult = Create(Bucket, Prefix, $"{Key}/{normalizedValueResult.Value}");
        if (appendedStorageKeyResult.IsFailure)
            return appendedStorageKeyResult.Error;

        return appendedStorageKeyResult.Value;
    }

    private static Result<string, Error> NormalizePrefix(string? prefix)
    {
        if(string.IsNullOrWhiteSpace(prefix))
            return string.Empty;

        string[] parts = prefix.Trim().Replace('\\', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        List<string> normalizedParts = [];

        foreach (string part in parts)
        {
            Result<string, Error> normalizedPart = NormalizeSegment(part);
            if(normalizedPart.IsFailure)
                return normalizedPart.Error;

            if(!string.IsNullOrWhiteSpace(normalizedPart.Value))
                normalizedParts.Add(normalizedPart.Value);
        }

        return string.Join('/', normalizedParts);
    }

    private static Result<string, Error> NormalizeSegment(string? value)
    {
        if(string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string trimmed = value.Trim();

        if (trimmed.Contains('/', StringComparison.Ordinal) || trimmed.Contains('\\', StringComparison.Ordinal))
            return GeneralErrors.ValueIsInvalid("key");

        return trimmed;
    }
}