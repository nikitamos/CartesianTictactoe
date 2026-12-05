var builder = DistributedApplication.CreateBuilder(args);

// var mongo = builder.AddMongoDB("mongo");
var server = builder.AddDotnetProject("server", "../Server");
var client = builder.AddDotnetProject("client", "../Client").WaitFor(server);

builder.Build().Run();