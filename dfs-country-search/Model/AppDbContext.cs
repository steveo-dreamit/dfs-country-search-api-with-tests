using dfs_country_search.Entities;
using Microsoft.EntityFrameworkCore;

namespace dfs_country_search.Model
{
    public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
                        : DbContext(options)
    {
        public DbSet<Countries> Items => Set<Countries>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Countries>(entity =>
            {
                entity.PrimitiveCollection(country => country.Languages);
                entity.PrimitiveCollection(country => country.Landmarks);
                entity.OwnsOne(country => country.Currency);
            });
        }
    }
}
