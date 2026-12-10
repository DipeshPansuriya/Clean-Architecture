using Application_Common;
using Hangfire;
using Hangfire.Dashboard;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Sinks.Email;
using System.IO.Compression;
using System.Net;
using System.Text;

namespace Application_Infrastructure.Startup_Proj
{
    public static class StartupProj
    {
        public static void AddStartupGetway(WebApplicationBuilder builder)
        {
            builder.Configuration
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.Local.json", optional: true, reloadOnChange: true)
                .AddJsonFile("ocelot.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables();   // last: env (AppSettings__*) must win over the blank secrets in appsettings.json
            //.AddJsonFile($"ocelot.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);

            #region SetAPPSetting

            APISetting config = new APISetting();
            builder.Configuration.Bind("AppSettings", config);
            RequireSecrets(builder.Configuration);

            APISetting.XMLFilePath = builder.Environment.WebRootPath + @"\XMLQuery\";

            #endregion SetAPPSetting
        }

        public static void AddStartup(WebApplicationBuilder builder)
        {
            builder.Configuration
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.Local.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables();   // last: env (AppSettings__*) must win over the blank secrets in appsettings.json

            #region SetAPPSetting

            APISetting config = new APISetting();
            builder.Configuration.Bind("AppSettings", config);
            RequireSecrets(builder.Configuration);

            APISetting.XMLFilePath = builder.Environment.WebRootPath + @"\XMLQuery\";

            #endregion SetAPPSetting
        }

        // Secrets live in the environment, never in appsettings.json (row 180).
        public const int MinJwtKeyBytes = 32;

        /// <summary>JSON APIs only: 1 MB request body cap.</summary>
        public const long MaxRequestBodyBytes = 1_048_576;

        private static readonly string[] RequiredSecrets =
        {
            "UserDBConnection", "MasterDBConnection", "LogDBConnection", "HangfireDBConnection",
            "EmailConfiguration:Password", "Jwt:Key"
        };

        /// <summary>Fails startup naming every missing AppSettings__* variable. Never prints a value.</summary>
        public static void RequireSecrets(IConfiguration configuration)
        {
            List<string> missing = RequiredSecrets
                .Where(k => string.IsNullOrWhiteSpace(configuration["AppSettings:" + k]))
                .Select(k => "AppSettings__" + k.Replace(":", "__"))
                .ToList();
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "Missing configuration - set these environment variables: " + string.Join(", ", missing));
            }

            if (Encoding.UTF8.GetByteCount(configuration["AppSettings:Jwt:Key"]!) < MinJwtKeyBytes)
            {
                throw new InvalidOperationException(
                    "Invalid configuration - AppSettings__Jwt__Key must be at least " + MinJwtKeyBytes + " bytes");
            }
        }

        public static void AddSerilog(WebApplicationBuilder builder)
        {
            builder.Host.UseSerilog((hostingContext, loggerConfig) =>
            loggerConfig
            .WriteTo.MSSqlServer(
                connectionString: APISetting.LogDBConnection,
                tableName: "Logs",
                schemaName: "dbo",
                autoCreateSqlTable: true,
                restrictedToMinimumLevel: Serilog.Events.LogEventLevel.Error
                )
            .WriteTo.File(
                path: builder.Environment.ContentRootPath + @"Logs\Error\",
                restrictedToMinimumLevel: Serilog.Events.LogEventLevel.Error,
                outputTemplate: "{NewLine}{Timestamp:o} {NewLine}" +
                "--------------------SourceContext [{Level}]--------------------{NewLine}" +
                "({SourceContext}) {NewLine}" +
                "--------------------Message--------------------{NewLine}" +
                "{Message}{NewLine}" +
                "XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX{NewLine}",
                rollingInterval: RollingInterval.Day
                )
            .WriteTo.Email(
                new EmailConnectionInfo
                {
                    FromEmail = "howard0@ethereal.email",
                    ToEmail = "dipeshpansuriya@ymail.com",
                    MailServer = APISetting.EmailConfiguration.SMTPAddress,
                    NetworkCredentials = new NetworkCredential
                    {
                        UserName = APISetting.EmailConfiguration.UserId,
                        Password = APISetting.EmailConfiguration.Password,
                    },
                    EnableSsl = APISetting.EmailConfiguration.SSL,
                    IsBodyHtml = false,
                    Port = APISetting.EmailConfiguration.Port,
                    EmailSubject = "[{Level}] <{MachineName}> Log Email",
                },
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm} [{Level}] <{MachineName}> {Message}{NewLine}{Exception}",
                restrictedToMinimumLevel: Serilog.Events.LogEventLevel.Error,
                mailSubject: "[{Level}] <{MachineName}> Log Email"
                )
            .WriteTo.Console(
                outputTemplate: "{NewLine}{Timestamp:o} {NewLine}" +
                "--------------------SourceContext [{Level}]--------------------{NewLine}" +
                "({SourceContext}) {NewLine}" +
                "--------------------Message--------------------{NewLine}" +
                "{Message}{NewLine}" +
                "XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX{NewLine}"
                )
            );
        }

        public static void AddSwagger(WebApplicationBuilder builder)
        {
            builder.Services.AddSwaggerGen(c =>
            {
                c.CustomSchemaIds(x => x.FullName);
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme. \r\n\r\n Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\nExample: \"Bearer 12345abcdef\"",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    { new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                        new string[] { }
                  }
                });
            });
        }

        public static void AddToken(WebApplicationBuilder builder)
        {
            builder.Services.AddJwtAuthentication(builder.Configuration);
        }

        public static void AddHangfire(WebApplicationBuilder builder)
        {
            builder.Services.AddHangfire(configuration => configuration
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(APISetting.HangfireDBConnection, new SqlServerStorageOptions
            {
                CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                QueuePollInterval = TimeSpan.Zero,
                UseRecommendedIsolationLevel = true,
                DisableGlobalLocks = true
            }));

            builder.Services.AddHangfireServer();
        }

        /// <summary>
        /// Fail closed: with no configured origin only Development allows any origin; elsewhere no cross-origin caller is allowed.
        /// AppSettings:CORSAllowOrigin takes a comma-separated list.
        /// </summary>
        public static (bool AllowAny, string[] Origins) ResolveCorsOrigins(string? configured, bool isDevelopment)
        {
            string[] origins = (configured ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(o => o != "*")
                .ToArray();
            return (origins.Length == 0 && isDevelopment, origins);
        }

        public static void AddCORS(WebApplicationBuilder builder)
        {
            (bool allowAny, string[] origins) = ResolveCorsOrigins(APISetting.CORSAllowOrigin, builder.Environment.IsDevelopment());
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("CorsPolicy", policy =>
                {
                    if (allowAny)
                    {
                        policy.AllowAnyOrigin();
                    }
                    else if (origins.Length > 0)
                    {
                        policy.WithOrigins(origins);
                    }
                    // else: no origin is allowed (policy stays empty)
                    policy.AllowAnyMethod().AllowAnyHeader().WithExposedHeaders("X-Pagination");
                });
            });
        }

        public static void AddGenricAppBuilder(WebApplicationBuilder builder)
        {
            #region Cookie Policy

            builder.Services.Configure<CookiePolicyOptions>(options =>
            {
                options.CheckConsentNeeded = context => true;
                options.MinimumSameSitePolicy = SameSiteMode.None;
            });

            #endregion Cookie Policy

            #region Kestrel & IIS Server

            // If using Kestrel:
            builder.Services.Configure<KestrelServerOptions>(options =>
            {
                options.AllowSynchronousIO = true;
                options.Limits.MaxRequestBodySize = MaxRequestBodyBytes;
            });

            // If using IIS:
            builder.Services.Configure<IISServerOptions>(options =>
            {
                options.AllowSynchronousIO = true;
            });

            #endregion Kestrel & IIS Server

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddResponseCaching();
            builder.Services.AddResponseCompression();

            builder.Services.Configure<GzipCompressionProviderOptions>(options =>
            {
                options.Level = CompressionLevel.Fastest;
            });

            builder.Services.AddControllers(ConfigureMvc)
                           .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);

            #region Caching

            // In-Memory Caching
            builder.Services.AddMemoryCache();

            // Redis Caching
            builder.Services.AddDistributedRedisCache(options =>
            {
                options.Configuration = APISetting.CacheConfiguration.CacheURL;
            });

            #endregion Caching

            // Customize default API behavior Start
            builder.Services.Configure<ApiBehaviorOptions>(ConfigureApiBehavior);

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
        }

        /// <summary>Model validation is on (400 on invalid input). Non-nullable reference types are not implicitly required, so existing clients keep working.</summary>
        public static void ConfigureApiBehavior(ApiBehaviorOptions options)
        {
            options.SuppressModelStateInvalidFilter = false;
        }

        public static void ConfigureMvc(Microsoft.AspNetCore.Mvc.MvcOptions options)
        {
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        }

        public static void AddException(WebApplication app)
        {
            app.UseExceptionHandler(new ExceptionHandlerOptions
            {
                ExceptionHandler = WriteErrorAsync
            });
        }

        /// <summary>Writes a generic error body. The exception text is logged, never returned to the caller.</summary>
        public static async Task WriteErrorAsync(HttpContext c)
        {
            IExceptionHandlerFeature exception = c.Features.Get<IExceptionHandlerFeature>();
            HttpStatusCode statusCode = exception?.Error is ArgumentException ? HttpStatusCode.BadRequest : HttpStatusCode.ServiceUnavailable;

            if (exception?.Error != null)
            {
                c.RequestServices?.GetService<ILoggerFactory>()?.CreateLogger("ExceptionHandler").LogError(exception.Error, "Unhandled exception");
            }

            c.Response.StatusCode = (int)statusCode;
            string message = statusCode == HttpStatusCode.BadRequest ? "Error [invalid request]" : "Error [service unavailable]";
            await c.Response.WriteAsync(message);
        }

        public static void AddGenricApp(WebApplication app)
        {
            app.UseResponseCompression();
            app.UseHttpsRedirection();
            app.UseRouting();

            // Cors must run before authentication/authorization so preflight requests are not rejected with 401
            app.UseCors("CorsPolicy");

            app.UseAuthentication();
            app.UseAuthorization();

            // Store Response & Request: after auth (unauthenticated calls are rejected before they are logged, user id is known)
            // and before the endpoints (endpoints end the pipeline, so anything after them never runs).
            app.UseMiddleware<RequestResponseLoggingMiddleware>();

            // Hangfire
            app.UseHangfireServer();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHangfireDashboard("/hangfire", new DashboardOptions
                {
                    Authorization = new[] { new HangfireDashboardAuthFilter() }
                });
            });
        }
    }
}