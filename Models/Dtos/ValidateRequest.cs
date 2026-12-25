namespace GlazingValidator.Api.Models.Dto;

public class ValidateRequest
{
	public string Formula { get; set; } = string.Empty;
	public int WidthMm { get; set; }
	public int HeightMm { get; set; }
	public string ShapeType { get; set; } = "RECTANGLE"; // RECTANGLE, TRAPEZOID, TRIANGLE, ARCH, CIRCLE
	public int? MinAngleDeg { get; set; }
	public int? HeelMm { get; set; }
	public int? RadiusMm { get; set; }
	public int? DiameterMm { get; set; }
	public List<string>? SupplierCodes { get; set; } // Если null — проверяем по всем активным профилям
}
