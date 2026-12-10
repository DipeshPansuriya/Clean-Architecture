using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Masters_Command
{
    public static class Masters_Command_Startup
    {
        public static IServiceCollection AddMastersCommand(this IServiceCollection services)
        {
            services.AddAutoMapper(cfg => cfg.AddMaps(Assembly.GetExecutingAssembly()));
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
            //services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceBehaviour<,>));
            return services;
        }
    }
}