using Dapper;
using GlazingValidator.Api.Endpoints;
using GlazingValidator.Api.Infrastructure;
using GlazingValidator.Api.Services;

DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Регистрация глобального перехватчика ошибок
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddSingleton<FormulaParser>();
builder.Services.AddScoped<ValidationEngine>();

var app = builder.Build();

app.UseExceptionHandler(); // Включаем обработку ошибок

app.UseSwagger();
app.UseSwaggerUI();

// Подключаем группу эндпоинтов
app.MapGlazingEndpoints();

var connString = builder.Configuration.GetConnectionString("DefaultConnection")!;
await MatrixSeeder.SeedAsync(connString);

app.Run();
