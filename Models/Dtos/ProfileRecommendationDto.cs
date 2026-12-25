namespace GlazingValidator.Api.Models.Dto;

public class ProfileRecommendationDto
{
	public string ProfileCode { get; set; } = string.Empty;
	public string ProfileName { get; set; } = string.Empty;
	public string GeometryStatus { get; set; } = "Ok"; // Ok, NoWarranty, Error
	public string? GeometryNote { get; set; }
	public List<CategoryRecommendationDto> ByGlassCategory { get; set; } = new();
}
