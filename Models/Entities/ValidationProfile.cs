namespace GlazingValidator.Api.Models.Entities;

public class ValidationProfile
{
	public Guid Id { get; set; }
	public string Code { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public bool IsStandard { get; set; }
	public bool IsActive { get; set; }

	public int MinSideWarrantyMm { get; set; }
	public int MinSideAbsoluteMm { get; set; }
	public int? MaxWidthMm { get; set; }
	public int? MaxHeightMm { get; set; }
	public decimal? MaxAreaM2 { get; set; }

	public decimal MaxAspectRatioWarranty { get; set; }
	public decimal? MaxAspectRatioAbsolute { get; set; }

	public int? MaxTotalThicknessMm { get; set; }
	public int MaxSpacerDiffDguMm { get; set; }
	public decimal WeightWarningKg { get; set; }
	public decimal WeightMaxKg { get; set; }
	public decimal AreaCalcRecommendM2 { get; set; }
	public Guid? TenantId { get; set; }
}