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
        var hubName = invocationContext.Hub.GetType();
        var methodName = invocationContext.HubMethodName;
        logger.Log(Level, "SignalR {hub}/{method} start processing", hubName, methodName);
        try {
            var res = await next(invocationContext);
            logger.Log(Level, "SignalR {hub}/{method} success", hubName, methodName);
            return res;
        } catch (Exception ex) {
            if (ex is not AppServerException) {
                logger.Log(ExceptionLevel, ex, "SignalR {hub}/{method} exception", hubName, methodName);
            } else {
                logger.Log(Level, "SignalR {hub}/{method} application error", hubName, methodName);
            }
            throw;
        }
    }
}