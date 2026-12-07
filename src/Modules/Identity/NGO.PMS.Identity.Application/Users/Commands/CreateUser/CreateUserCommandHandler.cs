using System.Security.Cryptography;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Identity.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Identity.Application.Users.Commands.CreateUser;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, Guid>
{
    private readonly IIdentityDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IEmailService _emailService;
    private readonly IPasswordHasher _passwordHasher;

    public CreateUserCommandHandler(
        IIdentityDbContext db, 
        ICurrentUserService currentUser, 
        IEmailService emailService,
        IPasswordHasher passwordHasher)
    {
        _db = db;
        _currentUser = currentUser;
        _emailService = emailService;
        _passwordHasher = passwordHasher;
    }

    public async Task<Guid> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var emailExists = await _db.Users
            .AnyAsync(u => u.Email == request.Email.ToLowerInvariant().Trim()
                        && u.OrganizationId == _currentUser.OrganizationId, cancellationToken);

        if (emailExists)
            throw new BusinessRuleException($"A user with email '{request.Email}' already exists in this organization.");

        var user = User.Create(request.Email, request.FirstName, request.LastName, _currentUser.OrganizationId);
        user.UpdateProfile(request.FirstName, request.LastName, request.Phone, request.OfficeId);
        user.UpdateEmploymentDetails(
            request.MiddleName,
            request.DateOfBirth,
            request.Gender,
            request.Address,
            request.EmployeeId,
            request.EmploymentDate,
            request.LevelOfEducation,
            request.Qualification,
            request.BasicSalary,
            request.ManagerId,
            request.ProfilePhotoUrl,
            request.Region,
            request.OfficeLevel);

        // Assign roles
        foreach (var roleId in request.RoleIds)
        {
            var roleExists = await _db.Roles.AnyAsync(r => r.Id == roleId, cancellationToken);
            if (!roleExists) throw new NotFoundException("Role", roleId);

            _db.UserRoles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = roleId,
                AssignedBy = _currentUser.UserId
            });
        }

        string? setupEmailToken = null;

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            user.SetPassword(_passwordHasher.Hash(request.Password));
        }
        else
        {
            // Generate setup password token — email is sent after commit so the token exists in DB first
            setupEmailToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            var tokenHash = Convert.ToBase64String(
                System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(setupEmailToken)));

            await _db.PasswordResetTokens.AddAsync(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = tokenHash,
                Purpose = "password_setup",
                ExpiresAt = DateTimeOffset.UtcNow.AddHours(48)
            }, cancellationToken);
        }

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        // Send email after successful commit so the token is persisted before the link is sent
        if (setupEmailToken is not null)
            await _emailService.SendPasswordSetupEmailAsync(user.Email, user.FirstName, setupEmailToken, cancellationToken);

        return user.Id;
    }
}
