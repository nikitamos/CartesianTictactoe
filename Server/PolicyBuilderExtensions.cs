

using Microsoft.AspNetCore.Cors.Infrastructure;

static class CorsPolicyBuilderExtensions
{
    extension(CorsPolicyBuilder builder)
    {
        public CorsPolicyBuilder FromConfiguration(IConfiguration config, params string[] keys)
        {
            var origins = keys.Select(k => config[k]).Where(o => o is not null).ToArray();
            builder.WithOrigins(origins!);
            return builder;
        }
    }
}
