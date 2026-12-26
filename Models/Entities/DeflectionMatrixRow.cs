namespace GlazingValidator.Api.Models.Entities;

public class DeflectionMatrixRow
{
	public Guid Id { get; set; }
	public Guid ProfileId { get; set; }
	public int ChambersCount { get; set; }
	public int WidthMinMm { get; set; }
	public int WidthMaxMm { get; set; }
	public int HeightMinMm { get; set; }
	public int HeightMaxMm { get; set; }
	public decimal MinOuterGlassMm { get; set; }
	public decimal MinInnerGlassMm { get; set; }
	public int MinSpacerMm { get; set; }
	public bool IsAllowed { get; set; }
}