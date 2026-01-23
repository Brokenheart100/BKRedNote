using System.Text.Json;
using BKRedNote.Shared.Converters;
using FluentAssertions; // 引用 FluentAssertions

namespace BKRedNote.UnitTests.Shared.Converters;

public class StringLongConverterTests
{
    private readonly JsonSerializerOptions _options;

    public StringLongConverterTests()
    {
        _options = new JsonSerializerOptions();
        _options.Converters.Add(new StringLongConverter());
    }

    [Fact] // 标记这是一个测试方法
    public void Serialize_Should_Convert_Long_To_String()
    {
        // Arrange (准备)
        var model = new TestModel { Id = 1459562112249499648L };

        // Act (执行)
        var json = JsonSerializer.Serialize(model, _options);

        // Assert (断言)
        // 验证生成的 JSON 里，数字变成了字符串 (带双引号)
        json.Should().Contain("\"Id\":\"1459562112249499648\"");
    }

    [Fact]
    public void Deserialize_Should_Accept_String_As_Long()
    {
        // Arrange
        var json = "{\"Id\":\"1459562112249499648\"}";

        // Act
        var result = JsonSerializer.Deserialize<TestModel>(json, _options);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(1459562112249499648L);
    }

    [Fact]
    public void Deserialize_Should_Accept_Number_As_Long()
    {
        // Arrange (兼容旧数据，纯数字也能读)
        var json = "{\"Id\":1459562112249499648}";

        // Act
        var result = JsonSerializer.Deserialize<TestModel>(json, _options);

        // Assert
        result!.Id.Should().Be(1459562112249499648L);
    }

    // 辅助类
    private class TestModel
    {
        public long Id { get; set; }
    }
}