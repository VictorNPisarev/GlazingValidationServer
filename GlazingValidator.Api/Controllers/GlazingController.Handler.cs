using GlazingValidator.Api.Models.Dto;
using GlazingValidator.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GlazingValidator.Api.Controllers;

public partial class GlazingController
{
	private readonly ValidationEngine _engine;

	public GlazingController(ValidationEngine engine)
	{
		_engine = engine;
	}

	/// <summary>
	/// Прямая проверка формулы стеклопакета по ГОСТ 24866-2014 и поставщикам
	/// </summary>
	public async Task<ActionResult<ValidateResponse>> ValidateHandler(ValidateRequest request)
	{
		try
		{
			var result = await _engine.ValidateAsync(request);
			return Ok(result);
		}
		catch (Exception ex) when (ex is ArgumentException or FormatException)
		{
			return BadRequest(new { error = ex.Message });
		}
	}

	/// <summary>
	/// Реверс-анализ: подбор минимальных формул под размеры и камерность
	/// </summary>
	public async Task<ActionResult<RecommendResponse>> RecommendHandler(RecommendRequest request)
	{
		try
		{
			var result = await _engine.RecommendAsync(request);
			return Ok(result);
		}
		catch (ArgumentException ex)
		{
			return BadRequest(new { error = ex.Message });
		}
	}

	/// <summary>
	/// Расчет максимальных габаритов стеклопакета по заданной формуле (включая предельные соотношения сторон)
	/// </summary>
	public async Task<ActionResult<MaxDimensionsResponse>> GetMaxDimensionsHandler(MaxDimensionsRequest request)
	{
		try
		{
			var result = await _engine.GetMaxDimensionsAsync(request);
			return Ok(result);
		}
		catch (Exception ex) when (ex is ArgumentException or FormatException)
		{
			return BadRequest(new { error = ex.Message });
		}
	}

	/// <summary>
	/// Расчет только минимальных толщин стекол (по типам), рамки и итоговой толщины пакета без формул
	/// </summary>
	public async Task<ActionResult<RecommendResponse>> GetMinSpecsHandler(MinSpecsRequest request)
	{
		try
		{
			var result = await _engine.GetMinSpecsAsync(request);
			return Ok(result);
		}
		catch (ArgumentException ex)
		{
			return BadRequest(new { error = ex.Message });
		}
	}
}