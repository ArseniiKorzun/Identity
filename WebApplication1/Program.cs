using Cinema.Business;
using Cinema.Business.Services;
using Cinema.Domain;
using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using WebApplication1.Authorization;
using WebApplication1.Services;
using WebApplication1.Contracts;
using WebApplication1.Validations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
        };
        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];
        return Task.CompletedTask;
    });
});
builder.Services.AddAutoMapper(cfg => { }, typeof(Program).Assembly);

builder.Services.AddBusiness(builder.Configuration.GetConnectionString("DefaultConnection"));
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<IValidator<TokenRequest>, TokenRequestValidator>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? string.Empty)),
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.ManageMovies, policy => policy.RequireRole(Roles.Manager, Roles.Admin));
    options.AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(Roles.Admin));
});

builder.Services.AddScoped<IValidator<IdentityRegisterRequest>, RegisterRequestValidator>();
builder.Services.AddScoped<IValidator<IdentityLoginRequest>, IdentityLoginRequestValidator>();
builder.Services.AddScoped<IValidator<CreateMovieRequest>, CreateMovieRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateMovieRequest>, UpdateMovieRequestValidator>();
builder.Services.AddScoped<IValidator<CreateMovieCommentRequest>, CreateMovieCommentRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateMovieCommentRequest>, UpdateMovieCommentRequestValidator>();
builder.Services.AddScoped<IValidator<CreateMovieSessionRequest>, CreateMovieSessionRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateMovieSessionRequest>, UpdateMovieSessionRequestValidator>();
builder.Services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateProfileRequest>, UpdateProfileRequestValidator>();
builder.Services.AddScoped<IValidator<CreateMovieSuggestionRequest>, CreateMovieSuggestionRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateSuggestionStatusRequest>, UpdateSuggestionStatusRequestValidator>();
builder.Services.AddScoped<IValidator<AssignRoleRequest>, AssignRoleRequestValidator>();
builder.Services.AddScoped<IValidator<RefreshTokenRequest>, RefreshTokenRequestValidator>();

builder.Services.AddCors(options =>
    options.AddPolicy("ReactClient", policy =>
        policy.WithOrigins(builder.Configuration.GetSection("ClientOrigins").Get<string[]>() ?? ["http://localhost:5173"])
              .AllowAnyHeader()
              .AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var config = builder.Configuration;
    var accounts = new List<SeedAccount>();
    foreach (var (section, role, name) in new[] { ("Seed:Admin", Roles.Admin, "Admin"), ("Seed:Manager", Roles.Manager, "Manager") })
    {
        var email = config[$"{section}:Email"];
        var password = config[$"{section}:Password"];
        if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(password))
            accounts.Add(new SeedAccount(email, password, role, name));
    }
    await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().SeedAsync(accounts);
}

app.MapOpenApi();
app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "EFDiExample"));
app.UseHttpsRedirection();
app.UseCors("ReactClient");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
