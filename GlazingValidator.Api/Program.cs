using Dapper;
using GlazingValidator.Api.Endpoints;
using GlazingValidator.Api.Infrastructure;
using GlazingValidator.Api.Services;
using GlazingValidator.Api.Helpers;

DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Регистрация глобального перехватчика ошибок
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddSingleton<FormulaParser>();
builder.Services.Configure<GlazingValidator.Api.Helpers.GlassFormattingHelper>(
	builder.Configuration.GetSection(GlazingValidator.Api.Helpers.GlassFormattingHelper.SectionName));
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
