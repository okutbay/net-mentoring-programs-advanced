using Serilog;
using ShopOn.Carting.Infrastructure._3rdParty.AutoMapper;
using ShopOn.Carting.Service.Extensions;
using ShopOn.Carting.Service.Middleware;
using ShopOn.Library.Providers;
using ShopOn.Library.Providers.Interfaces;

namespace ShopOn.Carting.Service;

public class Program
{
    public static async Task Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateLogger();

        Log.Information("Starting up...");

        try
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            // Start adding Custom service registrations

            // Register MongoDBContext
            builder.Services.AddMongoDbContext(builder.Configuration);

            // Register data services
            builder.Services.AddPersistanceLayer();

            // Register business services
            builder.Services.AddBusinessServices();

            // End adding Custom service registrations

            builder.Services.AddAutoMapper(cfg => { cfg.AddProfile<MappingProfile>(); });

            builder.Services.AddScoped<IGuidProvider, GuidProvider>();

            builder.Services.AddTransient<ErrorHandling>();

            var identityServerAuthority = builder.Configuration["IdentityServer:Authority"];
            if (string.IsNullOrWhiteSpace(identityServerAuthority))
            {
                throw new InvalidOperationException("IdentityServer:Authority must be configured.");
            }

            builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = identityServerAuthority;
                    options.Audience = "shopon.carting.service";
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters.RoleClaimType = "role";
                    options.TokenValidationParameters.NameClaimType = "name";
                    options.Events ??= new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents();
                    options.Events.OnAuthenticationFailed = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("JwtBearer");
                        logger.LogWarning(context.Exception, "JWT authentication failed.");
                        return Task.CompletedTask;
                    };
                });
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("CartAccess", policy => policy
                    .RequireAuthenticatedUser()
                    .RequireRole("Manager", "Store customer"));
            });

            var app = builder.Build();

            app.UseMiddleware<Logging>();
            app.UseMiddleware<ErrorHandling>();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseMiddleware<IdentityTokenLogging>();
            app.UseAuthorization();

            // Start endpoints

            app.MapCartItemsEndpoints();

            // End endpoints

            await app.RunAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Unhandled exception");
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}
