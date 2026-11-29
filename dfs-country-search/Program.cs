
using dfs_country_search.Application.Interfaces;
using dfs_country_search.Application.Managers;
using dfs_country_search.Application.Services;
using dfs_country_search.Entities;
using dfs_country_search.Model;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace dfs_country_search
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(builder.Configuration.GetConnectionString("Default")));
            builder.Services.AddScoped<ICountrySearchService, CountrySearchService>();
            builder.Services.AddScoped<ICountrySearchManager, CountrySearchManager>();

            // Add services to the container.

            builder.Services.AddControllers();            
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            await using (var scope = app.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                await db.Database.EnsureCreatedAsync();

                if (!await db.Items.AnyAsync())
                {
                    var path = Path.Combine(app.Environment.ContentRootPath, "Data", "countries.json");

                    if (File.Exists(path))
                    {
                        var json = await File.ReadAllTextAsync(path);
                        var items = JsonSerializer.Deserialize<List<Countries>>(json, JsonOptions) ?? [];

                        if (items is { Count: > 0 })
                        {
                            db.Items.AddRange(items);
                            await db.SaveChangesAsync();
                        }
                    }
                }
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseAuthorization();
            app.MapControllers();

            app.Run();
        }

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };
    }
}