using FluentValidation;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tlapaleria.Domain.Exceptions;

namespace Tlapaleria.Api.Middleware;

public sealed class ApiExceptionMiddleware(
    RequestDelegate next,
    ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
                throw;

            var (status, title, detail, errors) = exception switch
            {
                ValidationException validation => (
                    StatusCodes.Status400BadRequest,
                    "Solicitud inválida",
                    "Uno o más campos no cumplen las reglas.",
                    validation.Errors
                        .GroupBy(x => x.PropertyName)
                        .ToDictionary(x => x.Key, x => x.Select(error => error.ErrorMessage).ToArray())),
                DomainException domain => (
                    domain.StatusCode,
                    domain.StatusCode == StatusCodes.Status404NotFound ? "No encontrado" : "Solicitud no procesable",
                    domain.Message,
                    (IDictionary<string, string[]>?)null),
                DbUpdateConcurrencyException => (
                    StatusCodes.Status409Conflict,
                    "Conflicto de inventario",
                    "El producto cambió durante la operación; vuelve a consultar la existencia e inténtalo de nuevo.",
                    (IDictionary<string, string[]>?)null),
                DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } => (
                    StatusCodes.Status409Conflict,
                    "Registro duplicado",
                    "El SKU o código de barras ya está registrado.",
                    (IDictionary<string, string[]>?)null),
                _ => (
                    StatusCodes.Status500InternalServerError,
                    "Error interno",
                    "Ocurrió un error al procesar la solicitud.",
                    (IDictionary<string, string[]>?)null)
            };

            if (status >= 500)
                logger.LogError(exception, "Error al procesar {Method} {Path}", context.Request.Method, context.Request.Path);
            else
                logger.LogInformation(exception, "Solicitud rechazada para {Method} {Path}", context.Request.Method, context.Request.Path);

            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path,
                Extensions = { ["errors"] = errors }
            });
        }
    }
}
