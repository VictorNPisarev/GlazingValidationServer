using Dapper;
using GlazingValidator.Api.Models.Dto;
using GlazingValidator.Api.Models.Entities;
using GlazingValidator.Api.Models.Parser;
using Npgsql;
using GlazingValidator.Api.Helpers;

namespace GlazingValidator.Api.Services;

public class ValidationEngine
{
	private readonly string _connectionString;
	private readonly FormulaParser _parser;
	private readonly GlassFormattingHelper _formatting;

	public ValidationEngine(
		IConfiguration configuration,
		FormulaParser parser,
		Microsoft.Extensions.Options.IOptions<GlassFormattingHelper> formattingOptions)
	{
		_connectionString = configuration.GetConnectionString("DefaultConnection")
			?? throw new InvalidOperationException("Не задана строка подключения DefaultConnection.");
		_parser = parser;
		_formatting = formattingOptions.Value;
	}
	public async Task<ValidateResponse> ValidateAsync(ValidateRequest request)
	{
		if (request.WidthMm <= 0 || request.HeightMm <= 0)
			throw new ArgumentException("Ширина и высота стеклопакета должны быть больше 0.");

		await using var conn = new NpgsqlConnection(_connectionString);
		var glassTypes = (await conn.QueryAsync<GlassType>("SELECT * FROM glass_types")).ToList();
		var profiles = (await conn.QueryAsync<ValidationProfile>("SELECT * FROM validation_profiles WHERE is_active = TRUE")).ToList();
		var matrices = (await conn.QueryAsync<DeflectionMatrixRow>("SELECT * FROM deflection_matrices")).ToList();
		var areaLimits = (await conn.QueryAsync<GlassAreaLimit>("SELECT * FROM glass_area_limits")).ToList();
		var shapes = (await conn.QueryAsync<ShapeConstraint>("SELECT * FROM shape_constraints")).ToList();

		var parsed = _parser.Parse(request.Formula, glassTypes);

		int minSide = Math.Min(request.WidthMm, request.HeightMm);
		int maxSide = Math.Max(request.WidthMm, request.HeightMm);
		decimal areaM2 = Math.Round((request.WidthMm / 1000m) * (request.HeightMm / 1000m), 3);
		decimal aspectRatio = Math.Round((decimal)maxSide / minSide, 2);
		bool isSquare = aspectRatio <= 1.20m;
		decimal weightKg = Math.Round(areaM2 * parsed.TotalGlassNominalThicknessMm * 2.5m, 2);

		var metrics = new GlazingMetricsDto
		{
			AreaM2 = areaM2,
			AspectRatio = aspectRatio,
			IsSquareShape = isSquare,
			WeightKg = weightKg,
			TotalThicknessMm = parsed.TotalNominalThicknessMm,
			MinEquivalentGlassMm = parsed.MinEquivalentGlassThicknessMm,
			ChambersCount = parsed.ChambersCount
		};

		var targetProfiles = profiles
			.Where(p => p.IsStandard || request.SupplierCodes == null || request.SupplierCodes.Contains(p.Code, StringComparer.OrdinalIgnoreCase))
			.ToList();

		var results = new List<ProfileValidationResultDto>();

		foreach (var profile in targetProfiles)
		{
			var res = ValidateAgainstProfile(
				profile, request, parsed, metrics, minSide, maxSide,
				matrices.Where(m => m.ProfileId == profile.Id).ToList(),
				areaLimits.Where(a => a.ProfileId == profile.Id).ToList(),
				shapes.Where(s => s.ProfileId == profile.Id).ToList()
			);
			results.Add(res);
		}

		var gostResult = results.FirstOrDefault(r => r.ProfileCode == "GOST_24866")
			?? new ProfileValidationResultDto { ProfileCode = "GOST_24866", ProfileName = "ГОСТ 24866-2014" };

		return new ValidateResponse
		{
			Metrics = metrics,
			Gost = gostResult,
			Suppliers = results.Where(r => r.ProfileCode != "GOST_24866").ToList()
		};
	}

	private ProfileValidationResultDto ValidateAgainstProfile(
		ValidationProfile profile,
		ValidateRequest req,
		ParsedFormula parsed,
		GlazingMetricsDto metrics,
		int minSide,
		int maxSide,
		List<DeflectionMatrixRow> matrices,
		List<GlassAreaLimit> areaLimits,
		List<ShapeConstraint> shapes)
	{
		var result = new ProfileValidationResultDto
		{
			ProfileCode = profile.Code,
			ProfileName = profile.Name
		};

		// 1. Геометрия и базовые габариты
		if (minSide < profile.MinSideAbsoluteMm)
			AddMsg(result, "MIN_SIDE_EXCEEDED", "Error", $"Минимальная сторона {minSide} мм меньше технологического минимума ({profile.MinSideAbsoluteMm} мм).");
		else if (minSide < profile.MinSideWarrantyMm)
			AddMsg(result, "MIN_SIDE_NO_WARRANTY", "NoWarranty", $"Сторона {minSide} мм меньше гарантийного минимума ({profile.MinSideWarrantyMm} мм).");

		if (profile.MaxWidthMm.HasValue && minSide > profile.MaxWidthMm.Value)
			AddMsg(result, "MAX_WIDTH_EXCEEDED", "Error", $"Ширина {minSide} мм превышает максимум ({profile.MaxWidthMm} мм).");

		if (profile.MaxHeightMm.HasValue && maxSide > profile.MaxHeightMm.Value)
			AddMsg(result, "MAX_HEIGHT_EXCEEDED", "Error", $"Высота {maxSide} мм превышает максимум ({profile.MaxHeightMm} мм).");

		if (profile.MaxAreaM2.HasValue && metrics.AreaM2 > profile.MaxAreaM2.Value)
			AddMsg(result, "MAX_AREA_EXCEEDED", "Error", $"Площадь {metrics.AreaM2} м² превышает предел профиля ({profile.MaxAreaM2} м²).");

		// 2. Соотношение сторон
		if (profile.MaxAspectRatioAbsolute.HasValue && metrics.AspectRatio > profile.MaxAspectRatioAbsolute.Value)
			AddMsg(result, "ASPECT_RATIO_ERROR", "Error", $"Соотношение сторон {metrics.AspectRatio}:1 превышает предельно допустимое ({profile.MaxAspectRatioAbsolute}:1).");
		else if (metrics.AspectRatio > profile.MaxAspectRatioWarranty)
			AddMsg(result, "ASPECT_RATIO_NO_WARRANTY", "NoWarranty", $"Соотношение сторон {metrics.AspectRatio}:1 превышает гарантийный порог ({profile.MaxAspectRatioWarranty}:1).");

		// 3. Общая толщина, разница рамок и вес
		if (profile.MaxTotalThicknessMm.HasValue && metrics.TotalThicknessMm > profile.MaxTotalThicknessMm.Value)
			AddMsg(result, "TOTAL_THICKNESS_EXCEEDED", "Error", $"Толщина стеклопакета {metrics.TotalThicknessMm} мм превышает максимум ({profile.MaxTotalThicknessMm} мм).");

		if (parsed.ChambersCount == 2)
		{
			int spacerDiff = Math.Abs(parsed.Spacers[0].WidthMm - parsed.Spacers[1].WidthMm);
			if (spacerDiff > profile.MaxSpacerDiffDguMm)
				AddMsg(result, "SPACER_DIFF_WARNING", "Warning", $"Разница ширины рамок в СПД ({spacerDiff} мм) превышает рекомендуемые {profile.MaxSpacerDiffDguMm} мм.");
		}

		if (metrics.WeightKg > profile.WeightMaxKg)
			AddMsg(result, "WEIGHT_SPECIAL_DELIVERY", "Warning", $"Вес {metrics.WeightKg} кг превышает {profile.WeightMaxKg} кг — требуется спецдоставка и спецмонтаж.");
		else if (metrics.WeightKg > profile.WeightWarningKg)
			AddMsg(result, "WEIGHT_HEAVY", "Warning", $"Тяжелый стеклопакет ({metrics.WeightKg} кг > {profile.WeightWarningKg} кг).");

		if (metrics.AreaM2 > profile.AreaCalcRecommendM2)
			AddMsg(result, "STATIC_CALC_RECOMMENDED", "Warning", $"Площадь {metrics.AreaM2} м² > {profile.AreaCalcRecommendM2} м² — рекомендуется расчет статики на ветровые нагрузки.");

		// 4. Проверка термошока и спецстекол
		foreach (var layer in parsed.Glasses)
		{
			var g = layer.GlassType;
			if (g.LightAbsorptionPct > 25 && !g.IsTempered)
				AddMsg(result, "THERMAL_SHOCK_RISK", "Error", $"Стекло '{g.Name}' (поз. {layer.Position}) имеет поглощение света {g.LightAbsorptionPct}% > 25% — обязательна закалка.");

			if (g.IsStemalit && (!g.IsTempered || g.NominalThicknessMm < 4))
				AddMsg(result, "STEMALIT_RULE", "Error", $"Стемалит (поз. {layer.Position}) должен быть закаленным и толщиной от 4 мм.");

			if (g.IsEnergySaving && !g.IsTempered)
				AddMsg(result, "ENERGY_SAVING_EDGE", "Info", $"Для энергосберегающего стекла '{g.Name}' (поз. {layer.Position}) требуется притупление кромки или закалка.");
		}

		// 5. Проверка по матрице прогибов (проверяем обе ориентации листа: WxH и HxW)
		var matrixRow = matrices.FirstOrDefault(m =>
			m.ChambersCount == parsed.ChambersCount &&
			((req.WidthMm >= m.WidthMinMm && req.WidthMm <= m.WidthMaxMm && req.HeightMm >= m.HeightMinMm && req.HeightMm <= m.HeightMaxMm) ||
			 (req.HeightMm >= m.WidthMinMm && req.HeightMm <= m.WidthMaxMm && req.WidthMm >= m.HeightMinMm && req.WidthMm <= m.HeightMaxMm)));

		if (matrixRow != null)
		{
			if (!matrixRow.IsAllowed)
			{
				AddMsg(result, "MATRIX_FORBIDDEN", "Error", $"Изготовление стеклопакета габаритами {req.WidthMm}x{req.HeightMm} мм запрещено матрицей.");
			}
			else
			{
				decimal outerEq = parsed.Glasses[0].GlassType.EquivalentThicknessMm;
				decimal roomEq = parsed.Glasses[^1].GlassType.EquivalentThicknessMm;

				if (outerEq < matrixRow.MinOuterGlassMm)
					AddMsg(result, "OUTER_GLASS_THIN", "Warning", $"Наружное стекло (экв. {outerEq} мм) тоньше рекомендуемого ({matrixRow.MinOuterGlassMm} мм).");

				if (roomEq < matrixRow.MinInnerGlassMm)
					AddMsg(result, "INNER_GLASS_THIN", "Warning", $"Внутреннее стекло (экв. {roomEq} мм) тоньше рекомендуемого ({matrixRow.MinInnerGlassMm} мм).");

				if (parsed.ChambersCount == 2)
				{
					decimal middleEq = parsed.Glasses[1].GlassType.EquivalentThicknessMm;
					decimal minMiddleReq = Math.Max(4.0m, matrixRow.MinInnerGlassMm - 2.0m);
					if (middleEq < minMiddleReq)
						AddMsg(result, "MIDDLE_GLASS_THIN", "Warning", $"Среднее стекло (экв. {middleEq} мм) тоньше допустимого ({minMiddleReq} мм).");
				}

				if (parsed.MinSpacerWidthMm < matrixRow.MinSpacerMm)
					AddMsg(result, "SPACER_TOO_NARROW", "Warning", $"Минимальная рамка {parsed.MinSpacerWidthMm} мм меньше рекомендуемой ({matrixRow.MinSpacerMm} мм).");
			}
		}

		// 6. Проверка по таблице лимитов площади (РСК, GMAX, СОФОС, Файл 1)
		if (areaLimits.Count > 0)
		{
			CheckAreaLimits(result, parsed, metrics, maxSide, areaLimits);
		}

		// 7. Проверка сложных форм (если не прямоугольник)
		if (!string.Equals(req.ShapeType, "RECTANGLE", StringComparison.OrdinalIgnoreCase))
		{
			CheckShapeConstraints(result, req, parsed, shapes);
		}
		return result;
	}
	private void CheckAreaLimits(
	ProfileValidationResultDto result,
	ParsedFormula parsed,
	GlazingMetricsDto metrics,
	int maxSide,
	List<GlassAreaLimit> limits)
	{
		bool allTempered = parsed.Glasses.All(g => g.GlassType.IsTempered);
		decimal minEq = parsed.MinEquivalentGlassThicknessMm;
		// Ищем подходящие правила с гарантией для камерности и ширины рамки
		var warrantyRules = limits.Where(l =>
		l.IsWarranty &&
		(l.ChambersCount == null || l.ChambersCount == parsed.ChambersCount) &&
		(l.SpacerMinMm == null || parsed.MinSpacerWidthMm >= l.SpacerMinMm.Value) &&
		(l.SpacerMaxMm == null || parsed.MinSpacerWidthMm <= l.SpacerMaxMm.Value) &&
		l.GlassThicknessMm <= minEq &&
		(!l.RequiresTempered || allTempered)
		).OrderByDescending(l => l.GlassThicknessMm)
		.ThenByDescending(l => l.RequiresTempered)
		.ToList();
		var bestRule = warrantyRules.FirstOrDefault();
		if (bestRule == null)
		{
			AddMsg(result, "GLASS_THICKNESS_UNSUPPORTED", "NoWarranty", $"Для стекла экв. толщиной {minEq} мм и рамки {parsed.MinSpacerWidthMm} мм не найдено гарантийного допуска.");
			return;
		}
		if (metrics.IsSquareShape && bestRule.MaxSquareSideMm.HasValue && maxSide > bestRule.MaxSquareSideMm.Value)
		{
			AddMsg(result, "SQUARE_SIDE_EXCEEDED", "NoWarranty", $"Для формы близкой к квадрату (соотношение {metrics.AspectRatio}:1) сторона {maxSide} мм превышает лимит {bestRule.MaxSquareSideMm} мм.");
		}
		else if (metrics.AreaM2 > bestRule.MaxAreaRectM2)
		{
			AddMsg(result, "AREA_LIMIT_EXCEEDED", "NoWarranty", $"Площадь {metrics.AreaM2} м² превышает лимит {bestRule.MaxAreaRectM2} м² для стекла {bestRule.GlassThicknessMm} мм.");
		}
		if (bestRule.MaxHeightRectMm.HasValue && maxSide > bestRule.MaxHeightRectMm.Value)
		{
			AddMsg(result, "HEIGHT_LIMIT_EXCEEDED", "NoWarranty", $"Высота {maxSide} мм превышает предел {bestRule.MaxHeightRectMm} мм для данной толщины стекла.");
		}
		if (bestRule.MinSpacerMm.HasValue && parsed.MinSpacerWidthMm < bestRule.MinSpacerMm.Value)
		{
			AddMsg(result, "AREA_SPACER_NARROW", "NoWarranty", $"Для данной толщины стекла требуется рамка не менее {bestRule.MinSpacerMm} мм (указана {parsed.MinSpacerWidthMm} мм).");
		}
	}
	private void CheckShapeConstraints(
	ProfileValidationResultDto result,
	ValidateRequest req,
	ParsedFormula parsed,
	List<ShapeConstraint> shapes)
	{
		var rule = shapes.FirstOrDefault(s => s.ShapeType.Equals(req.ShapeType, StringComparison.OrdinalIgnoreCase));
		if (rule == null) return;
		if (!rule.IsAllowed)
		{
			AddMsg(result, "SHAPE_NOT_ALLOWED", "Error", $"Форма '{req.ShapeType}' не изготавливается данным поставщиком. {rule.Notes}");
			return;
		}
		if (rule.MinAngleDeg.HasValue && req.MinAngleDeg.HasValue && req.MinAngleDeg.Value < rule.MinAngleDeg.Value)
			AddMsg(result, "MIN_ANGLE_VIOLATION", "NoWarranty", $"Острый угол {req.MinAngleDeg}° меньше минимально допустимого ({rule.MinAngleDeg}°). {rule.Notes}");
		if (rule.MinHeelMm.HasValue && req.HeelMm.HasValue && req.HeelMm.Value < rule.MinHeelMm.Value)
			AddMsg(result, "MIN_HEEL_VIOLATION", "Error", $"Размер притупления ('пятка') {req.HeelMm} мм меньше минимума ({rule.MinHeelMm} мм).");
		if (rule.MinRadiusMm.HasValue && req.RadiusMm.HasValue && req.RadiusMm.Value < rule.MinRadiusMm.Value)
			AddMsg(result, "MIN_RADIUS_VIOLATION", "Error", $"Радиус {req.RadiusMm} мм меньше минимального ({rule.MinRadiusMm} мм).");
		if (rule.MaxRadiusMm.HasValue && req.RadiusMm.HasValue && req.RadiusMm.Value > rule.MaxRadiusMm.Value)
			AddMsg(result, "MAX_RADIUS_VIOLATION", "Error", $"Радиус {req.RadiusMm} мм превышает максимальный ({rule.MaxRadiusMm} мм).");
		if (rule.RequiresTempered && parsed.Glasses.Any(g => g.GlassType.IsTriplex && !g.GlassType.IsTempered))
			AddMsg(result, "SHAPE_TEMPERED_REQUIRED", "Error", $"Для формы '{req.ShapeType}' триплекс должен быть закаленным. {rule.Notes}");
	}
	// =========================================================================
	// РЕВЕРС-АНАЛИЗ (ПОДБОР МИНИМАЛЬНОЙ ФОРМУЛЫ ПО РАЗМЕРАМ И КАМЕРНОСТИ)
	// =========================================================================
	public async Task<RecommendResponse> RecommendAsync(RecommendRequest request)
	{
		if (request.WidthMm <= 0 || request.HeightMm <= 0)
			throw new ArgumentException("Ширина и высота должны быть больше 0.");
		if (request.ChambersCount is not (1 or 2))
			throw new ArgumentException("Камерность должна быть 1 (СПО) или 2 (СПД).");

		await using var conn = new NpgsqlConnection(_connectionString);
		var glassTypes = (await conn.QueryAsync<GlassType>("SELECT * FROM glass_types")).ToList();
		var profiles = (await conn.QueryAsync<ValidationProfile>("SELECT * FROM validation_profiles WHERE is_active = TRUE AND is_standard = FALSE")).ToList();
		var matrices = (await conn.QueryAsync<DeflectionMatrixRow>("SELECT * FROM deflection_matrices")).ToList();

		int minSide = Math.Min(request.WidthMm, request.HeightMm);
		int maxSide = Math.Max(request.WidthMm, request.HeightMm);
		decimal areaM2 = Math.Round((request.WidthMm / 1000m) * (request.HeightMm / 1000m), 3);
		decimal aspectRatio = Math.Round((decimal)maxSide / minSide, 2);

		var targetProfiles = profiles
			.Where(p => request.SupplierCodes == null || request.SupplierCodes.Contains(p.Code, StringComparer.OrdinalIgnoreCase))
			.ToList();

		var response = new RecommendResponse
		{
			WidthMm = request.WidthMm,
			HeightMm = request.HeightMm,
			ChambersCount = request.ChambersCount,
			AreaM2 = areaM2,
			AspectRatio = aspectRatio
		};

		// Список стандартных сырых стекол для средней и внутренней позиций
		var rawGlasses = glassTypes
			.Where(g => g.GlassCategory == "RAW" && !g.IsStemalit && !g.IsEnergySaving)
			.OrderBy(g => g.NominalThicknessMm)
			.ToList();

		foreach (var profile in targetProfiles)
		{
			var profRec = new ProfileRecommendationDto
			{
				ProfileCode = profile.Code,
				ProfileName = profile.Name
			};

			var cell = matrices.FirstOrDefault(m =>
				m.ProfileId == profile.Id &&
				m.ChambersCount == request.ChambersCount &&
				((request.WidthMm >= m.WidthMinMm && request.WidthMm <= m.WidthMaxMm && request.HeightMm >= m.HeightMinMm && request.HeightMm <= m.HeightMaxMm) ||
				 (request.HeightMm >= m.WidthMinMm && request.HeightMm <= m.WidthMaxMm && request.WidthMm >= m.HeightMinMm && request.WidthMm <= m.HeightMaxMm)));

			if (cell == null || !cell.IsAllowed)
			{
				profRec.GeometryStatus = "Error";
				profRec.GeometryNote = "Габариты выходят за пределы таблицы (макс. 3000x4000 мм).";
				response.Profiles.Add(profRec);
				continue;
			}

			if (minSide < profile.MinSideWarrantyMm || aspectRatio > profile.MaxAspectRatioWarranty)
			{
				profRec.GeometryStatus = "NoWarranty";
				profRec.GeometryNote = $"Соотношение сторон {aspectRatio}:1 превышает {profile.MaxAspectRatioWarranty}:1 (по ГОСТ 24866-2014 без гарантии).";
			}

			// Внутреннее стекло всегда берем сырое по требованию ячейки
			var innerGlass = rawGlasses.FirstOrDefault(g => g.EquivalentThicknessMm >= cell.MinInnerGlassMm);

			// Среднее стекло (для СПД) на шаг тоньше (-2 мм), но не тоньше 4 мм, и тоже сырое
			decimal middleReqThickness = Math.Max(4.0m, cell.MinInnerGlassMm - 2.0m);
			var middleGlass = request.ChambersCount == 2
				? rawGlasses.FirstOrDefault(g => g.EquivalentThicknessMm >= middleReqThickness)
				: null;

			foreach (var category in new[] { "RAW", "TEMPERED", "TRIPLEX" })
			{
				var outerGlass = glassTypes
					.Where(g => g.GlassCategory == category && !g.IsStemalit && !g.IsEnergySaving && g.EquivalentThicknessMm >= cell.MinOuterGlassMm)
					.OrderBy(g => g.NominalThicknessMm)
					.FirstOrDefault();

				if (outerGlass == null || innerGlass == null || (request.ChambersCount == 2 && middleGlass == null))
				{
					profRec.ByGlassCategory.Add(new CategoryRecommendationDto
					{
						Category = category,
						IsPossible = false,
						Reason = $"В справочнике нет подходящих стекол для требований {cell.MinOuterGlassMm}/{cell.MinInnerGlassMm} мм."
					});
					continue;
				}

				string outerCode = _formatting.Format(outerGlass);
				string innerCode = _formatting.Format(innerGlass);
				string? middleCode = middleGlass != null ? _formatting.Format(middleGlass) : null;

				decimal totalGlassNominal = request.ChambersCount == 1
					? outerGlass.NominalThicknessMm + innerGlass.NominalThicknessMm
					: outerGlass.NominalThicknessMm + middleGlass!.NominalThicknessMm + innerGlass.NominalThicknessMm;

				decimal totalThickness = totalGlassNominal + cell.MinSpacerMm * request.ChambersCount;

				string formula = request.ChambersCount == 1
					? $"{outerCode}-{cell.MinSpacerMm}-{innerCode}"
					: $"{outerCode}-{cell.MinSpacerMm}-{middleCode}-{cell.MinSpacerMm}-{innerCode}";

				profRec.ByGlassCategory.Add(new CategoryRecommendationDto
				{
					Category = category,
					IsPossible = true,
					MinFormula = formula,
					MinOuterGlass = outerCode,
					MinMiddleGlass = middleCode,
					MinInnerGlass = innerCode,
					MinSpacerMm = cell.MinSpacerMm,
					MinTotalThicknessMm = totalThickness,
					EstimatedWeightKg = Math.Round(areaM2 * totalGlassNominal * 2.5m, 2)
				});
			}

			response.Profiles.Add(profRec);
		}

		return response;
	}

	public Task<RecommendResponse> GetMinSpecsAsync(MinSpecsRequest request)
	{
		return RecommendAsync(new RecommendRequest
		{
			WidthMm = request.WidthMm,
			HeightMm = request.HeightMm,
			ChambersCount = request.ChambersCount,
			SupplierCodes = request.SupplierCodes
		});
	}

	private CategoryRecommendationDto BuildCategoryRecommendation(
	string category,
	ValidationProfile profile,
	List<GlassType> allGlasses,
	List<GlassAreaLimit> profLimits,
	decimal areaM2,
	int maxSide,
	bool isSquare,
	int chambersCount,
	decimal baseOuterReq,
	decimal baseInnerReq,
	int baseSpacerReq)
	{
		bool isTemperedCategory = category == "TEMPERED";
		decimal requiredThickness = Math.Max(baseOuterReq, baseInnerReq);
		int requiredSpacer = baseSpacerReq;
		if (profLimits.Count > 0)
		{
			// Ищем минимально подходящее правило в таблице ограничений площади
			var validLimits = profLimits.Where(l =>
			(!l.RequiresTempered || isTemperedCategory) &&
			areaM2 <= l.MaxAreaRectM2 &&
			(!l.MaxHeightRectMm.HasValue || maxSide <= l.MaxHeightRectMm.Value) &&
			(!isSquare || !l.MaxSquareSideMm.HasValue || maxSide <= l.MaxSquareSideMm.Value)
			).OrderBy(l => l.GlassThicknessMm)
			.ThenBy(l => l.MinSpacerMm ?? l.SpacerMinMm ?? 0)
			.ToList();
			
			var bestLimit = validLimits.FirstOrDefault();
			
			if (bestLimit == null)
			{
				return new CategoryRecommendationDto
				{
					Category = category,
					IsPossible = false,
					Reason = $"Нет подходящего гарантийного допуска для площади {areaM2} м² в категории {category}."
				};
			}
			requiredThickness = Math.Max(requiredThickness, bestLimit.GlassThicknessMm);
			int limitSpacer = bestLimit.MinSpacerMm ?? bestLimit.SpacerMinMm ?? 10;
			requiredSpacer = Math.Max(requiredSpacer, limitSpacer);
		}
		// Подбираем самое тонкое стекло нужной категории по эквивалентной толщине
		var outerGlass = allGlasses
		.Where(g => g.GlassCategory == category && !g.IsStemalit && g.EquivalentThicknessMm >= requiredThickness)
		.OrderBy(g => g.NominalThicknessMm)
		.FirstOrDefault();
		if (outerGlass == null)
		{
			return new CategoryRecommendationDto
			{
				Category = category,
				IsPossible = false,
				Reason = $"В справочнике нет стекла категории {category} с эквивалентной толщиной >= {requiredThickness} мм."
			};
		}
		// Для внутренних стекол берем минимально допустимое (обычно сырое М1 или той же категории, если требуется)
		decimal innerReq = Math.Max(baseInnerReq, profLimits.Count > 0 ? requiredThickness : baseInnerReq);
		var innerGlass = allGlasses
		.Where(g => (g.GlassCategory == "RAW" || g.GlassCategory == category) && !g.IsStemalit && !g.IsEnergySaving && g.EquivalentThicknessMm >= innerReq)
		.OrderBy(g => g.NominalThicknessMm)
		.FirstOrDefault() ?? outerGlass;
		int glassCount = chambersCount + 1;
		decimal totalGlassNominal = outerGlass.NominalThicknessMm + innerGlass.NominalThicknessMm * (glassCount - 1);
		decimal totalThickness = totalGlassNominal + requiredSpacer * chambersCount;
		if (profile.MaxTotalThicknessMm.HasValue && totalThickness > profile.MaxTotalThicknessMm.Value)
		{
			return new CategoryRecommendationDto
			{
				Category = category,
				IsPossible = false,
				Reason = $"Итоговая толщина пакета ({totalThickness} мм) превышает максимум поставщика ({profile.MaxTotalThicknessMm} мм)."
			};
		}
		string formula = chambersCount == 1
		? $"{outerGlass.Code}-{requiredSpacer}-{innerGlass.Code}"
		: $"{outerGlass.Code}-{requiredSpacer}-{innerGlass.Code}-{requiredSpacer}-{innerGlass.Code}";
		return new CategoryRecommendationDto
		{
			Category = category,
			IsPossible = true,
			MinFormula = formula,
			MinOuterGlass = outerGlass.Code,
			MinInnerGlass = innerGlass.Code,
			MinSpacerMm = requiredSpacer,
			MinTotalThicknessMm = Math.Round(totalThickness),
			EstimatedWeightKg = Math.Round(areaM2 * totalGlassNominal * 2.5m, 2)
		};
	}
	private static void AddMsg(ProfileValidationResultDto result, string code, string severity, string text)
	{
		result.Messages.Add(new ValidationMessageDto { Code = code, Severity = severity, Text = text });
		// Повышаем общий статус профиля по приоритету: Error > NoWarranty > Warning > Ok
		int CurrentRank(string s) => s switch { "Error" => 3, "NoWarranty" => 2, "Warning" => 1, _ => 0 };
		if (CurrentRank(severity) > CurrentRank(result.Status))
			result.Status = severity;
	}

	// =========================================================================
	// ЭНДПОИНТ 3: МАКСИМАЛЬНЫЕ РАЗМЕРЫ ПО ФОРМУЛЕ (ВКЛЮЧАЯ ПРЕДЕЛЬНЫЕ ПРОПОРЦИИ)
	// =========================================================================
	public async Task<MaxDimensionsResponse> GetMaxDimensionsAsync(MaxDimensionsRequest request)
	{
		await using var conn = new NpgsqlConnection(_connectionString);
		var glassTypes = (await conn.QueryAsync<GlassType>("SELECT * FROM glass_types")).ToList();
		var profiles = (await conn.QueryAsync<ValidationProfile>("SELECT * FROM validation_profiles WHERE is_active = TRUE")).ToList();
		var matrices = (await conn.QueryAsync<DeflectionMatrixRow>("SELECT * FROM deflection_matrices")).ToList();
		var areaLimits = (await conn.QueryAsync<GlassAreaLimit>("SELECT * FROM glass_area_limits")).ToList();

		var parsed = _parser.Parse(request.Formula, glassTypes);

		var targetProfiles = profiles
			.Where(p => request.SupplierCodes == null || request.SupplierCodes.Contains(p.Code, StringComparer.OrdinalIgnoreCase))
			.ToList();

		var response = new MaxDimensionsResponse
		{
			Formula = request.Formula,
			ChambersCount = parsed.ChambersCount,
			TotalThicknessMm = parsed.TotalNominalThicknessMm,
			MinEquivalentGlassMm = parsed.MinEquivalentGlassThicknessMm,
			MinSpacerMm = parsed.MinSpacerWidthMm
		};

		foreach (var profile in targetProfiles)
		{
			response.Profiles.Add(CalculateMaxDimensionsForProfile(
				profile,
				parsed,
				matrices.Where(m => m.ProfileId == profile.Id).ToList(),
				areaLimits.Where(a => a.ProfileId == profile.Id).ToList()
			));
		}

		return response;
	}

	private ProfileMaxDimensionsDto CalculateMaxDimensionsForProfile(
		ValidationProfile profile,
		ParsedFormula parsed,
		List<DeflectionMatrixRow> matrices,
		List<GlassAreaLimit> areaLimits)
	{
		var dto = new ProfileMaxDimensionsDto
		{
			ProfileCode = profile.Code,
			ProfileName = profile.Name,
			IsFormulaAllowed = true
		};

		if (profile.IsStandard)
		{
			dto.Note = "ГОСТ 24866-2014 не ограничивает максимальную площадь жестко (при площади > 2.5 м² требуется расчет прогиба).";
			return dto;
		}

		if (matrices.Count == 0)
		{
			dto.IsFormulaAllowed = false;
			dto.Note = "Для профиля не загружена матрица прогибов.";
			return dto;
		}

		// 1. Берем скорректированную (эквивалентную) толщину для триплекса и номинальную для остальных
		decimal outerEq = parsed.Glasses[0].GlassType.EquivalentThicknessMm;
		decimal roomEq = parsed.Glasses[^1].GlassType.EquivalentThicknessMm;
		decimal? middleEq = parsed.ChambersCount == 2 ? parsed.Glasses[1].GlassType.EquivalentThicknessMm : null;
		int minSpacer = parsed.Spacers.Min(s => s.WidthMm);

		var validCells = matrices
			.Where(m =>
				m.ChambersCount == parsed.ChambersCount &&
				m.IsAllowed &&
				m.MinOuterGlassMm <= outerEq &&
				m.MinSpacerMm <= minSpacer &&
				m.MinInnerGlassMm <= roomEq &&
				(!middleEq.HasValue || Math.Max(4.0m, m.MinInnerGlassMm - 2.0m) <= middleEq.Value))
			.OrderByDescending(m => m.WidthMaxMm)
			.ThenByDescending(m => m.HeightMaxMm)
			.ToList();

		if (validCells.Count == 0)
		{
			dto.IsFormulaAllowed = false;
			dto.Note = "Данная формула не проходит ни под один диапазон размеров в таблице.";
			return dto;
		}

		// Ячейка с максимальной общей площадью
		var maxAreaCell = validCells
			.OrderByDescending(c => (long)c.WidthMaxMm * c.HeightMaxMm)
			.First();

		dto.MaxAreaWarrantyM2 = Math.Round((maxAreaCell.WidthMaxMm / 1000m) * (maxAreaCell.HeightMaxMm / 1000m), 2);

		// Максимальный квадрат (WidthMax == HeightMax) при движении снизу-вверх
		var maxSquareCell = validCells.FirstOrDefault(c => c.WidthMaxMm == c.HeightMaxMm);
		if (maxSquareCell != null)
		{
			dto.MaxSquareWarranty = BuildBound(maxSquareCell.WidthMaxMm, maxSquareCell.HeightMaxMm, parsed.TotalGlassNominalThicknessMm);
		}

		// Максимальная высота (крайняя правая допустимая ячейка с наибольшей шириной)
		var maxHeightCell = validCells
			.OrderByDescending(c => c.HeightMaxMm)
			.ThenByDescending(c => c.WidthMaxMm)
			.First();

		dto.MaxRectWarrantyRatio = BuildBound(maxHeightCell.WidthMaxMm, maxHeightCell.HeightMaxMm, parsed.TotalGlassNominalThicknessMm);

		if (dto.MaxRectWarrantyRatio.AspectRatio > profile.MaxAspectRatioWarranty)
		{
			dto.Note = $"Предельный габарит ({dto.MaxRectWarrantyRatio.WidthMm}x{dto.MaxRectWarrantyRatio.HeightMm} мм) имеет соотношение сторон {dto.MaxRectWarrantyRatio.AspectRatio}:1 > {profile.MaxAspectRatioWarranty}:1 (по ГОСТ 24866-2014 требуется согласование).";
		}

		return dto;
	}

	private static DimensionBoundDto? CalculateBoundForRatio(
		decimal targetRatio,
		decimal maxAreaM2,
		int minAllowedSideMm,
		int maxAllowedWidthMm,
		int maxAllowedHeightMm,
		decimal totalGlassThicknessMm)
	{
		// Из условий W * H = S и H / W = R получаем: W = sqrt(S / R)
		int w = (int)Math.Floor(Math.Sqrt((double)(maxAreaM2 / targetRatio)) * 1000);
		int h = (int)Math.Floor(w * targetRatio);

		if (h > maxAllowedHeightMm)
		{
			h = maxAllowedHeightMm;
			w = (int)Math.Ceiling(h / targetRatio);
		}

		if (w > maxAllowedWidthMm)
		{
			w = maxAllowedWidthMm;
			h = (int)Math.Min(maxAllowedHeightMm, Math.Floor(w * targetRatio));
		}

		if (w < minAllowedSideMm)
		{
			w = minAllowedSideMm;
			h = (int)Math.Min(maxAllowedHeightMm, Math.Floor(w * targetRatio));
			if ((w / 1000m) * (h / 1000m) > maxAreaM2)
			{
				h = (int)Math.Floor((maxAreaM2 / (w / 1000m)) * 1000);
			}
		}
		if (h < minAllowedSideMm || w < minAllowedSideMm)
			return null;
		return BuildBound(w, h, totalGlassThicknessMm);
	}
	private static DimensionBoundDto BuildBound(int widthMm, int heightMm, decimal totalGlassThicknessMm)
	{
		int minSide = Math.Min(widthMm, heightMm);
		int maxSide = Math.Max(widthMm, heightMm);
		decimal area = Math.Round((minSide / 1000m) * (maxSide / 1000m), 2);
		decimal ratio = Math.Round((decimal)maxSide / minSide, 2);
		decimal weight = Math.Round(area * totalGlassThicknessMm * 2.5m, 1);
		return new DimensionBoundDto
		{
			AspectRatio = ratio,
			WidthMm = minSide,
			HeightMm = maxSide,
			AreaM2 = area,
			EstimatedWeightKg = weight
		};
	}
}