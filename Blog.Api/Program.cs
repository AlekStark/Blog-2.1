using Blog.Data;
using Blog.Repositories;
using Blog.Services.Articles;
using Blog.Services.Comments;
using Blog.Services.Logger;
using Blog.Services.Roles;
using Blog.Services.Tags;
using Blog.Services.Users;
using Blog.Services.Validation;
using Blog.ViewModels.Articles;
using Blog.ViewModels.Roles;
using Blog.ViewModels.Tags;
using Blog.ViewModels.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using System.Text.Json.Serialization;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddDbContext<BlogContext>(options =>
    options.UseSqlite("Data Source=..\\Blog\\blog.db"));

builder.Services.AddScoped<IArticleService, ArticleService>();
builder.Services.AddScoped<ITagService, TagService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IValidator<ArticleCreateViewModel>, ArticleValidator>();
builder.Services.AddScoped<IArticleEditValidator, ArticleValidator>();
builder.Services.AddScoped<IValidator<EditUserViewModel>, UserValidator>();
builder.Services.AddScoped<IValidator<TagCreateViewModel>, TagValidator>();
builder.Services.AddScoped<IValidator<TagEditViewModel>, TagEditValidator>();
builder.Services.AddScoped<IValidator<RoleCreateViewModel>, RoleValidator>();

builder.Services.AddScoped<IArticleFeedRepository, ArticleFeedRepository>();
builder.Services.AddScoped<ITagFeedRepository, TagFeedRepository>();
builder.Services.AddScoped<IRoleFeedRepository, RoleFeedRepository>();
builder.Services.AddScoped<ICommentFeedRepository, CommentFeedRepository>();
builder.Services.AddScoped<IUserFeedRepository, UserFeedRepository>();

builder.Services.AddSingleton<IUserActionLogger, UserActionLogger>();
builder.Services.AddHttpContextAccessor();

var tokenKey = builder.Configuration.GetSection("AppSettings:Token").Value
    ?? throw new InvalidOperationException("Ключ AppSettings:Token не настроен!");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(tokenKey))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

var app = builder.Build();

app.MapOpenApi();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Blog.Api v1");
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

internal sealed class BearerSecuritySchemeTransformer(
    IAuthenticationSchemeProvider authSchemeProvider) : IOpenApiDocumentTransformer
{
    public async Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken ct)
    {
        var schemes = await authSchemeProvider.GetAllSchemesAsync();
        if (!schemes.Any(s => s.Name == JwtBearerDefaults.AuthenticationScheme))
            return;

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Введите JWT токен без префикса Bearer"
        };

        foreach (var pathItem in document.Paths.Values)
        {
            if (pathItem.Operations is null) continue;
            foreach (var op in pathItem.Operations.Values)
            {
                op.Security ??= [];
                op.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
            }
        }
    }
}