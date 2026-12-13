using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// 409 is no longer only a stale write (duplicates also map to it), so the API's
/// body message must win over the generic concurrency text.
/// </summary>
public class ApiExceptionExtensionsTests
{
    private static ApiException Create(int statusCode, string? body) =>
        new ApiException(
            "error",
            statusCode,
            body,
            new Dictionary<string, IEnumerable<string>>(),
            null);

    [Fact]
    public void Conflict_WithBodyMessage_PrefersBodyMessage()
    {
        var ex = Create(409, "{\"message\":\"این دوره در سبد خرید شما وجود دارد!!\",\"successFul\":false}");

        Assert.Equal("این دوره در سبد خرید شما وجود دارد!!", ex.ToUserMessage());
    }

    [Fact]
    public void Conflict_WithBodyErrors_JoinsErrors()
    {
        var ex = Create(409, "{\"errors\":[\"a\",\"b\"],\"message\":\"m\",\"successFul\":false}");

        Assert.Equal("a | b", ex.ToUserMessage());
    }

    [Fact]
    public void Conflict_WithoutBody_FallsBackToConcurrencyText()
    {
        var ex = Create(409, null);

        Assert.Contains("تغییر کرده", ex.ToUserMessage());
    }

    [Fact]
    public void BadRequest_WithProblemDetails_ReturnsTheValidationErrors()
    {
        var ex = Create(
            400,
            "{\"type\":\"https://tools.ietf.org/html/rfc9110#section-15.5.1\",\"title\":\"One or more validation errors occurred.\",\"status\":400,\"errors\":{\"Status\":[\"The Status field is required.\"]},\"traceId\":\"00-abc-def-00\"}");

        Assert.Equal("The Status field is required.", ex.ToUserMessage());
    }

    [Fact]
    public void Validation_WithBodyMessage_ReturnsBodyMessage()
    {
        var ex = Create(422, "{\"message\":\"دلیل رد باید حداقل ۵ نویسه باشد\",\"successFul\":false}");

        Assert.Equal("دلیل رد باید حداقل ۵ نویسه باشد", ex.ToUserMessage());
    }
}
