using BKRedNote.Service.Content.Entities;
using IdGen;
using NSubstitute; // 引入 NSubstitute
using FluentAssertions;

namespace BKRedNote.UnitTests.Content.Domain;

public class NoteTests
{
    [Fact]
    public void Create_Note_Should_Initialize_Correctly()
    {
        // 1. Arrange (模拟依赖)
        // 这里的 IIdGenerator 是一个接口，我们不需要真的去算雪花算法，直接 Mock 一个返回值
        var mockIdGen = Substitute.For<IIdGenerator<long>>();
        mockIdGen.CreateId().Returns(123456L); // 只要调用 CreateId，就返回 123456

        var userId = 999L;
        var command = new { Title = "Test Title", Content = "Test Content" };

        // 2. Act (执行逻辑)
        // 这里模拟 Endpoint 中的一部分逻辑
        var note = new Note
        {
            Id = mockIdGen.CreateId(),
            AuthorId = userId,
            Title = command.Title,
            Content = command.Content,
            CoverImage = "img.jpg",
            CreatedAt = DateTime.UtcNow,
            Status = 1
        };

        // 3. Assert (验证)
        note.Id.Should().Be(123456L); // 验证是否使用了我们的 Mock 值
        note.Status.Should().Be(1);
        note.ImageUrls.Should().NotBeNull(); // 验证我们在构造函数里是否 new 了 List
        note.ImageUrls.Should().BeEmpty();   // 默认为空
    }
}