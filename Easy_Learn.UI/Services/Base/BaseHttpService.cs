using Easy_Learn.UI.Contracts;

namespace Easy_Learn.UI.Services.Base
{
    public class BaseHttpService
    {
        protected Response<Guid> ConvertApiExceptions<Guid>(ApiException ex)
        {
            if (ex.StatusCode == 400)
            {
                return new Response<Guid> { Errors = ex.Response, Success = false, Massage = "error" };
            }
            else if (ex.StatusCode == 404)
            {
                return new Response<Guid> { Success = false, Massage = "Not Found" };
            }
            else
            {
                return new Response<Guid> { Success = false, Massage = "Error" };
            }
        }
    }
}
