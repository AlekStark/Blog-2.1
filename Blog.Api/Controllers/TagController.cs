using Blog.Repositories;
using Blog.Services.Tags;
using Blog.ViewModels.Tags;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers.API;

[ApiController]
[Route("api/Tag")]
public class TagController : ControllerBase
{
    private readonly ITagService _service;
    private readonly ITagFeedRepository _tagFeed;

    public TagController(ITagService service, ITagFeedRepository tagFeed)
    {
        _service = service;
        _tagFeed = tagFeed;
    }

    #region — Создание тега

    /// <summary>
    /// POST: api/Tag — создание тега (только админ или модератор)
    /// </summary>
    [Authorize(Roles = "Администратор,Модератор")]
    [HttpPost]
    public async Task<IActionResult> CreateTag([FromBody] TagCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Некорректные данные" });

        var result = await _service.CreateAsync(model);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось создать тег" });

        return Ok(new { message = "Тег успешно создан" });
    }

    #endregion

    #region — Редактирование тега

    /// <summary>
    /// PUT: api/Tag/{id} — редактирование тега (только админ или модератор)
    /// </summary>
    [Authorize(Roles = "Администратор,Модератор")]
    [HttpPut("{id}")]
    public async Task<IActionResult> EditTag(string id, [FromBody] TagCreateViewModel model)
    {
        int TagId = int.Parse(id);
        if (TagId != model.Id)
            return BadRequest(new { message = "ID тега в URL и теле запроса не совпадают" });

        if (!ModelState.IsValid)
            return BadRequest(new { message = "Некорректные данные" });

        var result = await _service.EditAsync(TagId, model);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось обновить тег" });

        return Ok(new { message = "Тег успешно обновлён", tagId = TagId });
    }

    #endregion

    #region — Удаление тега

    /// <summary>
    /// DELETE: api/Tag/{id} — удаление тега (только админ или модератор)
    /// </summary>
    [Authorize(Roles = "Администратор,Модератор")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTag(string id)
    {
        int TagId = int.Parse(id);
        var result = await _service.DeleteAsync(TagId);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось удалить тег" });

        return Ok(new { message = "Тег успешно удалён", tagId = TagId });
    }

    #endregion

    #region — Получение всех тегов

    /// <summary>
    /// GET: api/Tag — все теги (доступно всем)
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllTag()
    {
        var tags = await _tagFeed.GetAllTagsForListAsync();
        return Ok(tags);
    }

    #endregion

    #region — Получение тега по id

    /// <summary>
    /// GET: api/Tag/{id} — один тег по id (доступно всем)
    /// </summary>
    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetByTagId(string id)
    {
        int TagId = int.Parse(id);
        var tag = await _tagFeed.GetByIdAsync(TagId);
        if (tag == null)
            return NotFound(new { message = "Тег не найден" });

        return Ok(tag);
    }

    #endregion
}