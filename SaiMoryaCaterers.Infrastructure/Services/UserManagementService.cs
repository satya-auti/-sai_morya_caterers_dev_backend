using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Users;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class UserManagementService : IUserManagementService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IDateTimeService _dateTimeService;

    public UserManagementService(
        IApplicationDbContext dbContext,
        IPasswordHasher<User> passwordHasher,
        IDateTimeService dateTimeService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _dateTimeService = dateTimeService;
    }

    public async Task<PagedResult<UserListItemDto>> GetUsersAsync(UserQueryRequest query, CancellationToken cancellationToken = default)
    {
        var usersQuery = _dbContext.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            usersQuery = usersQuery.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                u.PrimaryMobile.Contains(term));
        }

        if (query.Status.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.Status == query.Status.Value);
        }

        if (query.Role.HasValue)
        {
            var roleName = query.Role.Value.ToString().ToUpperInvariant();
            usersQuery = usersQuery.Where(u => u.UserRoles.Any(ur => ur.Role.NormalizedName == roleName));
        }

        usersQuery = query.SortBy?.ToLower() switch
        {
            "fullname" => query.SortDescending ? usersQuery.OrderByDescending(u => u.FullName) : usersQuery.OrderBy(u => u.FullName),
            "email" => query.SortDescending ? usersQuery.OrderByDescending(u => u.Email) : usersQuery.OrderBy(u => u.Email),
            "status" => query.SortDescending ? usersQuery.OrderByDescending(u => u.Status) : usersQuery.OrderBy(u => u.Status),
            _ => query.SortDescending ? usersQuery.OrderBy(u => u.CreatedAtUtc) : usersQuery.OrderByDescending(u => u.CreatedAtUtc)
        };

        var totalCount = await usersQuery.CountAsync(cancellationToken);
        var items = await usersQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserListItemDto(
                u.Id,
                u.FullName,
                u.Email,
                u.PrimaryMobile,
                u.UserRoles.Select(ur => ur.Role.Name).ToArray(),
                u.Status,
                u.CreatedAtUtc,
                u.LastLoginAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserListItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        };
    }

    public async Task<UserListItemDto> CreateUserAsync(CreateUserRequest request, Guid adminUserId, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var mobile = request.PrimaryMobile.Trim();

        if (await _dbContext.Users.IgnoreQueryFilters().AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            throw new BusinessRuleException("A user with this email already exists.");
        }

        if (await _dbContext.Users.IgnoreQueryFilters().AnyAsync(u => u.PrimaryMobile == mobile, cancellationToken))
        {
            throw new BusinessRuleException("A user with this mobile number already exists.");
        }

        var roleName = request.Role.ToString().ToUpperInvariant();
        var role = await _dbContext.Roles.FirstOrDefaultAsync(r => r.NormalizedName == roleName, cancellationToken)
            ?? throw new NotFoundException(nameof(Role), request.Role);

        var now = _dateTimeService.UtcNow;
        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            FullName = $"{request.FirstName.Trim()} {request.LastName.Trim()}",
            Email = request.Email.Trim().ToLowerInvariant(),
            NormalizedEmail = normalizedEmail,
            PrimaryMobile = mobile,
            AlternateMobile = request.AlternateMobile?.Trim(),
            WhatsAppNumber = request.WhatsAppNumber?.Trim(),
            Status = AccountStatus.Active
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);

        await _dbContext.Users.AddAsync(user, cancellationToken);
        await _dbContext.UserRoles.AddAsync(new UserRole
        {
            UserId = user.Id,
            RoleId = role.Id,
            AssignedAtUtc = now,
            AssignedBy = adminUserId
        }, cancellationToken);

        if (request.Role == UserRoleType.Manager)
        {
            var count = await _dbContext.ManagerProfiles.CountAsync(cancellationToken) + 1;
            await _dbContext.ManagerProfiles.AddAsync(new ManagerProfile
            {
                UserId = user.Id,
                ManagerCode = $"SMC-MGR-{count:D4}",
                Department = request.Department?.Trim(),
                MonthlySalary = request.MonthlySalary,
                JoiningDate = DateOnly.FromDateTime(_dateTimeService.IstNow)
            }, cancellationToken);
        }
        else if (request.Role == UserRoleType.Employee)
        {
            var count = await _dbContext.EmployeeProfiles.CountAsync(cancellationToken) + 1;
            await _dbContext.EmployeeProfiles.AddAsync(new EmployeeProfile
            {
                UserId = user.Id,
                EmployeeCode = $"SMC-EMP-{count:D4}",
                EmployeeType = request.EmployeeType ?? EmployeeType.DailyWage,
                SkillCategory = request.SkillCategory ?? EmployeeSkillCategory.Other,
                DefaultDailyRate = request.DefaultDailyRate ?? 0m,
                DefaultOvertimeRate = request.DefaultOvertimeRate ?? 0m,
                Address = request.Address?.Trim() ?? string.Empty,
                VillageOrCity = request.VillageOrCity?.Trim() ?? string.Empty,
                Taluka = request.Taluka?.Trim() ?? string.Empty,
                District = request.District?.Trim() ?? string.Empty,
                State = request.State?.Trim() ?? "Maharashtra",
                PinCode = request.PinCode?.Trim() ?? string.Empty,
                JoiningDate = DateOnly.FromDateTime(_dateTimeService.IstNow),
                EmergencyContactName = request.EmergencyContactName?.Trim(),
                EmergencyContactNumber = request.EmergencyContactNumber?.Trim(),
                UpiId = request.UpiId?.Trim()
            }, cancellationToken);
        }
        else if (request.Role == UserRoleType.Customer)
        {
            var count = await _dbContext.CustomerProfiles.CountAsync(cancellationToken) + 1;
            await _dbContext.CustomerProfiles.AddAsync(new CustomerProfile
            {
                UserId = user.Id,
                CustomerCode = $"SMC-CUST-{count:D4}",
                AddressLine1 = request.Address?.Trim() ?? string.Empty,
                VillageOrCity = request.VillageOrCity?.Trim() ?? string.Empty,
                Taluka = request.Taluka?.Trim() ?? string.Empty,
                District = request.District?.Trim() ?? string.Empty,
                State = request.State?.Trim() ?? "Maharashtra",
                PinCode = request.PinCode?.Trim() ?? string.Empty,
                RegistrationDateUtc = now
            }, cancellationToken);
        }

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            UserId = adminUserId,
            Action = "CreateUser",
            EntityName = nameof(User),
            EntityId = user.Id.ToString(),
            NewValuesJson = $"{{\"email\":\"{user.Email}\",\"role\":\"{role.Name}\"}}",
            CreatedAtUtc = now
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new UserListItemDto(
            user.Id,
            user.FullName,
            user.Email,
            user.PrimaryMobile,
            [role.Name],
            user.Status,
            user.CreatedAtUtc,
            user.LastLoginAtUtc);
    }

    public async Task<UserListItemDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, Guid adminUserId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), userId);

        var mobile = request.PrimaryMobile.Trim();
        if (await _dbContext.Users.AnyAsync(u => u.Id != userId && u.PrimaryMobile == mobile, cancellationToken))
        {
            throw new BusinessRuleException("Another user already uses this mobile number.");
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.FullName = $"{user.FirstName} {user.LastName}";
        user.PrimaryMobile = mobile;
        user.AlternateMobile = request.AlternateMobile?.Trim();
        user.WhatsAppNumber = request.WhatsAppNumber?.Trim();

        var targetRoleName = request.Role.ToString().ToUpperInvariant();
        if (!user.UserRoles.Any(ur => ur.Role.NormalizedName == targetRoleName))
        {
            var newRole = await _dbContext.Roles.FirstOrDefaultAsync(r => r.NormalizedName == targetRoleName, cancellationToken)
                ?? throw new NotFoundException(nameof(Role), request.Role);

            user.UserRoles.Clear();
            user.UserRoles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = newRole.Id,
                AssignedAtUtc = _dateTimeService.UtcNow,
                AssignedBy = adminUserId
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new UserListItemDto(
            user.Id,
            user.FullName,
            user.Email,
            user.PrimaryMobile,
            user.UserRoles.Select(ur => ur.Role.Name).ToArray(),
            user.Status,
            user.CreatedAtUtc,
            user.LastLoginAtUtc);
    }

    public async Task UpdateUserStatusAsync(Guid userId, UpdateUserStatusRequest request, Guid adminUserId, CancellationToken cancellationToken = default)
    {
        if (userId == adminUserId && request.Status != AccountStatus.Active)
        {
            throw new BusinessRuleException("You cannot deactivate your own admin account.");
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), userId);

        var oldStatus = user.Status;
        user.Status = request.Status;
        if (request.Status == AccountStatus.Active)
        {
            user.FailedLoginAttempts = 0;
            user.LockoutEndUtc = null;
        }

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            UserId = adminUserId,
            Action = "UpdateUserStatus",
            EntityName = nameof(User),
            EntityId = user.Id.ToString(),
            OldValuesJson = $"{{\"status\":\"{oldStatus}\"}}",
            NewValuesJson = $"{{\"status\":\"{request.Status}\"}}",
            CreatedAtUtc = _dateTimeService.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AdminResetPasswordAsync(Guid userId, AdminResetPasswordRequest request, Guid adminUserId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), userId);

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            UserId = adminUserId,
            Action = "AdminResetPassword",
            EntityName = nameof(User),
            EntityId = user.Id.ToString(),
            CreatedAtUtc = _dateTimeService.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LoginHistoryDto>> GetUserLoginHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoginHistories
            .AsNoTracking()
            .Where(lh => lh.UserId == userId)
            .OrderByDescending(lh => lh.AttemptedAtUtc)
            .Take(50)
            .Select(lh => new LoginHistoryDto(
                lh.Id,
                lh.IdentifierAttempted,
                lh.IsSuccess,
                lh.FailureReason,
                lh.IpAddress,
                lh.AttemptedAtUtc))
            .ToListAsync(cancellationToken);
    }
}
