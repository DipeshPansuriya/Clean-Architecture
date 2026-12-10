using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace User_Command
{
    public static class User_Command_Startup
    {
        public static IServiceCollection AddUserCommand(this IServiceCollection services)
        {
            services.AddAutoMapper(cfg => cfg.AddMaps(Assembly.GetExecutingAssembly()));
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
            //services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceBehaviour<,>));
            return services;
        }
    }
}