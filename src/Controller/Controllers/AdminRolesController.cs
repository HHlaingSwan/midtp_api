using Idtp.Controller.Authentication;
using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.AdminUsers;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Idempotent]
[Route("api/v1/admin/roles")]
public sealed class AdminRolesController(
    IRoleService roleService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("permissions")]
    [RequirePermission($"{PlatformPermissions.RolesManage},{PlatformPermissions.UsersManage}")]
    [ProducesResponseType(typeof(IReadOnlyList<PermissionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListPermissions(
        [FromQuery] string? scope,
        CancellationToken cancellationToken)
    {
        var result = await roleService.ListPermissionsAsync(scope, cancellationToken);
        return result.ToActionResult(this, "Permissions loaded.");
    }

    [HttpGet]
    [RequirePermission($"{PlatformPermissions.RolesManage},{PlatformPermissions.UsersManage}")]
    [ProducesResponseType(typeof(IReadOnlyList<RoleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListRoles(
        [FromQuery] string? scope,
        CancellationToken cancellationToken)
    {
        var result = await roleService.ListRolesAsync(scope, cancellationToken);
        return result.ToActionResult(this, "Roles loaded.");
    }

    [HttpGet("{id:guid}")]
    [RequirePermission($"{PlatformPermissions.RolesManage},{PlatformPermissions.UsersManage}")]
    [ProducesResponseType(typeof(RoleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoleById(Guid id, CancellationToken cancellationToken)
    {
        var result = await roleService.GetRoleByIdAsync(id, cancellationToken);
        return result.ToActionResult(this, "Role loaded.");
    }

    [HttpPost]
    [RequirePermission(PlatformPermissions.RolesManage)]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateRole(
        [FromBody] CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await roleService.CreateRoleAsync(currentUser, request, cancellationToken);
        return result.ToCreatedResult(this, r => $"/api/v1/admin/roles/{r.Id}", "Role created successfully.");
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(PlatformPermissions.RolesManage)]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateRole(
        Guid id,
        [FromBody] UpdateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await roleService.UpdateRoleAsync(currentUser, id, request, cancellationToken);
        return result.ToActionResult(this, "Role updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(PlatformPermissions.RolesManage)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteRole(Guid id, CancellationToken cancellationToken)
    {
        var result = await roleService.DeleteRoleAsync(currentUser, id, cancellationToken);
        return result.ToActionResult(this, "Role deleted successfully.");
    }
}
