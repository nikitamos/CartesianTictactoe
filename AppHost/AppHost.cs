var builder = DistributedApplication.CreateBuilder(args);

// var mongo = builder.AddMongoDB("mongo");
var server = builder.AddDotnetProject("server", "../Server")
    .WithHttpHealthCheck("/health");

var client = builder.AddDotnetProject("client", "../Client")
    .WithEndpoint("http", endpoint => endpoint.IsProxied = false)
    .WithEndpoint("https", endpoint => endpoint.IsProxied = false)
    .WaitFor(server);

builder.Build().Run();