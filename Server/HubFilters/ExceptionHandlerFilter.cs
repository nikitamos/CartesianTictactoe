using Contracts;
using Microsoft.AspNetCore.SignalR;
using Server.Exceptions;

namespace Server.HubFilters;

public class ExceptionHandlerFilter(ILogger<LoggingFilter> logger) : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
            HubInvocationContext invocationContext,
            Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try {
            var res = await next(invocationContext);
            return res;
        } catch (AppServerException ex) {
            return ex.Error.ToResult<object>();
        } catch (Exception) {
            return Result.Err<object>(new("Unknown error"));
        }
    }
}