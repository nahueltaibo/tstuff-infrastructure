using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Infrastructure.Data.Postgres.Configuration;
using TStuff.Infrastructure.Data.Postgres.Repositories;

namespace TStuff.Infrastructure.Data.Postgres
{
    public static class ConfigurationExtensions
    {
        /// <summary>
        /// Registers TStuff Postgres repositories and infrastructure in the DI container.
        /// You must provide your own DbContext that inherits from TStuffDbContext.
        /// </summary>
        /// <typeparam name="TContext">Your DbContext type that inherits from TStuffDbContext</typeparam>
        public static IServiceCollection AddTStuffPostgresRepositories<TContext>(
            this IServiceCollection services, 
            string connectionString)
            where TContext : TStuffDbContext
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string cannot be null or empty", nameof(connectionString));
            }

            // Register settings
            services.AddSingleton(new PostgresDbSettings { ConnectionString = connectionString });

            // Register your DbContext with Npgsql
            services.AddDbContext<TContext>(options =>
            {
                options.UseNpgsql(connectionString);
            });

            // Register base TStuffDbContext as an alias to your context
            services.AddScoped<TStuffDbContext>(provider => provider.GetRequiredService<TContext>());

            // Register repositories
            services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyPostgresRepository<>));
            services.AddScoped(typeof(IRepository<>), typeof(PostgresRepository<>));

            return services;
        }

        /// <summary>
        /// Applies all pending EF Core migrations to the database.
        /// This will create the database if it doesn't exist and apply all migrations.
        /// Run this on application startup before using the database.
        /// </summary>
        /// <typeparam name="TContext">Your DbContext type that inherits from TStuffDbContext</typeparam>
        public static async Task ApplyPostgresMigrationsAsync<TContext>(this IHost host)
            where TContext : TStuffDbContext
        {
            using var scope = host.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<TContext>();
            await context.Database.MigrateAsync();
        }

        /// <summary>
        /// Ensures the database is created with the current schema.
        /// WARNING: This does NOT use migrations. Only use for development/testing.
        /// For production, use ApplyPostgresMigrationsAsync() instead.
        /// </summary>
        /// <typeparam name="TContext">Your DbContext type that inherits from TStuffDbContext</typeparam>
        [Obsolete("Use ApplyPostgresMigrationsAsync for production. This method does NOT apply migrations and may cause schema drift.")]
        public static async Task EnsureDatabaseCreatedAsync<TContext>(this IHost host)
            where TContext : TStuffDbContext
        {
            using var scope = host.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<TContext>();
            await context.Database.EnsureCreatedAsync();
        }
    }
}
