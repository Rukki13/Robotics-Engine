using Microsoft.EntityFrameworkCore;
namespace TruOS.Auth.Server.Data;
public class AuthDbContext : DbContext
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<RefreshTokenEntity> RefreshTokens => Set<RefreshTokenEntity>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<UserEntity>().HasIndex(u => u.Email).IsUnique();
        b.Entity<RefreshTokenEntity>().HasIndex(r => r.TokenHash);
    }
}
