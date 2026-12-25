namespace GlazingValidator.Api.Models.Dto;

public class GlazingMetricsDto
{
	public decimal AreaM2 { get; set; }
	public decimal AspectRatio { get; set; }
	public bool IsSquareShape { get; set; }
	public decimal WeightKg { get; set; }
	public decimal TotalThicknessMm { get; set; }
	public decimal MinEquivalentGlassMm { get; set; }
	public int ChambersCount { get; set; }
}
