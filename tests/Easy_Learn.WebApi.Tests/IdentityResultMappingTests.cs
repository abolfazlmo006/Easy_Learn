using AutoMapper;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Domain.Entities;
using Easy_learn.WebApi.Controllers;
using Easy_learn.WebApi.Services;
using Easy_Learn.Infrastructure.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Identity's EF store reports a swallowed DbUpdateConcurrencyException as
/// IdentityResult with code "ConcurrencyFailure". These tests pin that such a
/// result is surfaced as 409 (and ordinary validation errors as 422) instead of
/// a silent 200.
/// </summary>
public sealed class IdentityResultMappingTests
{
    // ---------------------------------------------------------------- password

    [Fact]
    public async Task ChangePassword_ConcurrencyFailure_IsMarkedAsConcurrency()
    {
        var service = CreateUserService(
            IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure", Description = "stale" }));

        var response = await service.ChangePassword(
            new ChangePasswordDto { currentPassword = "old", newPassword = "new" }, "user");

        response.SuccessFul.Should().BeFalse();
        response.ErrorType.Should().Be(ResponseErrorType.Concurrency);
    }

    [Fact]
    public async Task ChangePassword_ValidationFailure_IsMarkedAsValidation()
    {
        var service = CreateUserService(
            IdentityResult.Failed(new IdentityError { Code = "PasswordMismatch", Description = "wrong password" }));

        var response = await service.ChangePassword(
            new ChangePasswordDto { currentPassword = "old", newPassword = "new" }, "user");

        response.SuccessFul.Should().BeFalse();
        response.ErrorType.Should().Be(ResponseErrorType.Validation);
    }

    // -------------------------------------------------------------- admin edits

    [Fact]
    public async Task ToggleEmailConfirm_ConcurrencyFailure_IsMarkedAsConcurrency()
    {
        var userManager = CreateUserManager();
        userManager.Setup(m => m.FindByIdAsync("u1")).ReturnsAsync(new UserEntity { UserName = "u1" });
        userManager.Setup(m => m.UpdateAsync(It.IsAny<UserEntity>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure" }));

        var service = new UserManagementService(
            userManager.Object, Mock.Of<IUserManagementQuery>(), Mock.Of<IUnitOfWork>(),
            Mock.Of<IMapper>(), Mock.Of<IAuditService>());

        var response = await service.ToggleEmailConfirm("u1", "admin");

        response.SuccessFul.Should().BeFalse();
        response.ErrorType.Should().Be(ResponseErrorType.Concurrency);
    }

    [Fact]
    public async Task ToggleLock_UpdateConcurrencyFailure_IsMarkedAsConcurrency()
    {
        var userManager = CreateUserManager();
        userManager.Setup(m => m.FindByIdAsync("u1")).ReturnsAsync(new UserEntity { UserName = "u1" });
        userManager.Setup(m => m.UpdateAsync(It.IsAny<UserEntity>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure" }));

        var service = new UserManagementService(
            userManager.Object, Mock.Of<IUserManagementQuery>(), Mock.Of<IUnitOfWork>(),
            Mock.Of<IMapper>(), Mock.Of<IAuditService>());

        var response = await service.ToggleLock("u1", "admin");

        response.SuccessFul.Should().BeFalse();
        response.ErrorType.Should().Be(ResponseErrorType.Concurrency);
        // The lockout date must not be written after a failed update.
        userManager.Verify(m => m.SetLockoutEndDateAsync(It.IsAny<UserEntity>(), It.IsAny<DateTimeOffset?>()), Times.Never);
    }

    // ----------------------------------------------------------------- HTTP map

    [Theory]
    [InlineData(ResponseErrorType.None, 200)]
    [InlineData(ResponseErrorType.Validation, 422)]
    [InlineData(ResponseErrorType.Unauthorized, 401)]
    [InlineData(ResponseErrorType.Forbidden, 403)]
    [InlineData(ResponseErrorType.NotFound, 404)]
    [InlineData(ResponseErrorType.Concurrency, 409)]
    [InlineData(ResponseErrorType.Conflict, 409)]
    [InlineData(ResponseErrorType.Unexpected, 500)]
    public void ErrorType_MapsToHttpStatus(ResponseErrorType errorType, int expectedStatus)
    {
        var controller = new UserController(Mock.Of<IUserService>());

        var action = controller.ToActionResult(new Response { ErrorType = errorType });

        var objectResult = action.Result.Should().BeAssignableTo<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(expectedStatus);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(201)]
    public void SuccessStatusCode_IsPreserved(int successStatus)
    {
        var controller = new UserController(Mock.Of<IUserService>());

        var action = controller.ToActionResult(new Response { SuccessFul = true }, successStatus);

        var objectResult = action.Result.Should().BeAssignableTo<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(successStatus);
    }

    [Fact]
    public void NoContentSuccess_Returns204WithoutBody()
    {
        var controller = new UserController(Mock.Of<IUserService>());

        var action = controller.ToActionResult(new Response { SuccessFul = true }, 204);

        var statusResult = action.Result.Should().BeAssignableTo<StatusCodeResult>().Subject;
        statusResult.StatusCode.Should().Be(204);
    }

    // ---------------------------------------------------------------- helpers

    private static UserService CreateUserService(IdentityResult changePasswordResult)
    {
        var userManager = CreateUserManager();
        userManager.Setup(m => m.FindByNameAsync("user")).ReturnsAsync(new UserEntity { UserName = "user" });
        userManager.Setup(m => m.ChangePasswordAsync(It.IsAny<UserEntity>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(changePasswordResult);

        return new UserService(
            userManager.Object,
            Mock.Of<IMapper>(),
            Mock.Of<IConfiguration>(),
            Mock.Of<IMessageSender>(),
            Mock.Of<IUnitOfWork>(),
            Mock.Of<IAuditService>());
    }

    private static Mock<UserManager<UserEntity>> CreateUserManager()
    {
        return new Mock<UserManager<UserEntity>>(
            Mock.Of<IUserStore<UserEntity>>(),
            null!, null!, null!, null!, null!, null!, null!, null!);
    }
}
