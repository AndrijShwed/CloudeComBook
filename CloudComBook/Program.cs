using CloudComBook.API.Configuration;
using CloudComBook.API.Data;
using CloudComBook.API.Repositories;
using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Local secrets stay out of tracked appsettings and published output.
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
    builder.Configuration.AddEnvironmentVariables();
    if (args.Length > 0)
        builder.Configuration.AddCommandLine(args);
}

// Add services to the container.
builder.Services.AddControllers();
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("WebClient", policy =>
    {
        policy
            .AllowAnyOrigin()      // Поки для розробки
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();

// ---- JWT Authentication ----
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwtKey = jwtSection["Key"] ?? throw new InvalidOperationException("Jwt:Key не заданий у конфігурації");
var jwtIssuer = jwtSection["Issuer"];
var jwtAudience = jwtSection["Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew = TimeSpan.Zero
    };

    // Reject previously issued JWTs after an account is disabled, its role changes,
    // or it is moved to another community. Otherwise the old claims stay usable
    // until their expiration time.
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal;
            if (!int.TryParse(principal?.FindFirst("UserId")?.Value, out var userId))
            {
                context.Fail("The token does not identify a user.");
                return;
            }

            try
            {
                var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                var user = await users.GetByIdAsync(userId);
                var tokenCommunity = principal?.FindFirst("community_id")?.Value ?? string.Empty;
                var currentCommunity = user?.CommunityId?.ToString() ?? string.Empty;

                if (user is null || !user.IsActive
                    || principal is null || !principal.IsInRole(user.Role)
                    || !string.Equals(tokenCommunity, currentCommunity, StringComparison.Ordinal))
                {
                    context.Fail("The account is inactive or its permissions have changed.");
                }
            }
            catch (Exception ex)
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("JwtTokenValidation");
                logger.LogError(ex, "Could not verify current account permissions for user {UserId}", userId);
                context.Fail("Could not verify the current account permissions.");
            }
        }
    };
});

builder.Services.AddAuthorization();
// ---- кінець JWT блоку ----

builder.Services.AddSingleton<DbConnectionFactory>();

builder.Services.AddScoped<IVillageRepository, VillageRepository>();
builder.Services.AddScoped<IStarostynDistrictRepository, StarostynDistrictRepository>();
builder.Services.AddScoped<IStreetRepository, StreetRepository>();
builder.Services.AddScoped<IVillageStreetRepository, VillageStreetRepository>();
builder.Services.AddScoped<IPersonRepository, PersonRepository>();
builder.Services.AddScoped<IHouseRepository, HouseRepository>();
builder.Services.AddScoped<IApartmentRepository, ApartmentRepository>();
builder.Services.AddScoped<IAnymalRepository, AnymalRepository>();
builder.Services.AddScoped<IEnterpriseRepository, EnterpriseRepository>();
builder.Services.AddScoped<IPlotRepository, PlotRepository>();
builder.Services.AddScoped<IPopulationSnapshotRepository, PopulationSnapshotRepository>();
builder.Services.AddHostedService<PopulationSnapshotService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IDocumentTemplateRepository, DocumentTemplateRepository>();
builder.Services.AddSingleton<DocumentTemplateStorage>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<IPopulationRepository, PopulationRepository>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<ICommunityGuard, CommunityGuard>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<ICommunityRepository, CommunityRepository>();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseCors("WebClient");

app.UseAuthentication();   // ВАЖЛИВО: має бути перед UseAuthorization()
app.UseAuthorization();

app.MapControllers();

app.Run();
