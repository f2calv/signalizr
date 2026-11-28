using CasCap.Common.Abstractions;
using CasCap.Common.Extensions;
using CasCap.Extensions;
using CasCap.Signalizr.Client;
using Microsoft.Extensions.Options;

namespace CasCap;

public static partial class AppHost
{
    private static void AddFeatures(
        WebApplicationBuilder builder,
        HashSet<string> enabledFeatures
    )
    {
        AddGateway(builder, enabledFeatures);
        AddReceiver(builder, enabledFeatures);
        AddSignalIntegration(builder, enabledFeatures);
        AddGatewayServices(builder, enabledFeatures);
        AddDemoClient(builder, enabledFeatures);
        AddComms(builder, enabledFeatures);
    }

    private static void AddBackgroundFeatures(
        WebApplicationBuilder builder,
        HashSet<string> enabledFeatures
    ) =>
        builder.Services.AddFeatureFlagService(enabledFeatures, addApplicationMetadataService: true);

    private static void AddGateway(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Gateway))
            return;

        builder.Services.AddOptionsWithValidateOnStart<GatewayConfig>()
            .BindConfiguration(GatewayConfig.ConfigurationSectionName)
            .ValidateDataAnnotations();
        builder.Services.AddSingleton<IBgFeature, GatewayBgService>();
    }

    private static void AddReceiver(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Receiver))
            return;

        builder.Services.AddSignalizrDataLayer(builder.Configuration);
        builder.Services.Configure<ReceiverConfig>(
            builder.Configuration.GetSection(ReceiverConfig.ConfigurationSectionName));
        builder.Services.AddOptionsWithValidateOnStart<SubscriberConfig>()
            .BindConfiguration(SubscriberConfig.ConfigurationSectionName)
            .ValidateDataAnnotations();
        builder.Services.AddSingleton<IValidateOptions<SubscriberConfig>, SubscriberConfigValidator>();
        builder.Services.AddSingleton<IInboundMessageQueue, InboundMessageQueue>();
        builder.Services.AddSingleton<IInboundSubscriberRegistry, InboundSubscriberRegistry>();
        builder.Services.AddSingleton<InboundAttachmentService>();
        builder.Services.AddSingleton<InboundMessagePersistenceService>();
        builder.Services.AddSingleton<IBgFeature, ReceiverBgService>();
        builder.Services.AddSingleton<IBgFeature, DurableMessagePrunerService>();
        // Separate from the receive loop: per-message work belongs here, where it cannot stop the
        // upstream being read.
        builder.Services.AddSingleton<IBgFeature, DispatcherBgService>();
    }

    private static void AddSignalIntegration(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        // Only the roles that talk to Signal need an account, so a DemoClient container needs no phone number.
        if (!enabledFeatures.Contains(FeatureNames.Gateway) && !enabledFeatures.Contains(FeatureNames.Receiver))
            return;

        builder.Services.AddSignalCli(builder.Configuration);
        builder.Services.AddOptions<GroupConfig>()
            .Bind(builder.Configuration.GetSection(GroupConfig.ConfigurationSectionName),
                options => options.ErrorOnUnknownConfiguration = true)
            .ValidateOnStart();
        builder.Services.AddSingleton<IGroupResolver, GroupResolver>();
        builder.Services.AddOptionsWithValidateOnStart<OperatorNotificationConfig>()
            .BindConfiguration(OperatorNotificationConfig.ConfigurationSectionName)
            .ValidateDataAnnotations();
        builder.Services.AddSingleton<OperatorNotifier>();
        builder.Services.AddSingleton<IOperatorNotifier>(sp => sp.GetRequiredService<OperatorNotifier>());
        // Notices are sent by the receive owner; a Gateway-only pod queues them to no effect.
        if (enabledFeatures.Contains(FeatureNames.Receiver))
            builder.Services.AddSingleton<IBgFeature>(sp => sp.GetRequiredService<OperatorNotifier>());
    }

    private static void AddGatewayServices(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Gateway))
            return;

        builder.Services.AddSingleton<TypingLeaseService>();
        builder.Services.AddSingleton<IMessageGateway, MessageGateway>();
    }

    private static void AddDemoClient(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.DemoClient))
            return;

        // The demo consumes the gateway like any other client, over its published package.
        builder.Services.AddSignalizrClient(builder.Configuration);
        builder.Services.AddSingleton<IBgFeature, DemoClientBgService>();
    }

    private static void AddComms(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Comms))
            return;

        // A responder is a client of a gateway: Redis only deduplicates inbound deliveries.
        builder.Services.AddCasCapCaching(builder.Configuration);
        builder.Services.AddComms(builder.Configuration);
        builder.Services.AddCommsAgent().AddAgentRuntimeAzureAuthentication(builder.Configuration);
    }
}
