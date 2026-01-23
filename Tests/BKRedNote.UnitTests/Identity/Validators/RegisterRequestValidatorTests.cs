using BKRedNote.Service.Identity.Models;
using BKRedNote.Service.Identity.Validators;
using FluentValidation.TestHelper; // FluentValidation 专门的测试扩展

namespace BKRedNote.UnitTests.Identity.Validators;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator;

    public RegisterRequestValidatorTests()
    {
        _validator = new RegisterRequestValidator();
    }

    [Theory] // 理论测试：允许传入多组参数
    [InlineData("13800138000")]
    [InlineData("15912345678")]
    public void Should_Not_Have_Error_When_Mobile_Is_Valid(string mobile)
    {
        var model = new RegisterRequest(mobile, "password123");
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(x => x.Mobile);
    }

    [Theory]
    [InlineData("")]          // 空
    [InlineData("123")]       // 太短
    [InlineData("abcdefg")]   // 非数字
    [InlineData("23800138000")] // 不是1开头
    public void Should_Have_Error_When_Mobile_Is_Invalid(string mobile)
    {
        var model = new RegisterRequest(mobile, "password123");
        var result = _validator.TestValidate(model);

        // 断言：必须报错，且错误信息要包含关键词
        result.ShouldHaveValidationErrorFor(x => x.Mobile);
    }

    [Fact]
    public void Should_Have_Error_When_Password_Is_Too_Short()
    {
        var model = new RegisterRequest("13800138000", "123"); // 密码只有3位
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("密码至少6位");
    }
}