using Dapper;
using Npgsql;

namespace GlazingValidator.Api.Infrastructure;

public static partial class MatrixSeeder
{
	private static readonly int[] WidthSteps = Enumerable.Range(0, 11).Select(i => 500 + i * 250).ToArray();
	private static readonly int[] HeightSteps = Enumerable.Range(0, 15).Select(i => 500 + i * 250).ToArray();

	public static async Task SeedAsync(string connString)
	{
		await using var conn = new NpgsqlConnection(connString);
		var existingCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM deflection_matrices");
		if (existingCount > 0) return;

		var profileId = await conn.ExecuteScalarAsync<Guid>(
			"SELECT id FROM validation_profiles WHERE code = 'STATIC_DEFLECTION_TABLE'");

		if (profileId == Guid.Empty) return;

		var records = new List<object>(330);

		for (int r = 0; r < WidthSteps.Length; r++)
		{
			int wMin = r == 0 ? 0 : WidthSteps[r - 1] + 1;
			int wMax = WidthSteps[r];

			for (int c = 0; c < HeightSteps.Length; c++)
			{
				int hMin = c == 0 ? 0 : HeightSteps[c - 1] + 1;
				int hMax = HeightSteps[c];

				// 1. Однокамерный пакет (СПО)
				records.Add(new
				{
					ProfileId = profileId,
					ChambersCount = 1,
					WidthMinMm = wMin,
					WidthMaxMm = wMax,
					HeightMinMm = hMin,
					HeightMaxMm = hMax,
					MinOuterGlassMm = (decimal)OuterGlassMatrix[r, c],
					MinInnerGlassMm = (decimal)InnerGlassMatrix[r, c],
					MinSpacerMm = SpacerSguMatrix[r, c]
				});

				// 2. Двухкамерный пакет (СПД)
				records.Add(new
				{
					ProfileId = profileId,
					ChambersCount = 2,
					WidthMinMm = wMin,
					WidthMaxMm = wMax,
					HeightMinMm = hMin,
					HeightMaxMm = hMax,
					MinOuterGlassMm = (decimal)OuterGlassMatrix[r, c],
					MinInnerGlassMm = (decimal)InnerGlassMatrix[r, c],
					MinSpacerMm = SpacerDguMatrix[r, c]
				});
			}
		}

		const string insertSql = """
			INSERT INTO deflection_matrices (
				profile_id, chambers_count, width_min_mm, width_max_mm, 
				height_min_mm, height_max_mm, min_outer_glass_mm, min_inner_glass_mm, min_spacer_mm, is_allowed
			) VALUES (
				@ProfileId, @ChambersCount, @WidthMinMm, @WidthMaxMm, 
				@HeightMinMm, @HeightMaxMm, @MinOuterGlassMm, @MinInnerGlassMm, @MinSpacerMm, TRUE
			)
			""";

		await conn.ExecuteAsync(insertSql, records);
	}
}
