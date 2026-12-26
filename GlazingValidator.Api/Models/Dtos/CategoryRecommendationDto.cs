namespace GlazingValidator.Api.Models.Dto;

public class CategoryRecommendationDto
{
	public string Category { get; set; } = string.Empty; // RAW, TEMPERED, TRIPLEX
	public bool IsPossible { get; set; }
	public string? Reason { get; set; }
	public string? MinFormula { get; set; }
	public string? MinOuterGlass { get; set; }
	public string? MinMiddleGlass { get; set; }
	public string? MinInnerGlass { get; set; }
	public int? MinSpacerMm { get; set; }
	public decimal? MinTotalThicknessMm { get; set; }
	public decimal? EstimatedWeightKg { get; set; }
}
