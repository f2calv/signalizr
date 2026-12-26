namespace CasCap.Tests.Unit;

/// <summary>Verifies comms events are appended to a bounded Redis stream.</summary>
[Trait("Category", "Comms")]
public sealed class CommsStreamSinkServiceTests
{
    [Fact]
    public async Task WriteEvent_TrimsToConfiguredLength()
    {
        var redis = new InMemoryCommsRedis();
        var sink = new CommsStreamSinkService(NullLogger<CommsStreamSinkService>.Instance,
            Options.Create(new CommsConfig { StreamMaxLength = 25 }), TimeProvider.System, new FakeHostEnvironment(), redis);

        await sink.WriteEvent(new CommsEvent
        {
            Source = "ExampleSource",
            Message = "Example message",
            Environment = "test",
            TimestampUtc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);

        Assert.Equal(25L, Convert.ToInt64(redis.LastStreamAdd["maxLength"]));
        Assert.Equal(true, redis.LastStreamAdd["useApproximateMaxLength"]);
    }
}
