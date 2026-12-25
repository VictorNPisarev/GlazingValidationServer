namespace GlazingValidator.Api.Models.Dto;

public class RecommendResponse
{
	public int WidthMm { get; set; }
	public int HeightMm { get; set; }
	public int ChambersCount { get; set; }
	public decimal AreaM2 { get; set; }
	public decimal AspectRatio { get; set; }
	public List<ProfileRecommendationDto> Profiles { get; set; } = new();
}
