namespace GlazingValidator.Api.Models.Dto;

public class CategoryMinSpecDto
{
	public string Category { get; set; } = string.Empty; // RAW, TEMPERED, TRIPLEX
	public bool IsPossible { get; set; }
	public string? Reason { get; set; }

	public string? MinOuterGlass { get; set; }
	public decimal? MinOuterGlassThicknessMm { get; set; }
	public string? MinInnerGlass { get; set; }
	public decimal? MinInnerGlassThicknessMm { get; set; }
	public int? MinSpacerThicknessMm { get; set; }
	public decimal? MinTotalPackageThicknessMm { get; set; }
}
