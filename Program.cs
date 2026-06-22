var endpointConfiguration = new EndpointConfiguration("retry-investigation");
endpointConfiguration.UseSerialization<SystemJsonSerializer>();
endpointConfiguration.EnableInstallers();

var transport = endpointConfiguration.UseTransport<AzureServiceBusTransport>()
           .ConnectionString("<connection string>")
           .Transactions(TransportTransactionMode.ReceiveOnly)
           .MaxAutoLockRenewalDuration(TimeSpan.Zero);
           
var routing = transport.Routing();

routing.RouteToEndpoint(typeof(RetryDemoCommand).Assembly, "retry-investigation");

var endpointInstance = await Endpoint.Start(endpointConfiguration);

try
{
    Console.WriteLine("Endpoint started.");
    Console.WriteLine("Press Enter to send a command that always fails so you can observe retries.");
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
        Console.WriteLine("Check the console output and the .learningtransport folder to observe retry behavior.");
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
        await Task.Delay(30_000, context.CancellationToken);
        Console.WriteLine($"Finished handling message");
    }
}
