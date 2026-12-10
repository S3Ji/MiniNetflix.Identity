using System.Text;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MiniNetflix.Subscriptions.Contracts;
using MiniNetflix.Subscriptions.Data;
using MiniNetflix.Subscriptions.Errors;
using MiniNetflix.Subscriptions.Mapping;
using MiniNetflix.Subscriptions.Repositories;
using MiniNetflix.Subscriptions.Services;

var builder = WebApplication.CreateBuilder(args);

var connection = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing.");
var jwtKey = builder.Configuration["Jwt:SecretKey"]
    ?? throw new InvalidOperationException("Jwt:SecretKey is missing.");
var rabbit = builder.Configuration.GetRequiredSection("RabbitMq");
var rabbitHost = rabbit["Host"] ?? throw new InvalidOperationException("RabbitMq:Host is missing.");
var rabbitPort = rabbit.GetValue<ushort>("Port");
var rabbitUser = rabbit["Username"] ?? throw new InvalidOperationException("RabbitMq:Username is missing.");
var rabbitPassword = rabbit["Password"] ?? throw new InvalidOperationException("RabbitMq:Password is missing.");

builder.Services.AddDbContext<SubscriptionDbContext>(options => options.UseNpgsql(connection));
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddAutoMapper(typeof(SubscriptionMappingProfile));

builder.Services.AddMassTransit(configuration =>
{
    configuration.AddEntityFrameworkOutbox<SubscriptionDbContext>(outbox =>
    {
        outbox.UsePostgres();
        outbox.UseBusOutbox();
        outbox.QueryDelay = TimeSpan.FromSeconds(1);
    });

    configuration.UsingRabbitMq((_, transport) =>
    {
        transport.Host(rabbitHost, rabbitPort, "/", host =>
        {
            host.Username(rabbitUser);
            host.Password(rabbitPassword);
        });
        transport.Message<SubscriptionUpdatedEvent>(message => message.SetEntityName(SubscriptionUpdatedEvent.ExchangeName));
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateIssuer = true,
        ValidIssuer = "MiniNetflix.Identity",
        ValidateAudience = true,
        ValidAudience = "MiniNetflix",
        ValidateLifetime = true
    };
});

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<SubscriptionExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "MiniNetflix Subscription", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference { Id = "Bearer", Type = ReferenceType.SecurityScheme }
        }] = Array.Empty<string>()
    });
});

var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
