namespace GlazingValidator.Api.Models.Dto;

public class MaxDimensionsResponse
{
	public string Formula { get; set; } = string.Empty;
	public int ChambersCount { get; set; }
	public decimal TotalThicknessMm { get; set; }
	public decimal MinEquivalentGlassMm { get; set; }
	public int MinSpacerMm { get; set; }
	public List<ProfileMaxDimensionsDto> Profiles { get; set; } = new();
}
