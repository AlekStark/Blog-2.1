using Blog.Data;
using Blog.Models;
using Blog.Repositories;
using Blog.Services.Articles;
using Blog.ViewModels.Articles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Blog.API.Controllers;

[ApiController]
[Route("api/articles")]
public class ArticlesController : ControllerBase
{
    private readonly IArticleService _articles;
    private readonly IArticleFeedRepository _feed;
    private readonly BlogContext _context;

    public ArticlesController(IArticleService articles, IArticleFeedRepository feed, BlogContext context)
    {
        _articles = articles;
        _feed = feed;
        _context = context;
    }

    #region — Создание статьи

    /// <summary>
    /// POST: api/articles — создание статьи
    /// </summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateArticle([FromBody] ArticleCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Некорректные данные" });

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr) || !int.TryParse(uidStr, out int uid))
            return Unauthorized(new { message = "Требуется аутентификация" });

        var result = await _articles.CreateAsync(model, uid);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось создать статью" });

        return Ok(new { message = "Статья успешно создана" });
    }

    #endregion

    #region — Редактирование статьи

    /// <summary>
    /// PUT: api/articles/{id} — редактирование статьи
    /// </summary>
    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> EditArticle(string id, [FromBody] ArticleEditViewModel model)
    {
        int ArticleId = int.Parse(id);
        if (ArticleId != model.Id)
            return BadRequest(new { message = "ID статьи в URL и теле запроса не совпадают" });

        if (!ModelState.IsValid)
            return BadRequest(new { message = "Некорректные данные" });

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr) || !int.TryParse(uidStr, out int uid))
            return Unauthorized(new { message = "Требуется аутентификация" });

        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");
        var result = await _articles.EditAsync(ArticleId, model, uid, isAdminOrMod);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось обновить статью" });

        return Ok(new { message = "Статья успешно обновлена", articleId = ArticleId });
    }

    #endregion

    #region — Удаление статьи

    /// <summary>
    /// DELETE: api/articles/{id} — удаление статьи
    /// </summary>
    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteArticle(string id)
    {
        int ArticleId = int.Parse(id);
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr) || !int.TryParse(uidStr, out int uid))
            return Unauthorized(new { message = "Требуется аутентификация" });

        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");
        var result = await _articles.DeleteAsync(ArticleId, uid, isAdminOrMod);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Error ?? "Не удалось удалить статью" });

        return Ok(new { message = "Статья успешно удалена", articleId = ArticleId });
    }

    #endregion

    #region — Получение всех статей

    /// <summary>
    /// GET: api/articles — все статьи (доступно всем)
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllArticles()
    {
        var articles = await _feed.GetAllArticlesAsync();

        var result = articles.Select(a => new
        {
            a.Id,
            a.Title,
            a.Content,
            Author = a.Author != null ? new
            {
                a.Author.Id,
                a.Author.Username,
                a.Author.Email
            } : null,
            Tags = a.ArticleTags.Select(at => new
            {
                at.Tag.Id,
                at.Tag.Name
            }).ToList(),
            a.CreatedAt,
            a.UpdatedAt
        }).ToList();

        return Ok(result);
    }

    #endregion

    #region — Получение статей автора

    /// <summary>
    /// GET: api/articles/author/{authorId} — статьи конкретного автора
    /// </summary>
    [AllowAnonymous]
    [HttpGet("author/{authorId}")]
    public async Task<IActionResult> GetByAuthor(string authorId)
    {
        int AuthorId = int.Parse(authorId);
        var authorExists = await _context.Users.AnyAsync(u => u.Id == AuthorId);
        if (!authorExists)
            return NotFound(new { message = "Автор не найден" });

        var articles = await _context.Articles
            .Where(a => a.AuthorId == AuthorId)
            .Include(a => a.Author)
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .Select(a => new
            {
                a.Id,
                a.Title,
                a.Content,
                Author = a.Author != null ? new
                {
                    a.Author.Id,
                    a.Author.Username,
                    a.Author.Email
                } : null,
                Tags = a.ArticleTags.Select(at => new
                {
                    at.Tag.Id,
                    at.Tag.Name
                }).ToList(),
                a.CreatedAt,
                a.UpdatedAt
            })
            .ToListAsync();

        return Ok(articles);
    }

    #endregion
}