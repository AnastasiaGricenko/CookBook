using CookBook.Api.Domain;
using CookBook.Api.Domain.Entities;
using CookBook.Api.Domain.Services;
using CookBook.Api.Presentation.Contracts;
using CookBook.Api.Presentation.Mapping;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CookBook.Api.Presentation.Controllers;

/// <summary>Админ-панель: список пользователей и управление блокировкой.</summary>
[Route("api/v1/admin")]
[Authorize(Roles = UserRoles.Admin)]
public sealed class AdminController(IUserAdminService adminService) : ApiControllerBase
{
    /// <summary>Все пользователи с признаком блокировки.</summary>
    [HttpGet("users")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<AdminUserDto>>> Users()
    {
        var users = await adminService.ListAsync(HttpContext.RequestAborted);
        var items = users.Select(DtoMapper.ToAdminDto).ToList();

        return Ok(items);
    }

    /// <summary>Ставит или снимает блокировку пользователя.</summary>
    [HttpPatch("users/{id}/ban")]
    [ProducesResponseType(typeof(AdminUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminUserDto>> SetBan(
        string id,
        [FromBody] SetBanRequest? request)
    {
        var userId = ParseId(id);
        var body = Body(request);

        if (body.IsBanned is not { } isBanned)
        {
            throw DomainValidationException.InvalidForm(
                new Dictionary<string, string[]> { ["isBanned"] = [ValidationTexts.Required] });
        }

        var user = await adminService.SetBannedAsync(
            CurrentUserId,
            userId,
            isBanned,
            HttpContext.RequestAborted);

        return Ok(DtoMapper.ToAdminDto(user));
    }
}
