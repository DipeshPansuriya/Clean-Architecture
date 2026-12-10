using Application_Infrastructure.Startup_Proj;
using Login_Command;
using Masters_Command;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Swagger;
using User_Command;
using Xunit;

namespace Application.Tests
{
    // Registration code touched by the net6 -> net10 move (MediatR 12 API, Swashbuckle 11 / OpenApi 3).
    public class FrameworkUpgradeTests
    {
        [Fact]
        public void UserCommand_ResolvesMediator() => AssertMediatorResolves(s => s.AddUserCommand());

        [Fact]
        public void MastersCommand_ResolvesMediator() => AssertMediatorResolves(s => s.AddMastersCommand());

        [Fact]
        public void LoginCommand_ResolvesMediator() => AssertMediatorResolves(s => s.AddLoginCommand());

        [Fact]
        public void Swagger_DeclaresBearerSecurity()
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            StartupProj.AddSwagger(builder);
            using ServiceProvider provider = builder.Services.BuildServiceProvider();

            OpenApiDocument doc = provider.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

            Assert.True(doc.Components!.SecuritySchemes!.ContainsKey("Bearer"));
            Assert.Single(doc.Security!);
        }

        private static void AssertMediatorResolves(Action<IServiceCollection> register)
        {
            ServiceCollection services = new ServiceCollection();
            services.AddLogging();
            register(services);
            using ServiceProvider provider = services.BuildServiceProvider();
            Assert.NotNull(provider.GetRequiredService<IMediator>());
        }
    }
}
