using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using WalletAuthService;

try
{
    Log.Logger = new LoggerConfiguration()
        .ReadFrom.Configuration(new ConfigurationBuilder().AddJsonFile("appsettings.json").Build())
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day)
        .CreateLogger();

    Log.Information("Starting WalletAuthService application...");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    builder.WebHost.ConfigureKestrel(options =>
    {
        string certPath = "/app/certs/certificate.pfx";
        string certPassword = Environment.GetEnvironmentVariable("CERT_PASSWORD")
                              ?? throw new ArgumentException("CERT_PASSWORD is not set.");

        if (!File.Exists(certPath))
        {
            Log.Fatal("Certificate not found at {CertPath}", certPath);
            throw new FileNotFoundException("Certificate file not found", certPath);
        }

        Log.Information("Loading certificate from {CertPath}", certPath);

        options.ListenAnyIP(443, listenOptions =>
        {
            listenOptions.UseHttps(certPath, certPassword);
        });

        Log.Information("Certificate successfully loaded from {CertPath}", certPath);
    });

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "WalletAuthService API",
            Version = "v1"
        });

        var jwtScheme = new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = JwtBearerDefaults.AuthenticationScheme,
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "JWT Authorization header using the Bearer scheme."
        };

        options.AddSecurityDefinition("Bearer", jwtScheme);
        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            { jwtScheme, Array.Empty<string>() }
        });
    });

    builder.Services.AddSingleton<FirebaseService>();
    builder.Services.AddSingleton<IUserAccountStore>(sp => sp.GetRequiredService<FirebaseService>());
    builder.Services.AddSingleton<IChallengeStore, InMemoryChallengeStore>();
    builder.Services.AddSingleton<IInMemoryUserCache, InMemoryUserCache>();
    builder.Services.AddScoped<IAuthService, AuthService>();

    var jwtSection = builder.Configuration.GetSection("Jwt");
    var secretKey = jwtSection["Secret"];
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
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        Log.Information("Swagger enabled in development environment.");
    }

    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    Log.Information("WalletAuthService is running...");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "The application failed to start correctly.");
}
finally
{
    Log.CloseAndFlush();
}
