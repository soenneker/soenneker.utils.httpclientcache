using System;
using System.Buffers.Text;

namespace Soenneker.Utils.HttpClientCache;

/// <summary>Creates opaque keys for isolating HTTP client cache entries.</summary>
public static class HttpClientCacheKey
{
    /// <summary>Returns a new URL-safe, unpadded identifier for a client or cache key prefix.</summary>
    public static string Create()
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        return Base64Url.EncodeToString(bytes);
    }
}
