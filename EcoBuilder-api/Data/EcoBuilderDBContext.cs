namespace EcoBuilder_api.Data;

using EcoBuilder_api.Objects.Models;
using Microsoft.EntityFrameworkCore;

public class EcoBuilderDBContext : DbContext
{
    public EcoBuilderDBContext(DbContextOptions<EcoBuilderDBContext> options) : base(options)
    {
    }

    public DbSet<UserModel> Users { get; set; }
    public DbSet<SessionsModel> Sessions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserModel>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(e => e.id);

            entity.Property(e => e.id).HasColumnName("id");
            entity.Property(e => e.name).HasColumnName("name").HasMaxLength(120).IsRequired();
            entity.Property(e => e.email).HasColumnName("email").HasMaxLength(200).IsRequired();
            entity.Property(e => e.password_hash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();

            entity.HasIndex(e => e.email).IsUnique();
        });

        modelBuilder.Entity<SessionsModel>(entity =>
        {
            entity.ToTable("sessions");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(e => e.Token).HasColumnName("token").IsRequired();
            entity.Property(e => e.ExpiresAt).HasColumnName("expires_at").IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(e => e.IpAddress).HasColumnName("ip_address").HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasColumnName("user_agent").HasMaxLength(500);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}