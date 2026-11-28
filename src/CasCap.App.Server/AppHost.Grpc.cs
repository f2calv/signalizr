using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace CasCap;

public static partial class AppHost
{
    private static bool AddGrpc(
        WebApplicationBuilder builder,
        HashSet<string> enabledFeatures,
        ILogger logger
    )
    {
        // Only the receiver holds the inbound stream, so only it serves subscriptions and only it needs
        // the second endpoint.
        if (!enabledFeatures.Contains(FeatureNames.Receiver))
            return false;

        var grpcHostConfig = builder.Configuration
            .GetSection(GrpcHostConfig.ConfigurationSectionName)
            .Get<GrpcHostConfig>() ?? new GrpcHostConfig();

        builder.Services.AddGrpc();

        // A plaintext port cannot negotiate protocols: without TLS there is no ALPN, so one endpoint
        // answers HTTP/1.1 or HTTP/2, not both. Sharing one fails at the first gRPC call with
        // HTTP_1_1_REQUIRED, which is why REST and gRPC get a port each.
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.ListenAnyIP(grpcHostConfig.Http1Port, listen => listen.Protocols = HttpProtocols.Http1);
            options.ListenAnyIP(grpcHostConfig.Http2Port, listen => listen.Protocols = HttpProtocols.Http2);
        });

        if (logger.IsEnabled(LogLevel.Information))
            logger.LogInformation("{ClassName} serving HTTP/1.1 on {Http1Port} and gRPC on {Http2Port}",
                nameof(AppHost), grpcHostConfig.Http1Port, grpcHostConfig.Http2Port);

        return true;
    }
}
