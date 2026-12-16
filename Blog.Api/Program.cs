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
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();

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

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "v1"); 
});

app.UseAuthentication(); 
app.UseAuthorization();

app.MapControllers();

app.Run();