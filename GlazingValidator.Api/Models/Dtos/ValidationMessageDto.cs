namespace GlazingValidator.Api.Models.Dto;

public class ValidationMessageDto
{
	public string Code { get; set; } = string.Empty;
	public string Severity { get; set; } = "Info"; // Info, Warning, NoWarranty, Error
	public string Text { get; set; } = string.Empty;
}
