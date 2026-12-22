using Blog.Application;
using Blog.Application.Options;
using Blog.Clients.Web.Api.Auth;
using Blog.Clients.Web.Api.Errors;
using Blog.Clients.Web.Api.Installers;
using Blog.Domain.Entities;
using Blog.Infrastructure;
using Blog.Infrastructure.DatabaseMigrations;
using Carter;
using Hangfire;
using Microsoft.Extensions.FileProviders;
using Serilog;

namespace Blog.Clients.Web.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        Log.Logger = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "Web")
            .Enrich.WithProperty("MachineName", Environment.MachineName)
            .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName)
            .WriteTo.File("/app/logs/log.txt", rollingInterval: RollingInterval.Day)
            .WriteTo.OpenTelemetry(x =>
            {
                x.Endpoint = $"{builder.Configuration["Seq:Url"]!}";
                x.Protocol = Serilog.Sinks.OpenTelemetry.OtlpProtocol.HttpProtobuf;
                x.Headers = new Dictionary<string, string>
                {
                    ["x-seq-api-key"] = builder.Configuration["Seq:ApiKey"]!
                };
            })
            .ReadFrom.Configuration(builder.Configuration)
            .CreateLogger();

        builder.Services.AddSerilog();

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        builder.Services
            .AddBlogAuth(builder.Configuration)
            .AddBlogDatabase(builder.Configuration, x => x.AllowMigrationManagement())
            .AddBlogBackgroundServices(builder.Configuration)
            .AddBlogEmailSender(builder.Configuration)
            .AddBlogAppServices(builder.Configuration)
            .AddBlogWebServices(builder.Configuration);

        builder.Services.AddCarter();

        builder.Services.AddOpenApiDocument();

        var app = builder.Build();

        app.UseExceptionHandler();

        app.UseHttpsRedirection();

        app.UseDefaultFiles();

        app.UseStaticFiles();

        var options = app.Configuration
            .GetSection(BlogGeneralOptions.Key)
            .Get<BlogGeneralOptions>()!;

        var imagesPath = Path.Combine(builder.Environment.ContentRootPath, options.ImagesDirectory);

        // PhysicalFileProvider throws when the directory does not exist
        Directory.CreateDirectory(imagesPath);

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(imagesPath),
            RequestPath = options.ImagesPrefix,
            // Image files are never modified under the same name, so browsers can keep them without revalidation
            OnPrepareResponse = x => x.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable"
        });

        app.UseSerilogRequestLogging();

        if (app.Environment.IsDevelopment())
        {
            app.UseOpenApi(x =>
            {
                x.PostProcess = (document, _) =>
                {
                    document.Info.Title = "Blog API";
                    document.Info.Version = "v1";
                };
            });

            app.UseSwaggerUI();
        }

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapCarter();

        app.MapHangfireDashboardWithAuthorizationPolicy(BlogAuthPolicies.AdminAccess);

        app.MapGroup("/account")
           .WithTags("Account")
           .MapIdentityApi<User>();

        app.MapFallbackToFile("/index.html");

        app.Run();
    }
}