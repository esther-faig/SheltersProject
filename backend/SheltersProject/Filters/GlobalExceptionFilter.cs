using BLL.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace SheltersProject.Filters
{
    public class GlobalExceptionFilter : IExceptionFilter
    {
        private readonly ILogger<GlobalExceptionFilter> _logger;

        public GlobalExceptionFilter(ILogger<GlobalExceptionFilter> logger)
        {
            _logger = logger;
        }

        public void OnException(ExceptionContext context)
        {
            var ex = context.Exception;

            int status = ex switch
            {
                NotFoundException => StatusCodes.Status404NotFound,
                ConflictException => StatusCodes.Status409Conflict,
                DbUpdateException => StatusCodes.Status409Conflict,
                BusinessRuleException => StatusCodes.Status400BadRequest,
                ArgumentException => StatusCodes.Status400BadRequest,
                UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
                _ => StatusCodes.Status500InternalServerError
            };

            _logger.Log(
                status >= 500 ? LogLevel.Error : LogLevel.Warning,
                ex, "Exception at {Path}", context.HttpContext.Request.Path);

            // הודעות פנימיות (מסד נתונים, תקלות לא צפויות) לא מוצגות למשתמש
            string message = ex switch
            {
                DbUpdateException => "לא ניתן לשמור את השינוי כי הוא מתנגש בנתונים קיימים. רעננו את הדף ונסו שוב.",
                _ when status >= 500 => "אירעה שגיאה לא צפויה בשרת. נסו שוב בעוד רגע.",
                _ => ex.Message
            };

            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = status,
                Title = message
            })
            {
                StatusCode = status
            };

            context.ExceptionHandled = true;
        }
    }
}