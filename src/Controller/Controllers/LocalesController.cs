using Idtp.Controller.Models;
using Idtp.Entity.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Controllers;

public sealed record LocalesCatalogDto(
    string DefaultLocale,
    IReadOnlyList<SupportedLocaleInfo> Locales);

[ApiController]
[Route("api/v1/locales")]
[AllowAnonymous]
public sealed class LocalesController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<LocalesCatalogDto>(StatusCodes.Status200OK)]
    public IActionResult ListSupportedLocales() =>
        Ok(ApiResponse.Ok(new LocalesCatalogDto(
            DefaultLocale: LocaleCode.Default.Value,
            Locales: LocaleCode.SupportedLocales)));
}
