using Idtp.Controller.Extensions;
using Idtp.Service.Dtos.Geography;
using Idtp.Service.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/geography")]
public sealed class GeographyController(IGeographyService geographyService) : ControllerBase
{
    [HttpGet("countries")]
    [ProducesResponseType(typeof(IReadOnlyList<RegionNodeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListCountries(
        [FromQuery] string? locale,
        CancellationToken cancellationToken)
    {
        var result = await geographyService.ListCountriesAsync(locale, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("regions")]
    [ProducesResponseType(typeof(IReadOnlyList<RegionNodeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListRegions(
        [FromQuery(Name = "parent_id")] Guid? parentId,
        [FromQuery(Name = "country_id")] Guid? countryId,
        [FromQuery] string? level,
        [FromQuery] string? search,
        [FromQuery] string? locale,
        CancellationToken cancellationToken)
    {
        var result = await geographyService.ListRegionsAsync(
            parentId,
            countryId,
            level,
            search,
            locale,
            cancellationToken);

        return result.ToActionResult(this);
    }

    [HttpGet("regions/{id:guid}")]
    [ProducesResponseType(typeof(RegionDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRegionDetail(
        Guid id,
        [FromQuery] string? locale,
        CancellationToken cancellationToken)
    {
        var result = await geographyService.GetRegionDetailAsync(id, locale, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("tree")]
    [ProducesResponseType(typeof(IReadOnlyList<RegionTreeNodeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetTree(
        [FromQuery(Name = "country_id")] Guid? countryId,
        [FromQuery] string? locale,
        CancellationToken cancellationToken)
    {
        var result = await geographyService.GetActiveTreeAsync(countryId, locale, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("nationalities")]
    [ProducesResponseType(typeof(IReadOnlyList<NationalityDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListNationalities(
        [FromQuery] string? locale,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var result = await geographyService.ListNationalitiesAsync(locale, search, cancellationToken);
        return result.ToActionResult(this);
    }
}
