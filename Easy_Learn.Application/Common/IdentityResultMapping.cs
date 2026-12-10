using Easy_Learn.Application.Common;
using Microsoft.AspNetCore.Identity;

namespace Easy_Learn.Application.Common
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
    }
}
