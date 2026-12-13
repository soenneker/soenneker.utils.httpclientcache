using Soenneker.Dtos.HttpClientOptions;
using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Utils.HttpClientCache;

internal readonly struct OptionsFactory
{
    // Only one factory is ever active. Keep the state passed through the client cache compact.
    private readonly Delegate? _factory;
    private readonly object? _state;
    private readonly Func<object, Delegate, CancellationToken, ValueTask<HttpClientOptions?>>? _invoke;

    private OptionsFactory(Delegate factory, object? state, Func<object, Delegate, CancellationToken, ValueTask<HttpClientOptions?>> invoke)
    {
        _factory = factory;
        _state = state;
        _invoke = invoke;
    }

    public static OptionsFactory Null => default;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static OptionsFactory From(Func<CancellationToken, ValueTask<HttpClientOptions?>> factory) =>
        new(factory, null, static (_, callback, token) => ((Func<CancellationToken, ValueTask<HttpClientOptions?>>)callback)(token));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static OptionsFactory From(Func<HttpClientOptions?> factory) =>
        new(factory, null, static (_, callback, _) => new ValueTask<HttpClientOptions?>(((Func<HttpClientOptions?>)callback)()));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static OptionsFactory From(Func<ValueTask<HttpClientOptions?>> factory) =>
        new(factory, null, static (_, callback, _) => ((Func<ValueTask<HttpClientOptions?>>)callback)());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static OptionsFactory From<TState>(TState state, Func<TState, HttpClientOptions?> factory) where TState : notnull =>
        new(factory, state, StateInvoker<TState>.Sync);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static OptionsFactory From<TState>(TState state, Func<TState, CancellationToken, ValueTask<HttpClientOptions?>> factory) where TState : notnull =>
        new(factory, state, StateInvoker<TState>.TokenAsync);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static OptionsFactory From<TState>(TState state, Func<TState, ValueTask<HttpClientOptions?>> factory) where TState : notnull =>
        new(factory, state, StateInvoker<TState>.Async);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ValueTask<HttpClientOptions?> Invoke(CancellationToken cancellationToken)
    {
        return _invoke is null ? default : _invoke(_state!, _factory!, cancellationToken);
    }
}
