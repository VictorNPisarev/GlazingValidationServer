namespace GlazingValidator.Api.Models.Entities;

public class GlassAreaLimit
{
	public Guid Id { get; set; }
	public Guid ProfileId { get; set; }
	public int? ChambersCount { get; set; }
	public bool IsWarranty { get; set; }
	public decimal GlassThicknessMm { get; set; }
	public bool RequiresTempered { get; set; }
	public bool RequiresTriplex { get; set; }
	public int? SpacerMinMm { get; set; }
	public int? SpacerMaxMm { get; set; }
	public decimal MaxAreaRectM2 { get; set; }
	public int? MaxHeightRectMm { get; set; }
	public int? MaxSquareSideMm { get; set; }
	public int? MinSpacerMm { get; set; }
}