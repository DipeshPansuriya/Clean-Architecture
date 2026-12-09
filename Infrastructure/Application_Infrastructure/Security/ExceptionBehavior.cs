using Application_Common;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;

namespace Application_Infrastructure.Security
{
    /// <summary>
    /// One place for handler failures: the exception is logged, the caller only gets a generic message
    /// (no SQL object names, server names or constraint text).
    /// </summary>
    public class ExceptionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
        where TResponse : Response, new()
    {
        public const string GenericMessage = "Request failed";
        public const string ForbiddenMessage = "Not authorized";

        private readonly ILogger<ExceptionBehavior<TRequest, TResponse>> logger;

        public ExceptionBehavior(ILogger<ExceptionBehavior<TRequest, TResponse>> logger)
        {
            this.logger = logger;
        }

        public async Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken, RequestHandlerDelegate<TResponse> next)
        {
            try
            {
                return await next();
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                logger.LogWarning(ex, "Unauthorized request {Request}", typeof(TRequest).Name);
                return new TResponse { ResponseStatus = false, StatusCode = HttpStatusCode.Forbidden, ResponseObject = ForbiddenMessage };
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Request {Request} failed", typeof(TRequest).Name);
                return new TResponse { ResponseStatus = false, StatusCode = HttpStatusCode.BadRequest, ResponseObject = GenericMessage };
            }
        }
    }

    public static class ExceptionBehaviorExtensions
    {
        public static IServiceCollection AddExceptionBehavior(this IServiceCollection services)
        {
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ExceptionBehavior<,>));
            return services;
        }
    }
}
