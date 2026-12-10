using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Login_Command
{
    public static class Login_Command_Startup
    {
        public static IServiceCollection AddLoginCommand(this IServiceCollection services)
        {
            services.AddAutoMapper(cfg => cfg.AddMaps(Assembly.GetExecutingAssembly()));
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
            //services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceBehaviour<,>));
            return services;
        }
    }
}