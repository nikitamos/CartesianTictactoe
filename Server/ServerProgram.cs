using Contracts;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.SignalR;
using Server;
using Server.HubFilters;
using Server.Hubs;
using Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddSingleton<IGameService, GameService>();
builder.Services.AddSignalR(opts => {
    opts.AddFilter<ExceptionHandlerFilter>();
    opts.AddFilter<LoggingFilter>();
});
builder.Services.AddResponseCompression(opts => {
    opts.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
        ["application/octet-stream"]);
});

const string FRONTEND_CORS_POLICY = "AllowFrontend";
builder.Services.AddCors(
    opts => opts.AddPolicy(FRONTEND_CORS_POLICY,
        configurePolicy: policy => {
            policy.FromConfiguration(builder.Configuration, "services:client:http:0", "services:client:https:0")
                .AllowAnyMethod()
                .AllowAnyHeader();
        }
    )
);

var app = builder.Build();

app.UseResponseCompression();
app.UseRouting();
app.UseCors(FRONTEND_CORS_POLICY);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapHub<IChatHub, ChatHub>();
app.MapHub<IGameHub, GameHub>();
app.MapDefaultEndpoints();

app.Run();
