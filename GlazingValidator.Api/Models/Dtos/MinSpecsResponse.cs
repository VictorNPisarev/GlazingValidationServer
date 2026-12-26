namespace GlazingValidator.Api.Models.Dto;

public class MinSpecsResponse
{
	public int WidthMm { get; set; }
	public int HeightMm { get; set; }
	public int ChambersCount { get; set; }
	public decimal AreaM2 { get; set; }
	public decimal AspectRatio { get; set; }
	public List<ProfileMinSpecsDto> Profiles { get; set; } = [];
}
