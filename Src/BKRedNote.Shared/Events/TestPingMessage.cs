namespace BKRedNote.Shared.Events;

// 一个简单的测试消息
public record TestPingMessage(string Content, DateTime SentTime);