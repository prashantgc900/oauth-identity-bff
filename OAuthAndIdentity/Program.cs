using OAuthAndIdentity.Extensions;
using OAuthAndIdentity.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddValidatedOptions(builder.Configuration);
builder.Services.AddRateLimiting(builder.Configuration);
builder.Services.AddFrontEndCors(builder.Configuration);
builder.Services.AddIdentityAuth(builder.Configuration);
builder.Services.AddApplicationServices();

var app = builder.Build();
await app.SeedRolesAsync();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { };
