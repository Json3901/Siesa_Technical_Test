using Microsoft.Extensions.DependencyInjection;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Common.Dispatching;

namespace Siesa.Business.Application.UnitTests.Common;

public sealed class DispatcherTests
{
    [Fact]
    public async Task SendAsync_InvokesTheRegisteredCommandHandler()
    {
        var dispatcher = BuildDispatcher(services => services.AddScoped<IRequestHandler<Ping, string>, PingHandler>());

        var result = await dispatcher.SendAsync(new Ping("hello"));

        Assert.Equal("pong:hello", result);
    }

    [Fact]
    public async Task QueryAsync_InvokesTheRegisteredQueryHandler()
    {
        var dispatcher = BuildDispatcher(services => services.AddScoped<IRequestHandler<GetNumber, int>, GetNumberHandler>());

        var result = await dispatcher.QueryAsync(new GetNumber(21));

        Assert.Equal(42, result);
    }

    [Fact]
    public async Task SendAsync_RunsBehaviorsInRegistrationOrder_AroundTheHandler()
    {
        var trace = new List<string>();
        var dispatcher = BuildDispatcher(services =>
        {
            services.AddSingleton(trace);
            services.AddScoped<IRequestHandler<Ping, string>, TracingPingHandler>();
            services.AddScoped<IPipelineBehavior<Ping, string>, OuterBehavior>();
            services.AddScoped<IPipelineBehavior<Ping, string>, InnerBehavior>();
        });

        await dispatcher.SendAsync(new Ping("x"));

        Assert.Equal(["outer:before", "inner:before", "handler", "inner:after", "outer:after"], trace);
    }

    [Fact]
    public async Task SendAsync_ReusesTheCachedExecutor_OnRepeatedCalls()
    {
        var dispatcher = BuildDispatcher(services => services.AddScoped<IRequestHandler<Ping, string>, PingHandler>());

        var first = await dispatcher.SendAsync(new Ping("a"));
        var second = await dispatcher.SendAsync(new Ping("b"));

        Assert.Equal("pong:a", first);
        Assert.Equal("pong:b", second);
    }

    [Fact]
    public async Task SendAsync_Throws_WhenNoHandlerIsRegistered()
    {
        var dispatcher = BuildDispatcher(_ => { });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => dispatcher.SendAsync(new Unhandled()));

        Assert.Contains(nameof(Unhandled), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SendAsync_Throws_WhenRequestIsNull()
    {
        var dispatcher = BuildDispatcher(_ => { });

        await Assert.ThrowsAsync<ArgumentNullException>(() => dispatcher.SendAsync<string>(null!));
    }

    private static Dispatcher BuildDispatcher(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        configure(services);
        return new Dispatcher(services.BuildServiceProvider());
    }

    private sealed record Ping(string Message) : ICommand<string>;

    private sealed record GetNumber(int Half) : IQuery<int>;

    private sealed record Unhandled : ICommand;

    private sealed class PingHandler : ICommandHandler<Ping, string>
    {
        public Task<string> HandleAsync(Ping request, CancellationToken cancellationToken)
            => Task.FromResult($"pong:{request.Message}");
    }

    private sealed class GetNumberHandler : IQueryHandler<GetNumber, int>
    {
        public Task<int> HandleAsync(GetNumber request, CancellationToken cancellationToken)
            => Task.FromResult(request.Half * 2);
    }

    private sealed class TracingPingHandler(List<string> trace) : ICommandHandler<Ping, string>
    {
        public Task<string> HandleAsync(Ping request, CancellationToken cancellationToken)
        {
            trace.Add("handler");
            return Task.FromResult("done");
        }
    }

    private sealed class OuterBehavior(List<string> trace) : IPipelineBehavior<Ping, string>
    {
        public async Task<string> HandleAsync(Ping request, RequestHandlerDelegate<string> next, CancellationToken cancellationToken)
        {
            trace.Add("outer:before");
            var result = await next();
            trace.Add("outer:after");
            return result;
        }
    }

    private sealed class InnerBehavior(List<string> trace) : IPipelineBehavior<Ping, string>
    {
        public async Task<string> HandleAsync(Ping request, RequestHandlerDelegate<string> next, CancellationToken cancellationToken)
        {
            trace.Add("inner:before");
            var result = await next();
            trace.Add("inner:after");
            return result;
        }
    }
}
