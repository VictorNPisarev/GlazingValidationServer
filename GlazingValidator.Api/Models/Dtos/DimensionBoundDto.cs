namespace GlazingValidator.Api.Models.Dto;

public class DimensionBoundDto
{
	public decimal AspectRatio { get; set; }
	public int WidthMm { get; set; }
	public int HeightMm { get; set; }
	public decimal AreaM2 { get; set; }
	public decimal EstimatedWeightKg { get; set; }
}
