using Microsoft.Azure.Cosmos;

var endpointConfiguration = new EndpointConfiguration("retry-investigation");
endpointConfiguration.UseSerialization<SystemJsonSerializer>();
endpointConfiguration.EnableInstallers();

var transport = endpointConfiguration.UseTransport<AzureServiceBusTransport>()
    .ConnectionString("<connectionstring>")
    .Transactions(TransportTransactionMode.ReceiveOnly)
    .MaxAutoLockRenewalDuration(TimeSpan.Zero);

endpointConfiguration.EnableOutbox();

var cosmosClientOptions = new CosmosClientOptions
{
    ConnectionMode = ConnectionMode.Gateway
};

var cosmosClient = new CosmosClient(
    "<uri>",
    "<token>",
    cosmosClientOptions);

endpointConfiguration.EnableInstallers();
var persistence = endpointConfiguration
    .UsePersistence<CosmosPersistence>()
    .CosmosClient(cosmosClient)
    .DatabaseName("dev-workmanagement");

var transactionInformation = persistence.TransactionInformation();

transactionInformation.ExtractContainerInformationFromMessage<RetryDemoCommand>((_, _) => new ContainerInformation("WorkItems", new PartitionKeyPath("/WorkItemId")));
transactionInformation.ExtractPartitionKeyFromMessage<RetryDemoCommand>((_, _) => new PartitionKey("retry-test"));

var routing = transport.Routing();

routing.RouteToEndpoint(typeof(RetryDemoCommand).Assembly, "retry-investigation");

var endpointInstance = await Endpoint.Start(endpointConfiguration);

try
{
    Console.WriteLine("Endpoint started.");
    Console.WriteLine("Press Enter to send a command.");
    Console.WriteLine("Press Ctrl+C to exit.");

    while (true)
    {
        Console.ReadLine();

        var commandId = Guid.NewGuid();
        await endpointInstance.Send(new RetryDemoCommand
        {
            CommandId = commandId
        });

        Console.WriteLine($"Sent RetryDemoCommand {commandId}");
    }
}
finally
{
    await endpointInstance.Stop();
}

public class RetryDemoCommand : ICommand
{
    public Guid CommandId { get; set; }
}

public class RetryDemoCommandHandler : IHandleMessages<RetryDemoCommand>
{
    public async Task Handle(RetryDemoCommand message, IMessageHandlerContext context)
    {
        Console.WriteLine($"Started handling message");
        await Task.Delay(TimeSpan.FromMinutes(6), context.CancellationToken);
        Console.WriteLine($"Finished handling message");
    }
}
