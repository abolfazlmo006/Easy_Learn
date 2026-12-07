using Easy_learn.WebApi.Services.Base;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Easy_learn.WebApi.Filters
{
    /// <summary>
    /// برای هر آرگومان اکشن، در صورت وجود IValidator{T} ثبت‌شده آن را اجرا می‌کند
    /// و در صورت خطا با همان قالب Response استاندارد پاسخ 400 برمی‌گرداند.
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

                context.Result = new BadRequestObjectResult(new Response
                {
                    SuccessFul = false,
                    Message = "اطلاعات ورودی معتبر نیست",
                    errors = result.Errors.Select(e => e.ErrorMessage).ToList()
                });
                return;
            }

            await next();
        }
    }
}
