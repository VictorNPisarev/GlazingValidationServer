namespace GlazingValidator.Api.Models.Dto;

public class ProfileValidationResultDto
{
	public string ProfileCode { get; set; } = string.Empty;
	public string ProfileName { get; set; } = string.Empty;
	public string Status { get; set; } = "Ok"; // Ok, Warning, NoWarranty, Error
	public List<ValidationMessageDto> Messages { get; set; } = new();
}
