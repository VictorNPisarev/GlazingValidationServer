namespace GlazingValidator.Api.Models.Parser;

public class ParsedFormula
{
	public string RawFormula { get; set; } = string.Empty;
	public List<GlassLayer> Glasses { get; set; } = [];
	public List<SpacerLayer> Spacers { get; set; } = [];

	public int ChambersCount => Spacers.Count;
	public decimal TotalNominalThicknessMm => Glasses.Sum(g => g.GlassType.NominalThicknessMm) + Spacers.Sum(s => s.WidthMm);
	public decimal TotalGlassNominalThicknessMm => Glasses.Sum(g => g.GlassType.NominalThicknessMm);
	public decimal MinEquivalentGlassThicknessMm => Glasses.Min(g => g.GlassType.EquivalentThicknessMm);
	public int MinSpacerWidthMm => Spacers.Count > 0 ? Spacers.Min(s => s.WidthMm) : 0;
}
