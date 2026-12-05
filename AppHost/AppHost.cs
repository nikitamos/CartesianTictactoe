var builder = DistributedApplication.CreateBuilder(args);

var server = builder.AddDotnetProject("server", "../Server");
var client = builder.AddDotnetProject("client", "../Client").WaitFor(server);

builder.Build().Run();