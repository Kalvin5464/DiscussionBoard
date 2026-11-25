using Microsoft.AspNetCore.Authorization;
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

            string logPath = Path.Combine(builder.Environment.ContentRootPath, "Logs", "discussionboard-.json");

            builder.Configuration["Serilog:WriteTo:1:Args:configure:0:Args:path"] = logPath;
            builder.Services.AddSerilog((services, configuration) => configuration
                .ReadFrom.Configuration(builder.Configuration)
            );

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                                   throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddScoped<DiscussionThreadService>();

            builder.Services.AddScoped<PostService>();

            builder.Services.AddScoped<ForumService>();

            builder.Services.AddScoped<IUserProfileService, UserProfileService>();

            builder.Services.AddScoped<IApplicationAuthorizationService, ApplicationAuthorizationService>();

            builder.Services.AddScoped<IAuthorizationHandler, IsOwnerOrAdminHandler>();

            builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
                    options.SignIn.RequireConfirmedAccount = !builder.Environment.IsDevelopment())
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(ApplicationAuthorizationPolicies.IsOwnerOrAdmin, policy =>
                    policy.Requirements.Add(new IsOwnerOrAdminRequirement()));
            });

            builder.Services.AddRazorPages(options =>
            {
                options.Conventions.AuthorizeFolder("/Forums");
                options.Conventions.AuthorizeFolder("/Discussions");
                options.Conventions.AuthorizePage("/MyProfile");
            });

            builder.Services.AddSingleton<ILogReader, JsonLogReader>();

            var app = builder.Build();

            if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
            {
                if (!app.Environment.IsDevelopment())
                {
                    throw new InvalidOperationException("This bootstrap tool is Development-only.");
                }
                await AdminBootstrapper.BootstrapAsync(
                    app.Services,
                    app.Configuration["BootstrapAdmin:Email"]
                );
                return;
            }

            if (app.Environment.IsDevelopment())
            {
                await DevelopmentSeedService.SeedAsync(app.Services);
            }
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.Use(async (context, next) =>
            {
                context.Response.Headers["Content-Security-Policy"] =
                    "frame-ancestors 'none';";

                context.Response.Headers["X-Frame-Options"] = "DENY";

                context.Response.Headers["X-Content-Type-Options"] = "nosniff";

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
