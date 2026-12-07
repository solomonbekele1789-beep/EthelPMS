using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Identity.Domain.Entities;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Identity.Application.Roles.Commands.UpdateRole;

public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand>
{
    private readonly IIdentityDbContext _db;
    public UpdateRoleCommandHandler(IIdentityDbContext db) => _db = db;

    private static readonly HashSet<string> ReservedRoleNames =
        new(StringComparer.OrdinalIgnoreCase) { "SuperAdmin", "PlatformAdmin" };

    private static readonly HashSet<string> SuperAdminOnlyPermissions =
        new(StringComparer.OrdinalIgnoreCase) { "settings.system.manage" };

    public async Task Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await _db.Roles.Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("Role", request.Id);

        if (role.IsSystemRole) throw new BusinessRuleException("System roles cannot be modified.");

        if (ReservedRoleNames.Contains(request.Name))
            throw new BusinessRuleException($"'{request.Name}' is a reserved system role name and cannot be used.");

        // Validate all permissions exist and are allowed for tenant roles
        var newPermissions = new List<RolePermission>(request.PermissionIds.Count);
        foreach (var permId in request.PermissionIds)
        {
            var permission = await _db.Permissions.FirstOrDefaultAsync(p => p.Id == permId, cancellationToken)
                ?? throw new NotFoundException("Permission", permId);
            if (permission.Code.StartsWith("platform.", StringComparison.OrdinalIgnoreCase)
                || SuperAdminOnlyPermissions.Contains(permission.Code))
                throw new BusinessRuleException($"Permission '{permission.Code}' is restricted to SuperAdmin roles.");
            newPermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permId });
        }

        role.Update(request.Name, request.Description);
        role.RolePermissions.Clear();
        foreach (var rp in newPermissions)
            role.RolePermissions.Add(rp);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
