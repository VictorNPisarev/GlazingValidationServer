using System.Text.RegularExpressions;
using GlazingValidator.Api.Models.Entities;
using GlazingValidator.Api.Models.Parser;

namespace GlazingValidator.Api.Services;

public class FormulaParser
{
	public ParsedFormula Parse(string formula, IReadOnlyList<GlassType> knownGlasses)
	{
		if (string.IsNullOrWhiteSpace(formula))
			throw new ArgumentException("Формула стеклопакета не может быть пустой.");

		// Разбиваем строку по разделителям '-', '/', '*' или пробелам
		var tokens = formula.Split(new[] { '-', '/', '*', ' ' }, StringSplitOptions.RemoveEmptyEntries);

		if (tokens.Length < 3 || tokens.Length % 2 == 0)
			throw new FormatException($"Некорректная структура формулы '{formula}'. Ожидается чередование Стекло-Рамка-Стекло (например: 4М1-14-4М1-14-4И).");

		var result = new ParsedFormula { RawFormula = formula };
		var glassDict = knownGlasses.ToDictionary(g => NormalizeCode(g.Code), g => g);

		for (int i = 0; i < tokens.Length; i++)
		{
			var token = tokens[i].Trim();

			if (i % 2 == 0) // Четные индексы (0, 2, 4) — это стекла
			{
				var glassType = ResolveGlass(token, glassDict);
				result.Glasses.Add(new GlassLayer
				{
					Position = (i / 2) + 1,
					RawToken = token,
					GlassType = glassType
				});
			}
			else // Нечетные индексы (1, 3) — это дистанционные рамки
			{
				var spacer = ParseSpacer(token, (i / 2) + 1);
				result.Spacers.Add(spacer);
			}
		}

		return result;
	}

	private GlassType ResolveGlass(string rawToken, Dictionary<string, GlassType> glassDict)
	{
		var norm = NormalizeCode(rawToken);

		// 1. Прямое совпадение со справочником (например 4M1, 6ZAK, 3.1.3, 4I)
		if (glassDict.TryGetValue(norm, out var exact))
			return exact;

		// 2. Если написано просто число ("4", "6"), подставляем сырое стекло М1 ("4M1", "6M1")
		if (int.TryParse(norm, out var simpleThickness) && glassDict.TryGetValue($"{simpleThickness}M1", out var rawM1))
			return rawM1;

		// 3. Популярные алиасы триплекса (33.1 -> 3.1.3, 44.1 -> 4.1.4, 44.2 -> 4.2.4, 66.2 -> 6.2.6)
		var triplexMap = new Dictionary<string, string>
		{
			["331"] = "3.1.3",
			["33.1"] = "3.1.3",
			["441"] = "4.1.4",
			["44.1"] = "4.1.4",
			["442"] = "4.2.4",
			["44.2"] = "4.2.4",
			["662"] = "6.2.6",
			["66.2"] = "6.2.6"
		};
		if (triplexMap.TryGetValue(norm, out var mappedTriplex) && glassDict.TryGetValue(mappedTriplex, out var triplex))
			return triplex;

		throw new FormatException($"Неизвестный тип стекла '{rawToken}' в формуле.");
	}

	private SpacerLayer ParseSpacer(string rawToken, int position)
	{
		// Извлекаем первые цифры как ширину рамки (например, из "14Ar", "16A5", "12пвх" -> 14, 16, 12)
		var match = Regex.Match(rawToken, @"^\d+");
		if (!match.Success || !int.TryParse(match.Value, out int width))
			throw new FormatException($"Не удалось определить ширину дистанционной рамки из '{rawToken}'.");

		var upper = rawToken.ToUpperInvariant();
		return new SpacerLayer
		{
			Position = position,
			WidthMm = width,
			RawToken = rawToken,
			HasArgon = upper.Contains("AR") || upper.Contains("АР"),
			FrameMaterial = rawToken.Substring(match.Length).Trim()
		};
	}

	private static string NormalizeCode(string code)
	{
		// Приводим кириллицу к латинице и верхнему регистру для надежного поиска
		return code.Trim()
			.ToUpperInvariant()
			.Replace('М', 'M')
			.Replace('И', 'I')
			.Replace("ЗАК", "ZAK");
	}
}
