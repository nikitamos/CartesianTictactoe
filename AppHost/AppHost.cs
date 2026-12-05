var builder = DistributedApplication.CreateBuilder(args);

// var mongo = builder.AddMongoDB("mongo");


var client = builder.AddDotnetProject("client", "../Client")
    .WithEndpoint("http", endpoint => endpoint.IsProxied = false)
    .WithEndpoint("https", endpoint => endpoint.IsProxied = false);

var server = builder.AddDotnetProject("server", "../Server")
    .WithHttpHealthCheck("/health")
    .WithReference(client);

client.WaitFor(server);

builder.Build().Run();
