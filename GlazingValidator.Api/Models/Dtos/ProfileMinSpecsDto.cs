namespace GlazingValidator.Api.Models.Dto;

public class ProfileMinSpecsDto
{
	public string ProfileCode { get; set; } = string.Empty;
	public string ProfileName { get; set; } = string.Empty;
	public string GeometryStatus { get; set; } = "Ok"; // Ok, NoWarranty, Error
	public string? GeometryNote { get; set; }
	public List<CategoryMinSpecDto> ByGlassCategory { get; set; } = [];
}
