using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Identity.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Identity.Application.Roles.Commands.CreateRole;

public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, Guid>
{
    private readonly IIdentityDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateRoleCommandHandler(IIdentityDbContext db, ICurrentUserService currentUser)
    { _db = db; _currentUser = currentUser; }

    private static readonly HashSet<string> ReservedRoleNames =
        new(StringComparer.OrdinalIgnoreCase) { "SuperAdmin", "PlatformAdmin" };

    private static readonly HashSet<string> SuperAdminOnlyPermissions =
        new(StringComparer.OrdinalIgnoreCase) { "settings.system.manage" };

    public async Task<Guid> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        if (ReservedRoleNames.Contains(request.Name))
            throw new BusinessRuleException($"'{request.Name}' is a reserved system role name and cannot be created.");

        var nameExists = await _db.Roles.AnyAsync(r => r.Name == request.Name && r.OrganizationId == _currentUser.OrganizationId, cancellationToken);
        if (nameExists) throw new BusinessRuleException($"A role named '{request.Name}' already exists.");

        var role = Role.Create(request.Name, request.Description, _currentUser.OrganizationId);

        foreach (var permId in request.PermissionIds)
        {
            var permission = await _db.Permissions.FirstOrDefaultAsync(p => p.Id == permId, cancellationToken)
                ?? throw new NotFoundException("Permission", permId);
            if (permission.Code.StartsWith("platform.", StringComparison.OrdinalIgnoreCase)
                || SuperAdminOnlyPermissions.Contains(permission.Code))
                throw new BusinessRuleException($"Permission '{permission.Code}' is restricted to SuperAdmin roles.");
            role.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permId });
        }

        _db.Roles.Add(role);
        await _db.SaveChangesAsync(cancellationToken);
        return role.Id;
    }
}
