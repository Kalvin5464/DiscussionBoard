using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DiscussionBoard.Authorization;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Serilog;
using Serilog.Formatting.Compact;

namespace DiscussionBoard
{

    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            string logPath = Path.Combine(
                builder.Environment.ContentRootPath,
                "Logs",
                "discussionboard-.json");

            builder.Configuration[
                "Serilog:WriteTo:1:Args:configure:0:Args:path"
            ] = logPath;

            builder.Services.AddSerilog((services, configuration) =>
                configuration.ReadFrom.Configuration(
                    builder.Configuration));

            var connectionString =
                builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(
                options => options.UseSqlite(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddScoped<DiscussionThreadService>();

            builder.Services.AddScoped<PostService>();

            builder.Services.AddScoped<ForumService>();

            builder.Services.AddScoped<RecycleBinService>();

            builder.Services.AddScoped<StatisticsService>();

            builder.Services.AddScoped<
                IUserProfileService,
                UserProfileService>();

            builder.Services.AddScoped<
                IApplicationAuthorizationService,
                ApplicationAuthorizationService>();

            builder.Services.AddScoped<
                IAuthorizationHandler,
                IsOwnerOrAdminHandler>();

            builder.Services.AddDefaultIdentity<ApplicationUser>(
                    options =>
                        options.SignIn.RequireConfirmedAccount =
                            !builder.Environment.IsDevelopment())
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(
                    ApplicationAuthorizationPolicies.IsOwnerOrAdmin,
                    policy => policy.Requirements.Add(
                        new IsOwnerOrAdminRequirement()));
            });

            builder.Services.AddRazorPages(options =>
            {
                options.Conventions.AuthorizeFolder("/Forums");
                options.Conventions.AuthorizeFolder("/Discussions");
                options.Conventions.AuthorizePage("/MyProfile");
            });

            builder.Services.AddSingleton<ILogReader, JsonLogReader>();

            string knownProxy =
                builder.Configuration.GetValue<string?>("KnownProxy")
                ?? "172.30.50.10";

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders =
                    ForwardedHeaders.XForwardedFor |
                    ForwardedHeaders.XForwardedProto;

                options.KnownProxies.Add(IPAddress.Parse(knownProxy));

                options.ForwardLimit = 1;
            });

            var app = builder.Build();
        if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
            {
                if (!app.Environment.IsDevelopment())
                {
                    throw new InvalidOperationException(
                        "This bootstrap tool is Development-only.");
                }

                await AdminBootstrapper.BootstrapAsync(
                    app.Services,
                    app.Configuration["BootstrapAdmin:Email"]);

                return;
            }

            bool seedAdmin = app.Configuration.GetValue(
                "DatabaseInitialization:SeedAdmin", true);

            using (var scope = app.Services.CreateScope())
            {
                try
                {
                    var db = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    db.Database.Migrate();

                    app.Logger.LogInformation(
                        "Database migrations applied");
                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(
                        ex,
                        "Database migration failed");

                    throw;
                }

                if (seedAdmin)
                {
                    try
                    {
                        var roles = scope.ServiceProvider
                            .GetRequiredService<RoleManager<IdentityRole>>();

                        if (!await roles.RoleExistsAsync(
                                ApplicationRoles.Admin))
                        {
                            var result = await roles.CreateAsync(
                                new IdentityRole(ApplicationRoles.Admin));

                            if (!result.Succeeded)
                            {
                                throw new InvalidOperationException(
                                    "Unable to create Admin role");
                            }

                            app.Logger.LogInformation(
                                "Admin role created");
                        }
                    }
                    catch (Exception ex)
                    {
                        app.Logger.LogCritical(
                            ex,
                            "Role initialization failed");

                        throw;
                    }

                    try
                    {
                        var email =
                            app.Configuration["AdminAccount:Email"];

                        var password =
                            app.Configuration["AdminAccount:Password"];

                        if (email is not null || password is not null)
                        {
                            if (string.IsNullOrWhiteSpace(email) ||
                                string.IsNullOrWhiteSpace(password) ||
                                !new EmailAddressAttribute().IsValid(email))
                            {
                                throw new InvalidOperationException(
                                    "Invalid administrator configuration");
                            }

                            var users = scope.ServiceProvider
                                .GetRequiredService<
                                    UserManager<ApplicationUser>>();

                            var admin = await users.FindByEmailAsync(email);

                            if (admin is null)
                            {
                                admin = new ApplicationUser
                                {
                                    UserName = email,
                                    Email = email,
                                    EmailConfirmed = true
                                };

                                var created = await users.CreateAsync(
                                    admin,
                                    password);
                                    if (!created.Succeeded)
                                {
                                    var errors = string.Join("; ",
                                        created.Errors.Select(
                                            error => error.Description));

                                    throw new InvalidOperationException(
                                        $"Administrator creation failed: {errors}");
                                }

                                var assigned = await users.AddToRoleAsync(
                                    admin,
                                    ApplicationRoles.Admin);

                                if (!assigned.Succeeded)
                                {
                                    var removed =
                                        await users.DeleteAsync(admin);

                                    if (!removed.Succeeded)
                                    {
                                        throw new InvalidOperationException(
                                            "Administrator cleanup failed; seek help");
                                    }

                                    throw new InvalidOperationException(
                                        "Administrator role assignment failed");
                                }

                                app.Logger.LogInformation(
                                    "Initial administrator account created");
                            }
                            else
                            {
                                app.Logger.LogInformation(
                                    "Configured administrator account already exists. " +
                                    "No account changes were made.");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        app.Logger.LogCritical(
                            ex,
                            "Administrator seeding failed");

                        throw;
                    }
                }
            }

            if (app.Environment.IsDevelopment())
            {
                await DevelopmentSeedService.SeedAsync(
                    app.Services);
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Error");
            }

            app.UseForwardedHeaders();

            app.UseRouting();

            app.Use(async (context, next) =>
            {
                context.Response.Headers["Content-Security-Policy"] =
                    "frame-ancestors 'none'; " +
                    "base-uri 'self'; " +
                    "form-action 'self'; " +
                    "object-src 'none';";

                context.Response.Headers["X-Frame-Options"] =
                    "DENY";

                context.Response.Headers["X-Content-Type-Options"] =
                    "nosniff";

                context.Response.Headers["Permissions-Policy"] =
                    "camera=(), microphone=(), geolocation=()";

                context.Response.Headers["Cross-Origin-Resource-Policy"] =
                    "same-origin";

                context.Response.Headers["Cross-Origin-Embedder-Policy"] =
                    "require-corp";

                context.Response.Headers["Content-Security-Policy-Report-Only"] =
                    "default-src 'self'; " +
                    "script-src 'self'; " +
                    "style-src 'self'; " +
                    "img-src 'self' data:; " +
                    "font-src 'self'; " +
                    "connect-src 'self'; " +
                    "object-src 'none'; " +
                    "base-uri 'self'; " +
                    "form-action 'self'; " +
                    "frame-ancestors 'none';";

                await next();
            });

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapRazorPages()
                .WithStaticAssets();

            await app.RunAsync();
        }
    }
}
