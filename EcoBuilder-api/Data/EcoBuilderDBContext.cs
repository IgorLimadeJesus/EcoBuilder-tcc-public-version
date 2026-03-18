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
    public DbSet<SubscriptionModel> Subscriptions { get; set; }
    public DbSet<ProjectsModel> Projects { get; set; }
    public DbSet<UserMaterialsModel> Materials { get; set; }
    public DbSet<UserCategorysModel> Categorys { get; set; }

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

        modelBuilder.Entity<SubscriptionModel>(entity =>
        {
            entity.ToTable("subscriptions");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(e => e.PlanType).HasColumnName("plan_type").HasMaxLength(50).IsRequired();
            entity.Property(e => e.PaymentMethod).HasColumnName("payment_method").HasMaxLength(50);
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
            entity.Property(e => e.StripeCustomerId).HasColumnName("stripe_customer_id").HasMaxLength(255);
            entity.Property(e => e.StripeSubscriptionId).HasColumnName("stripe_subscription_id").HasMaxLength(255);
            entity.Property(e => e.StartedAt).HasColumnName("started_at").IsRequired();
            entity.Property(e => e.ExpiresAt).HasColumnName("expires_at");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").IsRequired();

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserModel>(entity =>
        {
            entity.Property(e => e.isSubscriber).HasColumnName("is_subscriber").HasDefaultValue(false);
            entity.Property(e => e.empresa).HasColumnName("empresa").HasMaxLength(255).HasDefaultValue("");
        });

        modelBuilder.Entity<ProjectsModel>(entity =>
        {
            entity.ToTable("projects");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
            entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(1000);
            entity.Property(e => e.Construction_area).HasColumnName("construction_area").IsRequired();
            entity.Property(e => e.Location).HasColumnName("location").HasMaxLength(255);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").IsRequired();
            entity.Property(e => e.UserId).HasColumnName("user_id").IsRequired();

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserMaterialsModel>(entity =>
        {
            entity.ToTable("user_materials");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
            entity.Property(e => e.Unit).HasColumnName("unit").HasMaxLength(50).IsRequired();
            entity.Property(e => e.Emission_factor).HasColumnName("emission_factor").IsRequired();
            entity.Property(e => e.Source).HasColumnName("source").HasMaxLength(255);
            entity.Property(e => e.Density).HasColumnName("density").IsRequired();
            entity.Property(e => e.Created_at).HasColumnName("created_at").IsRequired();
            entity.Property(e => e.UserId).HasColumnName("user_id").IsRequired();

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserCategorysModel>(entity =>
        {
            entity.ToTable("user_category_materials");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
            entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(1000);
            entity.Property(e => e.Created_at).HasColumnName("created_at").IsRequired();
            entity.Property(e => e.UserId).HasColumnName("user_id").IsRequired();

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}