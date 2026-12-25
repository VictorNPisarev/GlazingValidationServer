using GlazingValidator.Api.Models.Entities;

namespace GlazingValidator.Api.Models.Parser;

public class GlassLayer
{
	public int Position { get; set; } // 1 = уличное, последнее = внутреннее
	public string RawToken { get; set; } = string.Empty;
	public GlassType GlassType { get; set; } = null!;
}
