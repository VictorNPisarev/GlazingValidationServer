namespace GlazingValidator.Api.Models.Dto;

public class MaxDimensionsRequest
{
	public string Formula { get; set; } = string.Empty;
	public List<string>? SupplierCodes { get; set; } // Если null — считаем по всем активным профилям
}
