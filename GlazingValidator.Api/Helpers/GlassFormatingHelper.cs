using GlazingValidator.Api.Models.Entities;

namespace GlazingValidator.Api.Helpers;

public class GlassFormattingHelper
{
	public const string SectionName = "GlassFormatting";

	public string RawTemplate { get; set; } = "{0}М1";
	public string TemperedTemplate { get; set; } = "{0}зак";
	public Dictionary<string, string> CodeOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);

	public string Format(GlassType glass)
	{
		if (CodeOverrides.TryGetValue(glass.Code, out var customCode) && !string.IsNullOrWhiteSpace(customCode))
			return customCode;

		// Для цельных стекол форматируем номинальную толщину без лишних нулей (например, 4.00 -> 4)
		string thicknessStr = glass.NominalThicknessMm.ToString("0.##");

		return glass.GlassCategory switch
		{
			"RAW" => string.Format(RawTemplate, thicknessStr),
			"TEMPERED" => string.Format(TemperedTemplate, thicknessStr),
			_ => glass.Code
		};
	}
}
