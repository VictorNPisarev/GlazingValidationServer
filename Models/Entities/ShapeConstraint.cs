namespace GlazingValidator.Api.Models.Entities;

public class ShapeConstraint
{
	public Guid Id { get; set; }
	public Guid ProfileId { get; set; }
	public string ShapeType { get; set; } = string.Empty;
	public bool IsAllowed { get; set; }
	public int? MinAngleDeg { get; set; }
	public int? MinHeelMm { get; set; }
	public int? MinRadiusMm { get; set; }
	public int? MaxRadiusMm { get; set; }
	public int? MinDiameterMm { get; set; }
	public int? MaxDiameterMm { get; set; }
	public bool RequiresTempered { get; set; }
	public string? Notes { get; set; }
}
