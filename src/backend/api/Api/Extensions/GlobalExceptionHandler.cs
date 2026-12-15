using EquipmentScanner.Application.Exceptions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentScanner.Api.Extensions;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var statusCode = StatusCodes.Status500InternalServerError;
        var title = "Внутренняя ошибка сервера";

        if (exception is EquipmentScannerException)
        {
            title = exception.Message;
            statusCode = exception switch
            {
                ExistedEmailException => StatusCodes.Status409Conflict,
                LoginException => StatusCodes.Status401Unauthorized,
                NotValidUserException => StatusCodes.Status401Unauthorized,
                NotValidScanException => StatusCodes.Status404NotFound,
                CatalogNotFoundException => StatusCodes.Status404NotFound,
                CatalogConflictException => StatusCodes.Status409Conflict,
                CatalogForbiddenException => StatusCodes.Status403Forbidden,
                PhotoTooLargeException => StatusCodes.Status413PayloadTooLarge,
                UnsupportedPhotoFormatException => StatusCodes.Status415UnsupportedMediaType,
                _ => StatusCodes.Status400BadRequest
            };
        }
        else if (exception is BadHttpRequestException badRequestException)
        {
            statusCode = badRequestException.StatusCode;
            title = statusCode == StatusCodes.Status413PayloadTooLarge
                ? "Превышен допустимый размер запроса."
                : "Некорректный запрос.";
        }
        else
        {
            _logger.LogError(exception, "Непредвиденная системная ошибка");
        }

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.Headers.CacheControl = "no-store, no-cache";
        httpContext.Response.Headers.Pragma = "no-cache";

        if (statusCode == StatusCodes.Status401Unauthorized)
            httpContext.Response.Headers.WWWAuthenticate = JwtBearerDefaults.AuthenticationScheme;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Instance = httpContext.Request.Path
        };

        if (exception is ExistedEmailException)
            problemDetails.Extensions["field"] = "email";
        if (exception is InvalidScanNameException)
            problemDetails.Extensions["field"] = "name";
        if (exception is CatalogConflictException { Field: not null } conflict)
            problemDetails.Extensions["field"] = conflict.Field;
        if (exception is InvalidCatalogDataException { Field: not null } invalidData)
            problemDetails.Extensions["field"] = invalidData.Field;

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails, options: null, contentType: "application/problem+json",
            cancellationToken: cancellationToken);

        return true;
    }
}
