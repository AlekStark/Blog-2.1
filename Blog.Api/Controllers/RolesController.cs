using Blog.Data;
using Blog.Repositories;
using Blog.Services.Roles;
using Blog.ViewModels.Roles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers.API;

[ApiController]
[Route("api/Roles")]
public class RolesController : ControllerBase
{
    private readonly BlogContext _context;
    private readonly IRoleService _service;
    private readonly IRoleFeedRepository _roleFeed;

    public RolesController(BlogContext context, IRoleService service, IRoleFeedRepository roleFeed)
    {
        _context = context;
        _service = service;
        _roleFeed = roleFeed;
    }

    #region — Список ролей

    /// <summary>
    /// GET: api/Roles — список всех ролей (только админ)
    /// </summary>
    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public async Task<IActionResult> AllRoles()
    {
        var roles = await _roleFeed.GetAllRolesAsync();
        return Ok(roles);
    }

    #endregion

    #region — Создание роли

    /// <summary>
    /// POST: api/Roles — создание роли (только админ)
    /// </summary>
    [Authorize(Roles = "Администратор")]
    [HttpPost]
    public async Task<IActionResult> CreateRole([FromBody] RoleCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Некорректные данные" });

        var result = await _service.CreateAsync(model);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось создать роль" });

        return Ok(new { message = "Роль успешно создана" });
    }

    #endregion

    #region — Удаление роли

    /// <summary>
    /// DELETE: api/Roles/{id} — удаление роли (только админ)
    /// </summary>
    [Authorize(Roles = "Администратор")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRole(string id)
    {
        int RoleId = int.Parse(id);
        var result = await _service.DeleteAsync(RoleId);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось удалить роль" });

        return Ok(new { message = "Роль успешно удалена", roleId = RoleId });
    }

    #endregion

    #region — Редактирование роли

    /// <summary>
    /// PUT: api/Roles/{id} — редактирование роли (только админ)
    /// </summary>
    [Authorize(Roles = "Администратор")]
    [HttpPut("{id}")]
    public async Task<IActionResult> EditRole(string id, [FromBody] RoleCreateViewModel model)
    {
        int RoleId = int.Parse(id);
        if (RoleId != model.Id)
            return BadRequest(new { message = "ID роли в URL и теле запроса не совпадают" });

        if (!ModelState.IsValid)
            return BadRequest(new { message = "Некорректные данные" });

        var role = await _context.Roles.FindAsync(RoleId);
        if (role == null)
            return NotFound(new { message = "Роль не найдена" });

        if (role.Name == "Администратор")
            return BadRequest(new { message = "Базовую роль «Администратор» нельзя изменить" });

        var result = await _service.EditAsync(RoleId, model);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось обновить роль" });

        return Ok(new { message = "Роль успешно обновлена", roleId = RoleId });
    }

    #endregion
}