using Blog.Repositories;
using Blog.Services.Comments;
using Blog.ViewModels.Comments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Blog.Controllers.API;

[ApiController]
[Route("api/Comment")]
public class CommentController : ControllerBase
{
    private readonly ICommentService _comments;
    private readonly ICommentFeedRepository _commentFeed;

    public CommentController(ICommentService comments, ICommentFeedRepository commentFeed)
    {
        _comments = comments;
        _commentFeed = commentFeed;
    }

    #region — Создание комментария

    /// <summary>
    /// POST: api/Comment — создание комментария
    /// </summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateComment([FromBody] CommentCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Некорректные данные" });

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr) || !int.TryParse(uidStr, out int uid))
            return Unauthorized(new { message = "Требуется аутентификация" });

        var result = await _comments.CreateAsync(model, uid);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось создать комментарий" });

        return Ok(new { message = "Комментарий успешно создан" });
    }

    #endregion

    #region — Редактирование комментария

    /// <summary>
    /// PUT: api/Comment/{id} — редактирование комментария
    /// </summary>
    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> EditComment(string id, [FromBody] CommentEditViewModel model)
    {
        int CommentId = int.Parse(id);
        if (CommentId != model.Id)
            return BadRequest(new { message = "ID комментария в URL и теле запроса не совпадают" });

        if (!ModelState.IsValid)
            return BadRequest(new { message = "Некорректные данные" });

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr) || !int.TryParse(uidStr, out int uid))
            return Unauthorized(new { message = "Требуется аутентификация" });

        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");
        var result = await _comments.EditAsync(CommentId, model, uid, isAdminOrMod);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось обновить комментарий" });

        return Ok(new { message = "Комментарий успешно обновлён", commentId = CommentId });
    }

    #endregion

    #region — Удаление комментария

    /// <summary>
    /// DELETE: api/Comment/{id} — удаление комментария
    /// </summary>
    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteComment(string id)
    {
        int CommentId = int.Parse(id);
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr) || !int.TryParse(uidStr, out int uid))
            return Unauthorized(new { message = "Требуется аутентификация" });

        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");
        var result = await _comments.DeleteAsync(CommentId, uid, isAdminOrMod);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось удалить комментарий" });

        return Ok(new { message = "Комментарий успешно удалён", commentId = CommentId });
    }

    #endregion

    #region — Получение всех комментариев

    /// <summary>
    /// GET: api/Comment — все комментарии (доступно всем)
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllComment()
    {
        var comments = await _commentFeed.GetAllCommentsAsync();
        return Ok(comments);
    }

    #endregion

    #region — Получение комментария по id

    /// <summary>
    /// GET: api/Comment/{id} — один комментарий по id (доступно всем)
    /// </summary>
    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetCommentById(string id)
    {
        int CommentId = int.Parse(id);
        var comment = await _commentFeed.GetCommentByIdAsync(CommentId);
        if (comment == null)
            return NotFound(new { message = "Комментарий не найден" });

        return Ok(comment);
    }

    #endregion
}