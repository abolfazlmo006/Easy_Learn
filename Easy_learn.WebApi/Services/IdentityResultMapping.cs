using Easy_Learn.Application.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Turns Identity failures into API results. Identity's EF store swallows
    /// <c>DbUpdateConcurrencyException</c> and reports it as
    /// <see cref="IdentityErrorDescriber.ConcurrencyFailure"/>, so without this the
    /// API would answer 200 and the UI could not tell the user their write was stale.
    /// </summary>
    public static class IdentityResultMapping
    {
        /// <summary>409-worthy concurrency failures versus correctable validation errors.</summary>
        public static ResponseErrorType ToResponseErrorType(this IdentityResult result)
        {
            return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure))
                ? ResponseErrorType.Concurrency
                : ResponseErrorType.Validation;
        }

        /// <summary>Maps the failure kind carried by <see cref="Response"/> to 200/400/403/404/409.</summary>
        public static ActionResult<Response> ToActionResult(this ControllerBase controller, Response response)
        {
            if (response.ErrorType == ResponseErrorType.Concurrency)
            {
                return controller.Conflict(response);
            }

            if (response.ErrorType == ResponseErrorType.Validation)
            {
                return controller.BadRequest(response);
            }

            if (response.ErrorType == ResponseErrorType.Forbidden)
            {
                return controller.StatusCode(StatusCodes.Status403Forbidden, response);
            }

            if (response.ErrorType == ResponseErrorType.NotFound)
            {
                return controller.NotFound(response);
            }

            return controller.Ok(response);
        }
    }
}
