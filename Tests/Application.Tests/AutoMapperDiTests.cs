using AutoMapper;
using Login_Command;
using Masters_Command;
using Microsoft.Extensions.DependencyInjection;
using User_Command;
using Xunit;

namespace Application.Tests
{
    // AutoMapper 16 + AutoMapper.Extensions.Microsoft.DependencyInjection 11 threw MissingMethodException
    // (MapperConfiguration..ctor) when the service provider built the mapper. Resolve IMapper to prove startup works.
    public class AutoMapperDiTests
    {
        [Fact]
        public void UserCommand_ResolvesMapper() => AssertMapperResolves(s => s.AddUserCommand());

        [Fact]
        public void MastersCommand_ResolvesMapper() => AssertMapperResolves(s => s.AddMastersCommand());

        [Fact]
        public void LoginCommand_ResolvesMapper() => AssertMapperResolves(s => s.AddLoginCommand());

        private static void AssertMapperResolves(Action<IServiceCollection> register)
        {
            ServiceCollection services = new ServiceCollection();
            services.AddLogging();
            register(services);
            using ServiceProvider provider = services.BuildServiceProvider();
            Assert.NotNull(provider.GetRequiredService<IMapper>());
        }
    }
}
