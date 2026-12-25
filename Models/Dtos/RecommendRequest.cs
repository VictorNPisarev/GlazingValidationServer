namespace GlazingValidator.Api.Models.Dto;

public class RecommendRequest
{
	public int WidthMm { get; set; }
	public int HeightMm { get; set; }
	public int ChambersCount { get; set; } = 2; // 1 = СПО, 2 = СПД
	public List<string>? SupplierCodes { get; set; }
}
