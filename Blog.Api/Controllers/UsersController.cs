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

    [HttpPut("{id}")]
    public async Task<IActionResult> EditUser(int id, [FromBody] EditUserViewModel model)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId))
            return Unauthorized(new { message = "Требуется аутентификация" });

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = int.Parse(currentUserId) == id;
        if (!isAdmin && !isOwner)
            return Forbid();

        var result = await _users.EditAsync(id, model, int.Parse(currentUserId), isAdmin);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось обновить пользователя" });

        return Ok(new { message = "Пользователь успешно обновлён", userId = id });
    }

    [Authorize(Roles = "Администратор")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId) || !User.IsInRole("Администратор"))
            return Forbid();

        if (!int.TryParse(currentUserId, out int currentUserIdInt))
            return Forbid();                       // ← 1. не-числовой claim → 403, не 500

        var result = await _users.DeleteAsync(id, currentUserIdInt);   // ← 2. второй аргумент — int, не string
        if (!result.IsSuccess)
            return NotFound(new { message = result.Error ?? "Пользователь не найден" });

        return Ok(new { message = "Пользователь успешно удалён", userId = id });
    }

    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public async Task<IActionResult> GetAllUser()
    {
        var users = await _userFeed.GetAllUsersAsync();
        return Ok(users);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByUserId(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId))
            return Unauthorized(new { message = "Требуется аутентификация" });

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = int.Parse(currentUserId) == id;

        if (!isAdmin && !isOwner)
            return Forbid();

        var user = await _users.GetByIdAsync(id);
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        return Ok(user);
    }
}