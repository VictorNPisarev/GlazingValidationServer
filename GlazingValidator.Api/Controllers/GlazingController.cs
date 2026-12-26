using GlazingValidator.Api.Models.Dto;
using GlazingValidator.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GlazingValidator.Api.Controllers;

[ApiController]
[Route("api/v1/glazing")]
public partial class GlazingController : ControllerBase
{
	#region POST

	/// <summary>
	/// Прямая проверка формулы стеклопакета по ГОСТ 24866-2014 и поставщикам
	/// </summary>
	[HttpPost("validate")]
	public Task<ActionResult<ValidateResponse>> Validate([FromBody] ValidateRequest request) => ValidateHandler(request);

	/// <summary>
	/// Реверс-анализ: подбор минимальных формул под размеры и камерность
	/// </summary>
	[HttpPost("recommend")]
	public Task<ActionResult<RecommendResponse>> Recommend([FromBody] RecommendRequest request) => RecommendHandler(request);

	/// <summary>
	/// Расчет максимальных габаритов стеклопакета по заданной формуле (включая предельные соотношения сторон)
	/// </summary>
	[HttpPost("max-dimensions")]
	public Task<ActionResult<MaxDimensionsResponse>> GetMaxDimensions([FromBody] MaxDimensionsRequest request) => GetMaxDimensionsHandler(request);

	/// <summary>
	/// Расчет только минимальных толщин стекол (по типам), рамки и итоговой толщины пакета без формул
	/// </summary>
	[HttpPost("min-specs")]
	public Task<ActionResult<RecommendResponse>> GetMinSpecs([FromBody] MinSpecsRequest request) => GetMinSpecsHandler(request);

	#endregion POST
}