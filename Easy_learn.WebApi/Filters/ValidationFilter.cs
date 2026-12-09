using Easy_Learn.Application.Common;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Easy_learn.WebApi.Filters
{
    /// <summary>
    /// For each action argument, runs its registered IValidator{T} if one exists
    /// and returns a 422 with the standard Response shape on failure.
    /// </summary>
    public class ValidationFilter : IAsyncActionFilter
    {
        private readonly IServiceProvider _services;

        public ValidationFilter(IServiceProvider services)
        {
            _services = services;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            foreach (var argument in context.ActionArguments.Values)
            {
                if (argument is null)
                {
                    continue;
                }

                var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
                if (_services.GetService(validatorType) is not IValidator validator)
                {
                    continue;
                }

                var validationContext = new ValidationContext<object>(argument);
                var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);

                if (result.IsValid)
                {
                    continue;
                }

                context.Result = new UnprocessableEntityObjectResult(new Response
                {
                    SuccessFul = false,
                    ErrorType = ResponseErrorType.Validation,
                    Message = "اطلاعات ورودی معتبر نیست",
                    errors = result.Errors.Select(e => e.ErrorMessage).ToList()
                });
                return;
            }

            await next();
        }
    }
}
