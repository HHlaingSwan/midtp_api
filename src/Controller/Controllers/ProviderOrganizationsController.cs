using Idtp.Controller.Extensions;
using Idtp.Controller.Filters;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Organizations;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[Authorize]
[Idempotent]
[Route("api/v1/provider/organizations")]
public sealed class ProviderOrganizationsController(
    IProviderOrganizationService providerOrganizationService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrganizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListMyOrganizations(CancellationToken cancellationToken)
    {
        var result = await providerOrganizationService.ListMyOrganizationsAsync(currentUser.UserId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrganizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMyOrganization(Guid id, CancellationToken cancellationToken)
    {
        var result = await providerOrganizationService.GetMyOrganizationAsync(currentUser.UserId, id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateMyOrganization(
        Guid id,
        [FromBody] UpdateProviderOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await providerOrganizationService.UpdateMyOrganizationAsync(
            currentUser.UserId,
            id,
            request,
            cancellationToken);

        return result.ToActionResult(this, "Organization profile saved successfully.");
    }

    [HttpPut("{id:guid}/credentials")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateCredentials(
        Guid id,
        [FromBody] UpdateOrganizationCredentialsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await providerOrganizationService.UpdateCredentialsAsync(
            currentUser.UserId,
            id,
            request,
            cancellationToken);

        return result.ToActionResult(this, "Business licenses and credentials saved successfully.");
    }

    [HttpGet("{id:guid}/members")]
    [ProducesResponseType(typeof(IReadOnlyList<OrganizationMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListMembers(Guid id, CancellationToken cancellationToken)
    {
        var result = await providerOrganizationService.ListMembersAsync(currentUser.UserId, id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("{id:guid}/members/invite")]
    [ProducesResponseType(typeof(InviteMemberResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> InviteMember(
        Guid id,
        [FromBody] InviteOrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await providerOrganizationService.InviteMemberAsync(
            currentUser.UserId,
            id,
            request,
            cancellationToken);

        return result.ToCreatedResult(this, created => $"/api/v1/provider/organizations/{id}/members/{created.Member.Id}", "Staff invitation sent successfully.");
    }

    [HttpPatch("{id:guid}/members/{memberId:guid}")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMember(
        Guid id,
        Guid memberId,
        [FromBody] UpdateOrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await providerOrganizationService.UpdateMemberAsync(
            currentUser.UserId,
            id,
            memberId,
            request,
            cancellationToken);

        return result.ToActionResult(this, "Team member access updated successfully.");
    }

    [HttpGet("invitations/me")]
    [ProducesResponseType(typeof(IReadOnlyList<PendingInvitationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListMyInvitations(CancellationToken cancellationToken)
    {
        var result = await providerOrganizationService.ListMyPendingInvitationsAsync(currentUser.UserId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpPost("invitations/{token}/accept")]
    [ProducesResponseType(typeof(MutationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcceptInvitation(string token, CancellationToken cancellationToken)
    {
        var result = await providerOrganizationService.AcceptInvitationAsync(currentUser.UserId, token, cancellationToken);
        return result.ToActionResult(this, "Invitation accepted. You now have access to this organization.");
    }
}
