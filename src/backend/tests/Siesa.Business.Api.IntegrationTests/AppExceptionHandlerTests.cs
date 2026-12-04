using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Siesa.Business.Api.ErrorHandling;
using Siesa.Business.Application.Common.Exceptions;

namespace Siesa.Business.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class AppExceptionHandlerTests(ApiFactory factory)
{
    public static TheoryData<Exception, int, string> MappedExceptions => new()
    {
        { new NotFoundException("Product", 7), StatusCodes.Status404NotFound, "Resource not found" },
        { new ConflictException("Insufficient stock", "Only 2 left."), StatusCodes.Status409Conflict, "Insufficient stock" },
        { new BusinessRuleException("Inactive product", "Product is inactive."), StatusCodes.Status422UnprocessableEntity, "Inactive product" },
    };

    [Theory]
    [MemberData(nameof(MappedExceptions))]
    public async Task TryHandleAsync_WritesProblemDetailsWithTheMappedStatus(Exception exception, int expectedStatus, string expectedTitle)
    {
        var (handled, context, body) = await HandleAsync(exception);

        Assert.True(handled);
        Assert.Equal(expectedStatus, context.Response.StatusCode);
        Assert.Equal(expectedTitle, body.GetProperty("title").GetString());
        Assert.Equal(exception.Message, body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task TryHandleAsync_WritesValidationErrorsPerField_ForValidationException()
    {
        var exception = new ValidationException(new Dictionary<string, string[]> { ["lines[1].quantity"] = ["Quantity must be greater than 0."] });

        var (handled, context, body) = await HandleAsync(exception);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal("Quantity must be greater than 0.", body.GetProperty("errors").GetProperty("lines[1].quantity")[0].GetString());
    }

    [Fact]
    public async Task TryHandleAsync_IgnoresUnexpectedExceptions()
    {
        var (handled, _, _) = await HandleAsync(new InvalidOperationException("boom"), readBody: false);

        Assert.False(handled);
    }

    private async Task<(bool Handled, HttpContext Context, JsonElement Body)> HandleAsync(Exception exception, bool readBody = true)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var handler = new AppExceptionHandler(scope.ServiceProvider.GetRequiredService<IProblemDetailsService>());
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        if (!readBody)
        {
            return (handled, context, default);
        }

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body);
        return (handled, context, document.RootElement.Clone());
    }
}
