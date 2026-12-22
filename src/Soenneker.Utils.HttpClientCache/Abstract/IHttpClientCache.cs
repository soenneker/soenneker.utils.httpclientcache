using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Dtos.HttpClientOptions;

namespace Soenneker.Utils.HttpClientCache.Abstract;

/// <summary>
/// Provides lazily created, reusable HTTP clients keyed by application-defined identifiers.
/// </summary>
public interface IHttpClientCache : IAsyncDisposable, IDisposable
{
    /// <summary>
    /// Retrieves an <see cref="HttpClient"/> with default options.
    /// </summary>
    /// <param name="id">The cache key</param>
    /// <param name="cancellationToken"></param>
    /// <returns>The an <see cref="HttpClient"/> with default options.</returns>
    ValueTask<HttpClient> Get(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <see cref="HttpClient"/> using an asynchronous factory to provide <see cref="HttpClientOptions"/>.
    /// Factory is only invoked if the client doesn't exist in the cache.
    /// </summary>
    /// <param name="id">The cache key</param>
    /// <param name="optionsFactory">An asynchronous delegate that returns the options</param>
    /// <param name="cancellationToken"></param>
    /// <returns>The an <see cref="HttpClient"/> using an asynchronous factory to provide <see cref="HttpClientOptions"/>. Factory is only invoked if the client doesn't exist in the cache.</returns>
    ValueTask<HttpClient> Get(string id, Func<CancellationToken, ValueTask<HttpClientOptions?>> optionsFactory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <see cref="HttpClient"/> using a synchronous factory to provide <see cref="HttpClientOptions"/>.
    /// Factory is only invoked if the client doesn't exist in the cache.
    /// </summary>
    /// <param name="id">The cache key</param>
    /// <param name="optionsFactory">A synchronous delegate that returns the options</param>
    /// <param name="cancellationToken"></param>
    /// <returns>The an <see cref="HttpClient"/> using a synchronous factory to provide <see cref="HttpClientOptions"/>. Factory is only invoked if the client doesn't exist in the cache.</returns>
    ValueTask<HttpClient> Get(string id, Func<HttpClientOptions?> optionsFactory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <see cref="HttpClient"/> using an asynchronous factory to provide <see cref="HttpClientOptions"/>.
    /// Factory is only invoked if the client doesn't exist in the cache.
    /// </summary>
    /// <param name="id">The cache key</param>
    /// <param name="optionsFactory">An asynchronous delegate that returns the options</param>
    /// <param name="cancellationToken"></param>
    /// <returns>The an <see cref="HttpClient"/> using an asynchronous factory to provide <see cref="HttpClientOptions"/>. Factory is only invoked if the client doesn't exist in the cache.</returns>
    ValueTask<HttpClient> Get(string id, Func<ValueTask<HttpClientOptions?>> optionsFactory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <see cref="HttpClient"/> with default options synchronously.
    /// </summary>
    /// <param name="id">The cache key</param>
    /// <param name="cancellationToken"></param>
    /// <returns>The an <see cref="HttpClient"/> with default options synchronously.</returns>
    HttpClient GetSync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <see cref="HttpClient"/> using an asynchronous factory to provide <see cref="HttpClientOptions"/> synchronously.
    /// Factory is only invoked if the client doesn't exist in the cache.
    /// </summary>
    /// <param name="id">The cache key</param>
    /// <param name="optionsFactory">An asynchronous delegate that returns the options</param>
    /// <param name="cancellationToken"></param>
    /// <returns>The an <see cref="HttpClient"/> using an asynchronous factory to provide <see cref="HttpClientOptions"/> synchronously. Factory is only invoked if the client doesn't exist in the cache.</returns>
    HttpClient GetSync(string id, Func<CancellationToken, ValueTask<HttpClientOptions?>> optionsFactory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <see cref="HttpClient"/> using a synchronous factory to provide <see cref="HttpClientOptions"/> synchronously.
    /// Factory is only invoked if the client doesn't exist in the cache.
    /// </summary>
    /// <param name="id">The cache key</param>
    /// <param name="optionsFactory">A synchronous delegate that returns the options</param>
    /// <param name="cancellationToken"></param>
    /// <returns>The an <see cref="HttpClient"/> using a synchronous factory to provide <see cref="HttpClientOptions"/> synchronously. Factory is only invoked if the client doesn't exist in the cache.</returns>
    HttpClient GetSync(string id, Func<HttpClientOptions?> optionsFactory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a configured and ready-to-use synchronous instance of <see cref="HttpClient"/> associated with the
    /// specified identifier.
    /// </summary>
    /// <remarks>This method blocks until the client is fully configured and available. If the options factory
    /// performs asynchronous operations, they will be completed before the client is returned. The returned <see
    /// cref="HttpClient"/> is intended for reuse and should not be disposed by the caller.</remarks>
    /// <param name="id">The unique identifier for the <see cref="HttpClient"/> instance to retrieve. Cannot be null or empty.</param>
    /// <param name="optionsFactory">A factory delegate that asynchronously provides <see cref="HttpClientOptions"/> for configuring the client. The
    /// returned options may be null to use default settings.</param>
    /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation before completion. Optional.</param>
    /// <returns>An <see cref="HttpClient"/> instance configured according to the provided options. The same instance may be
    /// returned for repeated calls with the same identifier.</returns>
    HttpClient GetSync(string id, Func<ValueTask<HttpClientOptions?>> optionsFactory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the cached client for an identifier or creates it with the supplied options factory.
    /// </summary>
    /// <typeparam name="TState">The options-factory state type.</typeparam>
    /// <param name="id">The cache key identifying the client.</param>
    /// <param name="state">State passed to the options factory.</param>
    /// <param name="optionsFactory">Builds options only when a new client is created.</param>
    /// <param name="cancellationToken">Signals that the operation should stop.</param>
    /// <returns>The cached or newly created HTTP client.</returns>
    ValueTask<HttpClient> Get<TState>(string id, TState state, Func<TState, HttpClientOptions?> optionsFactory, CancellationToken cancellationToken = default)
        where TState : notnull;

    /// <summary>
    /// Returns the cached client for an identifier or creates it with the supplied options factory.
    /// </summary>
    /// <typeparam name="TState">The options-factory state type.</typeparam>
    /// <param name="id">The cache key identifying the client.</param>
    /// <param name="state">State passed to the options factory.</param>
    /// <param name="optionsFactory">Builds options only when a new client is created.</param>
    /// <param name="cancellationToken">Signals that the operation should stop.</param>
    /// <returns>The cached or newly created HTTP client.</returns>
    ValueTask<HttpClient> Get<TState>(string id, TState state, Func<TState, CancellationToken, ValueTask<HttpClientOptions?>> optionsFactory,
        CancellationToken cancellationToken = default) where TState : notnull;

    /// <summary>
    /// Synchronously returns the cached client or creates one using the supplied factory state.
    /// </summary>
    /// <typeparam name="TState">The type of state passed to the factory.</typeparam>
    /// <param name="id">The client cache key.</param>
    /// <param name="state">State passed to the factory on a cache miss.</param>
    /// <param name="optionsFactory">Builds options when a client is created.</param>
    /// <param name="cancellationToken">Signals cancellation while acquiring the client.</param>
    /// <returns>The cached or newly created client.</returns>
    HttpClient GetSyncWithState<TState>(string id, TState state, Func<TState, HttpClientOptions?> optionsFactory,
        CancellationToken cancellationToken = default) where TState : notnull =>
        GetSync(id, () => optionsFactory(state), cancellationToken);

    /// <summary>
    /// Synchronously returns the cached client or creates one using the supplied factory state.
    /// </summary>
    /// <typeparam name="TState">The type of state passed to the factory.</typeparam>
    /// <param name="id">The client cache key.</param>
    /// <param name="state">State passed to the factory on a cache miss.</param>
    /// <param name="optionsFactory">Builds options when a client is created.</param>
    /// <param name="cancellationToken">Signals cancellation while acquiring the client.</param>
    /// <returns>The cached or newly created client.</returns>
    HttpClient GetSyncWithState<TState>(string id, TState state, Func<TState, ValueTask<HttpClientOptions?>> optionsFactory,
        CancellationToken cancellationToken = default) where TState : notnull =>
        GetSync(id, () => optionsFactory(state), cancellationToken);

    /// <summary>
    /// Synchronously returns the cached client or creates one using the supplied factory state.
    /// </summary>
    /// <typeparam name="TState">The type of state passed to the factory.</typeparam>
    /// <param name="id">The client cache key.</param>
    /// <param name="state">State passed to the factory on a cache miss.</param>
    /// <param name="optionsFactory">Builds options when a client is created.</param>
    /// <param name="cancellationToken">Signals cancellation while acquiring the client.</param>
    /// <returns>The cached or newly created client.</returns>
    HttpClient GetSyncWithState<TState>(string id, TState state, Func<TState, CancellationToken, ValueTask<HttpClientOptions?>> optionsFactory,
        CancellationToken cancellationToken = default) where TState : notnull =>
        GetSync(id, token => optionsFactory(state, token), cancellationToken);

    /// <summary>
    /// Should be used if the component using <see cref="IHttpClientCache"/> is disposed (unless the entire app is being disposed). Includes disposal of the <see cref="HttpClient"/>.
    /// </summary>
    /// <param name="id">The cache key</param>
    /// <returns>Should be used if the component using <see cref="IHttpClientCache"/> is disposed (unless the entire app is being disposed). Includes disposal of the <see cref="HttpClient"/>.</returns>
    ValueTask Remove(string id);

    /// <summary>
    /// Removes sync.
    /// </summary>
    /// <param name="id">The identifier.</param>
    void RemoveSync(string id);
}
