using GlazingValidator.Api.Models.Dto;
using GlazingValidator.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GlazingValidator.Api.Endpoints;

public static class GlazingEndpoints
{
	public static IEndpointRouteBuilder MapGlazingEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/v1/glazing")
			.WithTags("Glazing");

		// Оглавление маршрутов
		group.MapPost("/validate", ValidateHandler)
			.WithSummary("Прямая проверка формулы стеклопакета по ГОСТ 24866-2014 и поставщикам");

		group.MapPost("/recommend", RecommendHandler)
			.WithSummary("Реверс-анализ: подбор минимальных формул под размеры и камерность");

		group.MapPost("/max-dimensions", GetMaxDimensionsHandler)
			.WithSummary("Расчет максимальных габаритов стеклопакета по заданной формуле");

		group.MapPost("/min-specs", GetMinSpecsHandler)
			.WithSummary("Расчет минимальных толщин стекол и рамки по размерам пакета");

		return app;
	}

	// Приватные обработчики (DI-сервисы передаются прямо в параметры метода)
	private static async Task<Ok<ValidateResponse>> ValidateHandler(
		ValidateRequest request,
		ValidationEngine engine)
	{
		var result = await engine.ValidateAsync(request);
		return TypedResults.Ok(result);
	}

	private static async Task<Ok<RecommendResponse>> RecommendHandler(
		RecommendRequest request,
		ValidationEngine engine)
	{
		var result = await engine.RecommendAsync(request);
		return TypedResults.Ok(result);
	}

	private static async Task<Ok<MaxDimensionsResponse>> GetMaxDimensionsHandler(
		MaxDimensionsRequest request,
		ValidationEngine engine)
	{
		var result = await engine.GetMaxDimensionsAsync(request);
		return TypedResults.Ok(result);
	}

	private static async Task<Ok<RecommendResponse>> GetMinSpecsHandler(
		MinSpecsRequest request,
		ValidationEngine engine)
	{
		var result = await engine.GetMinSpecsAsync(request);
		return TypedResults.Ok(result);
	}
}
