namespace GlazingValidator.Api.Models.Dto;

public class ProfileMaxDimensionsDto
{
	public string ProfileCode { get; set; } = string.Empty;
	public string ProfileName { get; set; } = string.Empty;
	public bool IsFormulaAllowed { get; set; }
	public string? Note { get; set; }

	public decimal? MaxAreaWarrantyM2 { get; set; }
	public DimensionBoundDto? MaxSquareWarranty { get; set; }          // Квадрат (1:1)
	public DimensionBoundDto? MaxRectWarrantyRatio { get; set; }       // Предельное соотношение с гарантией (обычно 3:1)
	public DimensionBoundDto? MaxRectAbsoluteRatio { get; set; }       // Предельное соотношение без гарантии (9:1, 12:1)
}
