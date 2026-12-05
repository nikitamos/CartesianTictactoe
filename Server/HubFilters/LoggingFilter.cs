using Microsoft.AspNetCore.SignalR;
using Server.Exceptions;

namespace Server.HubFilters;

public class LoggingFilter(ILogger<LoggingFilter> logger) : IHubFilter
{
    LogLevel Level { get; set; } = LogLevel.Information;
    LogLevel ExceptionLevel { get; set; } = LogLevel.Error;
    public async ValueTask<object?> InvokeMethodAsync(
            HubInvocationContext invocationContext,
            Func<HubInvocationContext, ValueTask<object?>> next)
    {
        logger.Log(Level, "SignalR called {hub}.{method}", invocationContext.Hub.GetType(), invocationContext.HubMethodName);
        try {
            var res = await next(invocationContext);
            logger.Log(Level, "SignalR succeed {hub}.{method}", invocationContext.Hub.GetType(), invocationContext.HubMethodName);
            return res;
        } catch (Exception ex) {
            if (ex is not AppServerException) {
                logger.Log(ExceptionLevel, ex, "Exception while calling {hub}.{method}", invocationContext.Hub.GetType(), invocationContext.HubMethodName);
            }
            throw;
        }
    }
}