using Easy_Learn.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Turns the failure kind carried by <see cref="Response"/> into the matching
    /// HTTP status, so controllers stop answering 200 for a failed operation.
    /// </summary>
    public static class ResponseMapping
    {
        /// <summary>
        /// Maps <see cref="Response.ErrorType"/> to 200/401/403/404/409/422/429/500.
        /// <see cref="ResponseErrorType.None"/> keeps the historical 200 answer so
        /// services that have not classified a failure yet stay backward compatible.
        /// </summary>
        public static ActionResult<T> ToActionResult<T>(
            this ControllerBase controller,
            T response,
            int successStatusCode = StatusCodes.Status200OK)
            where T : Response
        {
            switch (response.ErrorType)
            {
                case ResponseErrorType.Validation:
                    return controller.UnprocessableEntity(response);
                case ResponseErrorType.Unauthorized:
                    return controller.Unauthorized(response);
                case ResponseErrorType.Forbidden:
                    return controller.StatusCode(StatusCodes.Status403Forbidden, response);
                case ResponseErrorType.NotFound:
                    return controller.NotFound(response);
                case ResponseErrorType.Concurrency:
                case ResponseErrorType.Conflict:
                    return controller.Conflict(response);
                case ResponseErrorType.Unexpected:
                    return controller.StatusCode(StatusCodes.Status500InternalServerError, response);
                case ResponseErrorType.TooManyRequests:
                    return controller.StatusCode(StatusCodes.Status429TooManyRequests, response);
                default:
                    // 204 must not carry a body.
                    return successStatusCode == StatusCodes.Status204NoContent
                        ? controller.NoContent()
                        : controller.StatusCode(successStatusCode, response);
            }
        }
    }
}
