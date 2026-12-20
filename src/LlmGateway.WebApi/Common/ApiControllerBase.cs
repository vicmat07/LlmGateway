using LlmGateway.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LlmGateway.WebApi.Common;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ISender Sender => field ??= HttpContext.RequestServices.GetRequiredService<ISender>();

    /// <summary>Converts a failed <see cref="Result"/> into an RFC 7807 problem response.</summary>
    protected ActionResult Problem(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        if (error is ValidationError validation)
        {
            var modelState = new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary();
            foreach (var failure in validation.Errors)
            {
                modelState.AddModelError(failure.Code, failure.Description);
            }

            return ValidationProblem(modelState);
        }

        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError,
        };

        var problem = Problem(detail: error.Description, statusCode: statusCode, title: error.Code);
        if (problem.Value is ProblemDetails details)
        {
            details.Extensions["code"] = error.Code;
        }

        return problem;
    }

    protected ActionResult<T> ToActionResult<T>(Result<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }
}
