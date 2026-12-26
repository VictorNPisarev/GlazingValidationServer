namespace GlazingValidator.Api.Models.Entities;

public class GlassType
{
	public Guid Id { get; set; }
	public string Code { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string GlassCategory { get; set; } = string.Empty; // RAW, TEMPERED, TRIPLEX
	public decimal NominalThicknessMm { get; set; }
	public decimal EquivalentThicknessMm { get; set; }
	public bool IsTempered { get; set; }
	public bool IsTriplex { get; set; }
	public bool IsEnergySaving { get; set; }
	public bool IsStemalit { get; set; }
	public decimal LightAbsorptionPct { get; set; }
}
