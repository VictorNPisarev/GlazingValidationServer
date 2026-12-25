using Microsoft.AspNetCore.Diagnostics;

namespace GlazingValidator.Api.Infrastructure;

public class GlobalExceptionHandler : IExceptionHandler
{
	public async ValueTask<bool> TryHandleAsync(
		HttpContext httpContext,
		Exception exception,
		CancellationToken cancellationToken)
	{
		if (exception is ArgumentException or FormatException)
		{
			httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
			await httpContext.Response.WriteAsJsonAsync(
				new { error = exception.Message },
				cancellationToken);

			return true; // Исключение обработано, дальше не пробрасываем
		}

		return false; // Остальные ошибки (500) уйдут в стандартный пайплайн
	}
}
