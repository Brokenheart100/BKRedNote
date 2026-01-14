using System.Text.Json;
using System.Text.Json.Serialization;

namespace BKRedNote.Shared.Converters;

/// <summary>
/// 全局转换器：解决 JS 前端无法处理 C# long (Snowflake ID) 的精度丢失问题
/// 写：将 long 转为 string
/// 读：支持 string 或 number 转为 long
/// </summary>
public class StringLongConverter : JsonConverter<long>
{
    public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            // 如果前端传的是字符串 "123456"，尝试转为 long
            if (long.TryParse(reader.GetString(), out var value))
            {
                return value;
            }
        }
        else if (reader.TokenType == JsonTokenType.Number)
        {
            // 如果前端传的是数字 123456，直接读取
            return reader.GetInt64();
        }

        throw new JsonException($"无法将 Token {reader.TokenType} 转换为 long");
    }

    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
    {
        // [关键] 统一写成字符串，防止前端精度丢失
        writer.WriteStringValue(value.ToString());
    }
}