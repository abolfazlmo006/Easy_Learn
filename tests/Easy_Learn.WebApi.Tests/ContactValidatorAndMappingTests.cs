using AutoMapper;
using Easy_Learn.Application.DTOs.ContactDto;
using Easy_Learn.Application.DTOs.ContactDto.Validators;
using Easy_Learn.Application.Mapping_Profile;
using Easy_Learn.Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace Easy_Learn.WebApi.Tests;

public class ContactValidatorAndMappingTests
{
    [Fact]
    public void CreateContactMessageDtoValidator_RejectsMissingRequiredFieldsAndBadFormats()
    {
        var validator = new CreateContactMessageDtoValidator();

        var invalid = new CreateContactMessageDto
        {
            FullName = "",
            Email = "not-an-email",
            Phone = "abc-invalid",
            Subject = "a",
            Message = "short"
        };

        var invalidResult = validator.Validate(invalid);
        invalidResult.IsValid.Should().BeFalse();
        invalidResult.Errors.Select(e => e.PropertyName).Should()
            .Contain(new[] { "FullName", "Email", "Phone", "Subject", "Message" });

        var valid = new CreateContactMessageDto
        {
            FullName = "علی رضایی",
            Email = "ali@example.com",
            Phone = "09121234567",
            Subject = "سوال درباره دوره",
            Message = "سلام، لطفاً درباره نحوه دسترسی به ویدیوهای دوره توضیح دهید.",
            Website = ""
        };
        validator.Validate(valid).IsValid.Should().BeTrue();

        // Phone is optional
        var validWithoutPhone = new CreateContactMessageDto
        {
            FullName = "علی رضایی",
            Email = "ali@example.com",
            Phone = null,
            Subject = "سوال",
            Message = "سلام، این یک پیام آزمایشی برای فرم تماس است."
        };
        validator.Validate(validWithoutPhone).IsValid.Should().BeTrue();

        // Honeypot value must not fail validation (handled silently in service)
        var withHoneypot = new CreateContactMessageDto
        {
            FullName = "Bot",
            Email = "bot@example.com",
            Subject = "Spam",
            Message = "Spam message with enough length.",
            Website = "https://spam.example"
        };
        validator.Validate(withHoneypot).IsValid.Should().BeTrue();
    }

    [Fact]
    public void ReplyContactMessageDtoValidator_RejectsEmptyOrTooLongReply()
    {
        var validator = new ReplyContactMessageDtoValidator();

        validator.Validate(new ReplyContactMessageDto { ReplyMessage = "" }).IsValid.Should().BeFalse();
        validator.Validate(new ReplyContactMessageDto { ReplyMessage = "hi" }).IsValid.Should().BeFalse();
        validator.Validate(new ReplyContactMessageDto { ReplyMessage = new string('a', 4001) }).IsValid.Should().BeFalse();
        validator.Validate(new ReplyContactMessageDto { ReplyMessage = "پاسخ شما ارسال شد." }).IsValid.Should().BeTrue();
    }

    [Fact]
    public void AutoMapperProfile_ConfigurationIsValid_WithContactMapping()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance);
        config.AssertConfigurationIsValid();

        var mapper = config.CreateMapper();
        var entity = mapper.Map<ContactMessageEntity>(new CreateContactMessageDto
        {
            FullName = "  Ali Rezaei  ",
            Email = "  ali@example.com ",
            Phone = " 09121234567 ",
            Subject = " Hello ",
            Message = " Test message content here. "
        });

        entity.FullName.Should().Be("Ali Rezaei");
        entity.Email.Should().Be("ali@example.com");
        entity.Phone.Should().Be("09121234567");
        entity.Subject.Should().Be("Hello");
        entity.Message.Should().Be("Test message content here.");
    }
}
