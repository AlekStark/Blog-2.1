using Blog.Models;
using Blog.Repositories;
using Blog.Services.Roles;
using Blog.Services.Users;
using Blog.Services.Validation;
using Blog.Utils;
using Blog.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Blog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;
    private readonly IAuthService _auth;
    private readonly IUserFeedRepository _userFeed;

    public UsersController(IUserService users, IAuthService auth, IUserFeedRepository userFeed)
    {
        _users = users;
        _auth = auth;
        _userFeed = userFeed;
    }

    #region — Регистрация

    /// <summary>
    /// POST: api/Users/register — регистрация нового пользователя
    /// </summary>
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterViewModel model)
    {
        if (!ModelState.IsValid) return BadRequest(new { message = "Некорректные данные" });

        var usernameTaken = await _users.ExistsByUsernameAsync(model.Username);
        if (usernameTaken)
        {
            ModelState.AddModelError("Username", "Пользователь с таким логином уже существует");
            return BadRequest(ModelState);
        }

        var emailTaken = await _users.ExistsByEmailAsync(model.Email);
        if (emailTaken)
        {
            ModelState.AddModelError("Email", "Пользователь с таким email уже существует");
            return BadRequest(ModelState);
        }

        Result<int> result = await _auth.RegisterAsync(model);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось создать пользователя" });

        return Ok(new { message = "Пользователь успешно создан", userId = result.Value, role = "Пользователь" });
    }

    #endregion

    #region — Редактирование

    /// <summary>
    /// PUT: api/Users/{id} — редактирование пользователя
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> EditUser(string id, [FromBody] EditUserViewModel model)
    {
        int UserId = int.Parse(id);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId))
            return Unauthorized(new { message = "Требуется аутентификация" });

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = int.Parse(currentUserId) == UserId;
        if (!isAdmin && !isOwner)
            return Forbid();

        var result = await _users.EditAsync(UserId, model, int.Parse(currentUserId), isAdmin);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось обновить пользователя" });

        return Ok(new { message = "Пользователь успешно обновлён", userId = UserId });
    }

    #endregion

    #region — Удаление

    /// <summary>
    /// DELETE: api/Users/{id} — удаление пользователя (только админ)
    /// </summary>
    [Authorize(Roles = "Администратор")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(string id)
    {
        int UserId = int.Parse(id);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId) || !User.IsInRole("Администратор"))
            return Forbid();

        if (!int.TryParse(currentUserId, out int currentUserIdInt))
            return Forbid();

        var result = await _users.DeleteAsync(UserId, currentUserIdInt);
        if (!result.IsSuccess)
            return NotFound(new { message = result.Error ?? "Пользователь не найден" });

        return Ok(new { message = "Пользователь успешно удалён", userId = id });
    }

    #endregion

    #region — Получение всех пользователей

    /// <summary>
    /// GET: api/Users — список всех пользователей (только админ)
    /// </summary>
    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public async Task<IActionResult> GetAllUser()
    {
        var users = await _userFeed.GetAllUsersAsync();
        return Ok(users);
    }

    #endregion

    #region — Получение пользователя по id

    /// <summary>
    /// GET: api/Users/{id} — пользователь по id (владелец или админ)
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetByUserId([FromRoute] string id)
    {
        int UserId = int.Parse(id);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId))
            return Unauthorized(new { message = "Требуется аутентификация" });

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = int.Parse(currentUserId) == UserId;

        if (!isAdmin && !isOwner)
            return Forbid();

        var user = await _users.GetByIdAsync(UserId);
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        return Ok(user);
    }

    #endregion
}