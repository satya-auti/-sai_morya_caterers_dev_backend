using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaiMoryaCaterers.Domain.Entities;

namespace SaiMoryaCaterers.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.LastName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.FullName).HasMaxLength(210).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.NormalizedEmail).HasMaxLength(256).IsRequired();
        builder.Property(u => u.PrimaryMobile).HasMaxLength(20).IsRequired();
        builder.Property(u => u.AlternateMobile).HasMaxLength(20);
        builder.Property(u => u.WhatsAppNumber).HasMaxLength(20);
        builder.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(u => u.PasswordResetTokenHash).HasMaxLength(128);

        builder.Property(u => u.RowVersion).IsRowVersion();

        builder.HasIndex(u => u.NormalizedEmail).IsUnique();
        builder.HasIndex(u => u.PrimaryMobile).IsUnique();
        builder.HasIndex(u => u.Status);

        builder.HasQueryFilter(u => !u.IsDeleted);
    }
}

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).HasMaxLength(50).IsRequired();
        builder.Property(r => r.NormalizedName).HasMaxLength(50).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(250);
        builder.HasIndex(r => r.NormalizedName).IsUnique();
    }
}

public class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles");
        builder.HasKey(ur => new { ur.UserId, ur.RoleId });

        builder.HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(rt => rt.Id);

        builder.Property(rt => rt.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(rt => rt.ReplacedByTokenHash).HasMaxLength(128);
        builder.Property(rt => rt.CreatedByIp).HasMaxLength(64);
        builder.Property(rt => rt.RevokedByIp).HasMaxLength(64);
        builder.Property(rt => rt.ReasonRevoked).HasMaxLength(250);

        builder.HasIndex(rt => rt.TokenHash).IsUnique();
        builder.HasIndex(rt => rt.UserId);

        builder.HasOne(rt => rt.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class LoginHistoryConfiguration : IEntityTypeConfiguration<LoginHistory>
{
    public void Configure(EntityTypeBuilder<LoginHistory> builder)
    {
        builder.ToTable("LoginHistories");
        builder.HasKey(lh => lh.Id);

        builder.Property(lh => lh.IdentifierAttempted).HasMaxLength(256).IsRequired();
        builder.Property(lh => lh.FailureReason).HasMaxLength(250);
        builder.Property(lh => lh.IpAddress).HasMaxLength(64);
        builder.Property(lh => lh.UserAgent).HasMaxLength(512);

        builder.HasIndex(lh => lh.UserId);
        builder.HasIndex(lh => lh.AttemptedAtUtc);

        builder.HasOne(lh => lh.User)
            .WithMany(u => u.LoginHistories)
            .HasForeignKey(lh => lh.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class CustomerProfileConfiguration : IEntityTypeConfiguration<CustomerProfile>
{
    public void Configure(EntityTypeBuilder<CustomerProfile> builder)
    {
        builder.ToTable("CustomerProfiles");
        builder.HasKey(cp => cp.Id);

        builder.Property(cp => cp.CustomerCode).HasMaxLength(30).IsRequired();
        builder.Property(cp => cp.AddressLine1).HasMaxLength(250).IsRequired();
        builder.Property(cp => cp.AddressLine2).HasMaxLength(250);
        builder.Property(cp => cp.VillageOrCity).HasMaxLength(120).IsRequired();
        builder.Property(cp => cp.Taluka).HasMaxLength(120).IsRequired();
        builder.Property(cp => cp.District).HasMaxLength(120).IsRequired();
        builder.Property(cp => cp.State).HasMaxLength(100).IsRequired();
        builder.Property(cp => cp.PinCode).HasMaxLength(10).IsRequired();

        builder.HasIndex(cp => cp.CustomerCode).IsUnique();
        builder.HasIndex(cp => cp.UserId).IsUnique();

        builder.HasOne(cp => cp.User)
            .WithOne(u => u.CustomerProfile)
            .HasForeignKey<CustomerProfile>(cp => cp.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ManagerProfileConfiguration : IEntityTypeConfiguration<ManagerProfile>
{
    public void Configure(EntityTypeBuilder<ManagerProfile> builder)
    {
        builder.ToTable("ManagerProfiles");
        builder.HasKey(mp => mp.Id);

        builder.Property(mp => mp.ManagerCode).HasMaxLength(30).IsRequired();
        builder.Property(mp => mp.Department).HasMaxLength(120);
        builder.Property(mp => mp.MonthlySalary).HasPrecision(18, 2);
        builder.Property(mp => mp.Notes).HasMaxLength(1000);

        builder.HasIndex(mp => mp.ManagerCode).IsUnique();
        builder.HasIndex(mp => mp.UserId).IsUnique();

        builder.HasOne(mp => mp.User)
            .WithOne(u => u.ManagerProfile)
            .HasForeignKey<ManagerProfile>(mp => mp.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class EmployeeProfileConfiguration : IEntityTypeConfiguration<EmployeeProfile>
{
    public void Configure(EntityTypeBuilder<EmployeeProfile> builder)
    {
        builder.ToTable("EmployeeProfiles");
        builder.HasKey(ep => ep.Id);

        builder.Property(ep => ep.EmployeeCode).HasMaxLength(30).IsRequired();
        builder.Property(ep => ep.ProfilePhotoUrl).HasMaxLength(500);
        builder.Property(ep => ep.Address).HasMaxLength(300).IsRequired();
        builder.Property(ep => ep.VillageOrCity).HasMaxLength(120).IsRequired();
        builder.Property(ep => ep.Taluka).HasMaxLength(120).IsRequired();
        builder.Property(ep => ep.District).HasMaxLength(120).IsRequired();
        builder.Property(ep => ep.State).HasMaxLength(100).IsRequired();
        builder.Property(ep => ep.PinCode).HasMaxLength(10).IsRequired();
        builder.Property(ep => ep.DefaultDailyRate).HasPrecision(18, 2);
        builder.Property(ep => ep.DefaultOvertimeRate).HasPrecision(18, 2);
        builder.Property(ep => ep.EmergencyContactName).HasMaxLength(150);
        builder.Property(ep => ep.EmergencyContactNumber).HasMaxLength(20);
        builder.Property(ep => ep.BankAccountDetails).HasMaxLength(500);
        builder.Property(ep => ep.UpiId).HasMaxLength(120);
        builder.Property(ep => ep.Notes).HasMaxLength(1000);

        builder.HasIndex(ep => ep.EmployeeCode).IsUnique();
        builder.HasIndex(ep => ep.UserId).IsUnique();

        builder.HasOne(ep => ep.User)
            .WithOne(u => u.EmployeeProfile)
            .HasForeignKey<EmployeeProfile>(ep => ep.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(al => al.Id);

        builder.Property(al => al.Action).HasMaxLength(100).IsRequired();
        builder.Property(al => al.EntityName).HasMaxLength(120).IsRequired();
        builder.Property(al => al.EntityId).HasMaxLength(100).IsRequired();
        builder.Property(al => al.IpAddress).HasMaxLength(64);

        builder.HasIndex(al => al.UserId);
        builder.HasIndex(al => al.CreatedAtUtc);
    }
}
