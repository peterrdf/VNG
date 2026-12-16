using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Serilog;
using VNGPortal.Compliance.Bbl;
using VNGPortal.Services;

namespace VNGPortal
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var isLinuxPlatform = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Linux);
            var FileStorage = isLinuxPlatform ? "FileStorageLinux" : "FileStorage";

            //
            // Create folders for settings, models, and logs if they don't exist
            // 

            var settingsDir = builder.Configuration[$"{FileStorage}:SettingsDir"];
            if (string.IsNullOrEmpty(settingsDir))
            {
                throw new InvalidOperationException("Settings path is not configured.");
            }
            Directory.CreateDirectory(settingsDir);

            var modelsDir = builder.Configuration[$"{FileStorage}:ModelsDir"];
            if (string.IsNullOrEmpty(modelsDir))
            {
                throw new InvalidOperationException("Models path is not configured.");
            }
            Directory.CreateDirectory(modelsDir);

            var workflowsDir = builder.Configuration[$"{FileStorage}:WorkflowsDir"];
            if (string.IsNullOrEmpty(workflowsDir))
            {
                throw new InvalidOperationException("Workflows path is not configured.");
            }
            Directory.CreateDirectory(workflowsDir);

            // Copy always seed workflow XML/TTL files from the SeedData/Workflows directory to the configured workflows directory
            var seedWorfklowsDir = Path.Combine(AppContext.BaseDirectory, "SeedData", "Workflows");
            if (Directory.Exists(seedWorfklowsDir))
            {
                foreach (var sourceFile in Directory.EnumerateFiles(seedWorfklowsDir, "*.xml"))
                {
                    var destFile = Path.Combine(workflowsDir, Path.GetFileName(sourceFile));
                    File.Copy(sourceFile, destFile, true);
                }

                foreach (var sourceFile in Directory.EnumerateFiles(seedWorfklowsDir, "*.ttl"))
                {
                    var destFile = Path.Combine(workflowsDir, Path.GetFileName(sourceFile));
                    File.Copy(sourceFile, destFile, true);
                }
            }

            var sparqlDir = builder.Configuration[$"{FileStorage}:SPARQLDir"];
            if (string.IsNullOrEmpty(sparqlDir))
            {
                throw new InvalidOperationException("SPARQL path is not configured.");
            }
            Directory.CreateDirectory(sparqlDir);

            // Copy always seed SPARQL XML/TTL files from the SeedData/SPARQL directory to the configured SPARQL directory
            var seedSPARQLDir = Path.Combine(AppContext.BaseDirectory, "SeedData", "SPARQL");
            if (Directory.Exists(seedSPARQLDir))
            {
                foreach (var sourceFile in Directory.EnumerateFiles(seedSPARQLDir, "*.xml"))
                {
                    var destFile = Path.Combine(sparqlDir, Path.GetFileName(sourceFile));
                    File.Copy(sourceFile, destFile, true);
                }

                foreach (var sourceFile in Directory.EnumerateFiles(seedSPARQLDir, "*.ttl"))
                {
                    var destFile = Path.Combine(sparqlDir, Path.GetFileName(sourceFile));
                    File.Copy(sourceFile, destFile, true);
                }
            }

            var shaclDir = builder.Configuration[$"{FileStorage}:SHACLDir"];
            if (string.IsNullOrEmpty(shaclDir))
            {
                throw new InvalidOperationException("SHACL path is not configured.");
            }
            Directory.CreateDirectory(shaclDir);

            // Copy always seed SHACL XML/TTL files from the SeedData/SHACL directory to the configured SHACL directory
            var seedSHACLDir = Path.Combine(AppContext.BaseDirectory, "SeedData", "SHACL");
            if (Directory.Exists(seedSHACLDir))
            {
                foreach (var sourceFile in Directory.EnumerateFiles(seedSHACLDir, "*.xml"))
                {
                    var destFile = Path.Combine(shaclDir, Path.GetFileName(sourceFile));
                    File.Copy(sourceFile, destFile, true);
                }

                foreach (var sourceFile in Directory.EnumerateFiles(seedSHACLDir, "*.ttl"))
                {
                    var destFile = Path.Combine(shaclDir, Path.GetFileName(sourceFile));
                    File.Copy(sourceFile, destFile, true);
                }
            }

            var idsDir = builder.Configuration[$"{FileStorage}:IDSDir"];
            if (string.IsNullOrEmpty(idsDir))
            {
                throw new InvalidOperationException("IDS path is not configured.");
            }
            Directory.CreateDirectory(idsDir);

            // Copy always seed IDS XML/TTL files from the SeedData/IDS directory to the configured IDS directory
            var seedIdsSourceDir = Path.Combine(AppContext.BaseDirectory, "SeedData", "IDS");
            if (Directory.Exists(seedIdsSourceDir))
            {
                foreach (var sourceFile in Directory.EnumerateFiles(seedIdsSourceDir, "*.ids"))
                {
                    var destFile = Path.Combine(idsDir, Path.GetFileName(sourceFile));
                    File.Copy(sourceFile, destFile, true);
                }
            }

            var logsDir = builder.Configuration[$"{FileStorage}:LogsDir"];
            if (string.IsNullOrEmpty(logsDir))
            {
                throw new InvalidOperationException("Logs path is not configured.");
            }
            Directory.CreateDirectory(logsDir);

            var dumpsDir = builder.Configuration[$"{FileStorage}:DumpsDir"];
            if (string.IsNullOrEmpty(dumpsDir))
            {
                throw new InvalidOperationException("Dumps path is not configured.");
            }
            Directory.CreateDirectory(dumpsDir);

            // Serilog
            builder.Host.UseSerilog((context, services, configuration) => configuration
                .ReadFrom.Configuration(context.Configuration)
                .WriteTo.File(Path.Combine(logsDir, "log.txt"), rollingInterval: RollingInterval.Day)
            );

            // SignalR Services
            builder.Services.AddSignalR(options =>
            {
                options.EnableDetailedErrors = true;
                options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
                options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                options.HandshakeTimeout = TimeSpan.FromSeconds(30);
                options.MaximumReceiveMessageSize = null; // Unlimited message size
            });
            builder.Services.AddSingleton<IConnectionStateService, ConnectionStateService>();
            builder.Services.AddSingleton<ISignalRStatusService, SignalRStatusService>();
            builder.Services.AddSingleton<IBblTableProvider, JsonBblTableProvider>();
            builder.Services.AddScoped<IBblRequirementService, BblRequirementService>();

            builder.Services.AddHttpContextAccessor();

            // Add services to the container.
            builder.Services.AddRazorPages();

            builder.Services.Configure<IISServerOptions>(options =>
            {
                options.MaxRequestBodySize = 2_147_483_648; // 2GB
            });

            builder.Services.Configure<KestrelServerOptions>(options =>
            {
                options.Limits.MaxRequestBodySize = 2_147_483_648; // 2GB
            });

            // For form uploads specifically
            builder.Services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 2_147_483_648; // 2GB
                options.ValueLengthLimit = 500 * 1024 * 1024;     // 1GB
            });

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddHttpClient();

            var app = builder.Build();

            var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
            lifetime.ApplicationStopping.Register(() =>
                Log.Warning("ApplicationStopping: shutdown requested (SIGTERM / host stop). Stack: {Trace}", Environment.StackTrace));
            lifetime.ApplicationStopped.Register(() => Log.Warning("ApplicationStopped."));

            // SignalR Hubs
            app.MapHub<StatusHub>("/statusHub");

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
            }
            else
            {
                app.UseDeveloperExceptionPage();
            }

            // Custom middleware to handle API errors with JSON responses
            app.Use(async (context, next) =>
            {
                try
                {
                    await next();
                }
                catch (Exception ex)
                {
                    // Check if this is an API request (has a handler query parameter)
                    if (context.Request.Query.ContainsKey("handler"))
                    {
                        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsJsonAsync(new { error = ex.Message });
                    }
                    else
                    {
                        throw; // Let the default error handler deal with it
                    }
                }
            });

            // Don't redirect to HTTPS on Linux (Docker) - requires certificates to be set up, which is not common in development environments.
            // In production, HTTPS should be handled by a reverse proxy like Nginx or Traefik.
            if (!isLinuxPlatform)
            {
                app.UseHttpsRedirection();
            }

            app.UseStaticFiles();

            // Custom MIME types and other configuration
            var extensionProvider = new FileExtensionContentTypeProvider();
            extensionProvider.Mappings.Add(".data", "application/octet-stream");
            extensionProvider.Mappings.Add(".binz", "application/octet-stream");
            extensionProvider.Mappings.Add(".ifc", "text/plain");
            extensionProvider.Mappings.Add(".step", "text/plain");
            extensionProvider.Mappings.Add(".stp", "text/plain");

            // Then protected viewer content only
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(Path.Combine(app.Environment.WebRootPath, "viewer")),
                RequestPath = "/viewer",
                ContentTypeProvider = extensionProvider,
                ServeUnknownFileTypes = true,
                OnPrepareResponse = ctx =>
                {
                    ctx.Context.Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
                    ctx.Context.Response.Headers["Pragma"] = "no-cache";
                    ctx.Context.Response.Headers["Expires"] = "0";
                }
            });

            app.UseRouting();

            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapRazorPages()
               .WithStaticAssets();

            app.Run();
        }
    }
}
