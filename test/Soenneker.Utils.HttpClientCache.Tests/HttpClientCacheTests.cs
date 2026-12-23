using System;
using System.Net.Http;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Tests.Unit;

namespace Soenneker.Utils.HttpClientCache.Tests;

public class HttpClientCacheTests : UnitTest
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Concurrent_clients_with_shared_and_custom_transports_are_disposed(bool asyncDispose, CancellationToken cancellationToken)
    {
        var cache = new HttpClientCache();
        var clients = new HttpClient[48];
        try
        {
            await Parallel.ForAsync(0, clients.Length, cancellationToken, async (index, token) =>
            {
                string id = index.ToString();
                clients[index] = index % 3 == 0
                    ? await cache.Get(id, token)
                    : await cache.Get(id, index, static i => new HttpClientOptions
                    {
                        MaxConnectionsPerServer = i % 3 == 1 ? 40 : 8,
                        Timeout = TimeSpan.FromSeconds(i + 1)
                    }, token);
            });
        }
        finally
        {
            if (asyncDispose)
                await cache.DisposeAsync();
            else
                cache.Dispose();
        }

        foreach (HttpClient client in clients)
        {
            Action cancel = client.CancelPendingRequests;
            cancel.Should().Throw<ObjectDisposedException>();
        }
    }

    [Test]
    public void Synchronous_state_is_used_only_when_creating_the_client(CancellationToken cancellationToken)
    {
        using Abstract.IHttpClientCache cache = new HttpClientCache();
        HttpClient first = cache.GetSyncWithState("state", 17, static seconds => new HttpClientOptions
        {
            Timeout = TimeSpan.FromSeconds(seconds)
        }, cancellationToken);

        first.Timeout.Should().Be(TimeSpan.FromSeconds(17));
        cache.GetSyncWithState("state", 31, static HttpClientOptions? (_) => throw new InvalidOperationException(), cancellationToken)
             .Should().BeSameAs(first);

        cache.RemoveSync("state");
        HttpClient second = cache.GetSyncWithState("state", 23, static seconds =>
            new ValueTask<HttpClientOptions?>(new HttpClientOptions { Timeout = TimeSpan.FromSeconds(seconds) }), cancellationToken);
        second.Should().NotBeSameAs(first);
        second.Timeout.Should().Be(TimeSpan.FromSeconds(23));

        HttpClient third = cache.GetSyncWithState("token", 41, static (seconds, token) =>
        {
            token.ThrowIfCancellationRequested();
            return new ValueTask<HttpClientOptions?>(new HttpClientOptions { Timeout = TimeSpan.FromSeconds(seconds) });
        }, cancellationToken);
        third.Timeout.Should().Be(TimeSpan.FromSeconds(41));
    }

    [Test]
    public async Task StatefulAndSyncFactoriesRunOnlyOnMiss(CancellationToken cancellationToken)
    {
        await using var cache = new HttpClientCache();
        var calls = 0;
        var options = new HttpClientOptions();
        HttpClient first = await cache.Get("state", options, state =>
        {
            calls++;
            return state;
        }, cancellationToken);
        HttpClient second = cache.GetSync("state", () =>
        {
            calls++;
            return options;
        }, cancellationToken);

        second.Should().BeSameAs(first);
        calls.Should().Be(1);
        HttpClient other = cache.GetSync("sync", () =>
        {
            calls++;
            return options;
        }, cancellationToken);
        other.Should().NotBeSameAs(first);
        calls.Should().Be(2);
    }

    [Test]
    public async Task FailedClientConfigurationDisposesOwnedPipeline(CancellationToken cancellationToken)
    {
        await using var cache = new HttpClientCache();
        var handler = new StubHandler();
        Func<Task> create = async () => await cache.Get("failure", () => new HttpClientOptions
        {
            DelegatingHandlerFactories = [() => handler],
            ModifyClient = static _ => ValueTask.FromException(new InvalidOperationException("configuration failed"))
        }, cancellationToken);

        await create.Should().ThrowAsync<InvalidOperationException>();
        handler.Disposed.Should().BeTrue();
    }

    [Test]
    public async Task FailedHandlerConfigurationDisposesPrimaryHandler(CancellationToken cancellationToken)
    {
        await using var cache = new HttpClientCache();
        SocketsHttpHandler? captured = null;
        Func<Task> create = async () => await cache.Get("primary", () => new HttpClientOptions
        {
            ModifyPrimaryHandler = handler =>
            {
                captured = handler;
                throw new InvalidOperationException("configuration failed");
            }
        }, cancellationToken);

        await create.Should().ThrowAsync<InvalidOperationException>();
        Action mutate = () => captured!.UseCookies = false;
        mutate.Should().Throw<ObjectDisposedException>();
    }

    [Test]
    public async ValueTask Get_should_not_be_null_with_null_parameters(CancellationToken cancellationToken)
    {
        var httpClientCache = new HttpClientCache();

        HttpClient httpClient = await httpClientCache.Get("test", cancellationToken: cancellationToken);

        httpClient.Should().NotBeNull();
    }

    [Test]
    public async ValueTask Get_should_not_be_null_with_parameters(CancellationToken cancellationToken)
    {
        var httpClientCache = new HttpClientCache();


        HttpClient httpClient = await httpClientCache.Get("test", static () => new HttpClientOptions
        {
            Timeout = TimeSpan.FromMinutes(10)
        }, cancellationToken);
        httpClient.Should().NotBeNull();
    }

    [Test]
    public async ValueTask Get_with_modifications_should_persist_in_cache(CancellationToken cancellationToken)
    {
        var httpClientCache = new HttpClientCache();

        HttpClient httpClient1 = await httpClientCache.Get("test", static () => new HttpClientOptions
        {
            Timeout = TimeSpan.FromMinutes(10)
        }, cancellationToken);
        httpClient1.Timeout = TimeSpan.FromMinutes(1);

        HttpClient httpClient2 = await httpClientCache.Get("test", static () => new HttpClientOptions
        {
            Timeout = TimeSpan.FromMinutes(10)
        }, cancellationToken);
        httpClient2.Timeout.TotalMinutes.Should().Be(1);
    }

    [Test]
    public async ValueTask Get_should_compose_delegating_handler_pipeline(CancellationToken cancellationToken)
    {
        var httpClientCache = new HttpClientCache();
        var handler = new StubHandler();
        bool primaryHandlerModified = false;

        HttpClient client = await httpClientCache.Get("pipeline", () => new HttpClientOptions
        {
            DelegatingHandlerFactories = [() => handler],
            PooledConnectionLifetime = TimeSpan.FromMinutes(3),
            ModifyPrimaryHandler = primaryHandler =>
            {
                primaryHandlerModified = true;
                primaryHandler.UseProxy = false;
            }
        }, cancellationToken);

        using HttpResponseMessage response = await client.GetAsync("https://example.test", cancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        handler.Called.Should().BeTrue();
        handler.InnerHandler.Should().BeOfType<SocketsHttpHandler>()
               .Which.PooledConnectionLifetime.Should().Be(TimeSpan.FromMinutes(3));
        primaryHandlerModified.Should().BeTrue();
        ((SocketsHttpHandler)handler.InnerHandler).UseProxy.Should().BeFalse();
        ((SocketsHttpHandler)handler.InnerHandler).UseCookies.Should().BeFalse();

        await httpClientCache.Remove("pipeline");
        handler.Disposed.Should().BeTrue();
    }

    private sealed class StubHandler : DelegatingHandler
    {
        public bool Called { get; private set; }
        public bool Disposed { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Called = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted));
        }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }

    [Test]
    public async System.Threading.Tasks.Task Cache_keys_are_unpadded_unique_base64url()
    {
        string key = HttpClientCacheKey.Create();
        await Assert.That(key.Length).IsEqualTo(22);
        await Assert.That(System.Buffers.Text.Base64Url.DecodeFromChars(key).Length).IsEqualTo(16);
        await Assert.That(key == HttpClientCacheKey.Create()).IsFalse();
    }
}
