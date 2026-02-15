using Microsoft.EntityFrameworkCore;

namespace TestTask.Data;
using TestTask.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<UrlViewModel> Urls => Set<UrlViewModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UrlViewModel>().HasIndex(u => u.shortCode).IsUnique();
    }
}