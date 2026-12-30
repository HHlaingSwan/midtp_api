using Idtp.Controller.Authentication;
using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Controller.Models;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.AdminUsers;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Idempotent]
[Route("api/v1/admin")]
[RequirePermission(PlatformPermissions.UsersManage)]
public sealed class AdminUsersController(
    IAdminUserService adminUserService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("users")]
    [ProducesResponseType(typeof(PagedResponse<AdminUserSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListUsers(
        [FromQuery] string? audience,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int? page,
        [FromQuery(Name = "page_size")] int? pageSize,
        CancellationToken cancellationToken)
    {
        var result = await adminUserService.ListUsersAsync(
            audience,
            status,
            search,
            new PaginationParams(page, pageSize),
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("users/{id:guid}")]
    [ProducesResponseType(typeof(AdminUserDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken cancellationToken)
    {
        var result = await adminUserService.GetUserByIdAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("users")]
    [Idempotent(Required = true)]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateStaffUser(
        [FromBody] CreateStaffUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminUserService.CreateStaffUserAsync(currentUser, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/admin/users/{created.Id}", "Internal staff account created successfully.");
    }

    [HttpPatch("users/{id:guid}/status")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserStatus(
        Guid id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminUserService.UpdateUserStatusAsync(currentUser, id, request, cancellationToken);
        return result.ToActionResult(this, "User account status updated successfully.");
    }

    [HttpPut("users/{id:guid}/roles")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserRoles(
        Guid id,
        [FromBody] UpdateUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminUserService.UpdateUserRolesAsync(currentUser, id, request, cancellationToken);
        return result.ToActionResult(this, "User roles updated successfully.");
    }

    [HttpPut("users/{id:guid}/regions")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserRegions(
        Guid id,
        [FromBody] UpdateUserRegionsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminUserService.UpdateUserRegionsAsync(currentUser, id, request, cancellationToken);
        return result.ToActionResult(this, "Assigned regions updated successfully.");
    }

    [HttpPut("users/{id:guid}/categories")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserCategories(
        Guid id,
        [FromBody] UpdateUserCategoriesRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminUserService.UpdateUserCategoriesAsync(currentUser, id, request, cancellationToken);
        return result.ToActionResult(this, "Assigned categories updated successfully.");
    }
}
