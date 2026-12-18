using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Identity.Domain.Entities;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Identity.Application.Auth.Commands.Login;

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly IIdentityDbContext _db;
    private readonly IJwtTokenService _jwtService;
    private readonly IPasswordHasher _passwordHasher;

    public LoginCommandHandler(IIdentityDbContext db, IJwtTokenService jwtService, IPasswordHasher passwordHasher)
    {
        _db = db;
        _jwtService = jwtService;
        _passwordHasher = passwordHasher;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .IgnoreQueryFilters()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role).ThenInclude(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => !u.IsDeleted && u.Email == request.Email.ToLowerInvariant().Trim(), cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

        if (!user.IsActive)
            throw new ForbiddenException("Account is deactivated. Contact your administrator.");

        if (user.IsLockedOut)
            throw new AccountLockedException("Account is temporarily locked. Try again later.", user.LockoutEnd?.UtcDateTime);

        if (string.IsNullOrEmpty(user.PasswordHash) || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            user.RecordFailedLogin();
            await _db.SaveChangesAsync(cancellationToken);
            if (user.IsLockedOut)
                throw new AccountLockedException("Account locked due to too many failed attempts. Try again in 15 minutes.", user.LockoutEnd?.UtcDateTime);
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        user.RecordSuccessfulLogin();

        var activeRoles = user.UserRoles
            .Where(ur => ur.Role is not null && !ur.Role.IsDeleted)
            .Select(ur => ur.Role)
            .ToList();

        var permissions = activeRoles
            .SelectMany(r => r.RolePermissions)
            .Select(rp => rp.Permission.Code)
            .Distinct()
            .ToList();

        var roles = activeRoles.Select(r => r.Name).ToList();

        var org = await _db.Organizations.FirstOrDefaultAsync(o => o.Id == user.OrganizationId, cancellationToken);
        var office = user.OfficeId.HasValue
            ? await _db.Offices.IgnoreQueryFilters().FirstOrDefaultAsync(o => !o.IsDeleted && o.Id == user.OfficeId, cancellationToken)
            : null;

        var accessToken = _jwtService.GenerateAccessToken(user, permissions, roles);
        var refreshToken = _jwtService.GenerateRefreshToken();
        var expiresAt = DateTimeOffset.UtcNow.AddDays(7);

        await _jwtService.StoreRefreshTokenAsync(user.Id, refreshToken, request.DeviceInfo ?? "unknown", expiresAt, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var profile = new LoginUserProfile(
            user.Id, user.Email, user.FirstName, user.LastName,
            user.OrganizationId, org?.Name ?? string.Empty,
            user.OfficeId, office?.Name,
            roles, permissions);

        return new LoginResponse(accessToken, refreshToken, profile, ExpiresIn: 1800);
    }
}
