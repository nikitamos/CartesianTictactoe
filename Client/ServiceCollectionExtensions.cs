using Contracts;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;

namespace Client;

static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds hub proxy and <see cref="HubConnectionPair{THubContract}"/> to the collection as a scoped service.
        /// The URL of hub is determined as concatenation of <see cref="ServerConfig.BaseUrl"/>
        /// and path provided by the <see cref="HubAttribute"/>.
        /// </summary>
        /// <param name="proxy">Function that calls <c>connection.CreateHubProxy()</c>. This is required because TypedSignalR doesn't work with generics</param>
        /// <typeparam name="THubContract">Contract of the hub</typeparam>
        /// <exception cref="InvalidOperationException">Thrown when <typeparamref name="THubContract"/> does not have <see cref="HubAttribute"/></exception>
        /// <returns>Original collection</returns>
        public IServiceCollection AddSignalRHubProxy<THubContract>(Func<HubConnection, THubContract> proxy)
        where THubContract : class
        {
            services.AddSignalRHubProxy<HubConnectionPair<THubContract>>(
                (s, b) => {
                    var serverUrl = s.GetRequiredService<IOptions<ServerConfig>>().Value.BaseUrl;
                    var connection = b.WithUrl(serverUrl + HubContract.GetPath<THubContract>()).Build();
                    return new(proxy(connection), connection);
                }
            );
            services.AddScoped<THubContract>(
                s => s.GetRequiredService<HubConnectionPair<THubContract>>().Hub
            );
            return services;
        }
        /// <summary>
        /// Adds hub proxy to the collection as a scoped service.
        /// </summary>
        /// <typeparam name="THubContract">Contract of the hub</typeparam>
        /// <param name="configure">Configuration function. It is expected to set the URL at least</param>
        /// <returns>The original collection</returns>
        public IServiceCollection AddSignalRHubProxy<THubContract>(
            Func<IServiceProvider, IHubConnectionBuilder, THubContract> configure
        ) where THubContract : class
        {
            services.AddScoped<THubContract>(s =>
                configure(s, new HubConnectionBuilder())
            );
            return services;
        }
    }

}
