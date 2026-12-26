namespace GlazingValidator.Api.Models.Dto;

public class ValidateResponse
{
	public GlazingMetricsDto Metrics { get; set; } = null!;
	public ProfileValidationResultDto Gost { get; set; } = null!;
	public List<ProfileValidationResultDto> Suppliers { get; set; } = new();
}
