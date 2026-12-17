using DigitalLinkToolkit.Conversion.Model;
using DigitalLinkToolkit.Exceptions;
using Goto.Controllers.Results;
using Goto.Services.Data.Entities;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace Goto.Controllers;

[Route("error")]
[Produces(MediaType.Json, MediaType.Html)]
public sealed class ErrorController
{
    public IActionResult HandleError([FromServices] IExceptionHandlerFeature exceptionHandlerFeature)
    {
        var exceptions = exceptionHandlerFeature.Error;
        var problem = GetProblemDetail(exceptions);

        return new ObjectResult(problem) { StatusCode = problem.Status };
    }

    private static ErrorResponse GetProblemDetail(Exception? exception)
    {
        return exception switch
        {
            InvalidDigitalLinkException ex => new ErrorResponse
            {
                Type = "BadRequest",
                Title = "The request specified an invalid DigitalLink",
                Detail = ex.Message,
                Errors = ex.Issues.Any() ? ex.Issues.Select(i => new ErrorDetail { Code = i.Code, Message = FormatMessage(i) }) : null,
                Status = StatusCodes.Status400BadRequest
            },
            DbUpdateException ex => new ErrorResponse
            {
                Type = "Conflict",
                Title = "There is a conflict while registering the DigitalLink",
                Detail = ex.Message,
                Status = StatusCodes.Status409Conflict
            },
            ArgumentOutOfRangeException ex => new ErrorResponse
            {
                Type = "BadRequest",
                Title = "The request specified an invalid argument",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            },
            NullReferenceException ex => new ErrorResponse
            {
                Type = "NotFound",
                Title = "The requested resource was not found",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            },
            var ex when ex is not null => new ErrorResponse
            {
                Type = "InternalError",
                Title = "Unable to process the request",
                Detail = ex.Message,
                Status = StatusCodes.Status500InternalServerError
            },
            _ => new ErrorResponse
            {
                Type = "InternalError",
                Title = "Unable to process the request",
                Detail = "An unexpected error occured",
                Status = StatusCodes.Status500InternalServerError
            }
        };
    }

    private static string FormatMessage(ValidationIssue issue)
    {
        var messageBuilder = new StringBuilder(issue.Message);

        if (!string.IsNullOrEmpty(issue.Key) && !string.IsNullOrEmpty(issue.Value))
        {
            messageBuilder.AppendFormat(" (Key: '{0}', Value: '{1}')", issue.Key, issue.Value);
        }
        else if (!string.IsNullOrEmpty(issue.Key))
        {
            messageBuilder.AppendFormat(" (Key: '{0}')", issue.Key);
        }
        else if (!string.IsNullOrEmpty(issue.Value))
        {
            messageBuilder.AppendFormat(" (Value: '{0}')", issue.Value);
        }

        return messageBuilder.ToString();
    }
}
