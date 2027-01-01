using GuedesPlace.AzureTools.Commons.Models;
using GuedesPlace.ROP;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace GuedesPlace.AzureTools.Commons.Extensions;

public static class CommonsResultExtensions
{
    public static IActionResult ToActionResult<T>(
        this Result<T> result,
        ILogger? logger = null,
        bool includeExceptionDetails = false)
    {
        logger?.LogInformation(
            "Converting Result to IActionResult. IsFailure: {IsFailure}",
            result.IsFailure);

        if (result.IsFailure)
        {
            logger?.LogWarning("Result is failure. Error: {Error}", result.Error);

            string? stackTrace = null;
            if (result.HasException)
            {
                logger?.LogError(
                    result.Exception,
                    "Result has exception. Error: {Error}",
                    result.Error);

                if (includeExceptionDetails)
                {
                    stackTrace = result.Exception?.StackTrace;
                }
            }

            return new BadRequestObjectResult(new ErrorResponse(result.Error!, stackTrace));
        }

        logger?.LogInformation("Result is success. Value: {Value}", result.Value);
        return new OkObjectResult(result.Value);
    }

    public static async Task<IActionResult> ToActionResult<T>(
        this Task<Result<T>> result,
        ILogger? logger = null,
        bool includeExceptionDetails = false)
    {
        var resultAwaited = await result;
        return resultAwaited.ToActionResult(logger, includeExceptionDetails);
    }
}
