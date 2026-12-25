namespace GlazingValidator.Api.Models.Parser;

public class SpacerLayer
{
	public int Position { get; set; }
	public int WidthMm { get; set; }
	public string RawToken { get; set; } = string.Empty;
	public bool HasArgon { get; set; }
	public string? FrameMaterial { get; set; } // A5, ALS, PVC и т.д.
}
