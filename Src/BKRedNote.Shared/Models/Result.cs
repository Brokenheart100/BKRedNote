using System;
using System.Collections.Generic;
using System.Text;

namespace BKRedNote.Shared.Models;
public class Result<T>
{
    public bool IsSuccess { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public int Code { get; set; } // 业务状态码，非 HTTP 状态码

    public static Result<T> Success(T data, string msg = "Success") =>
        new() { IsSuccess = true, Data = data, Message = msg, Code = 200 };

    public static Result<T> Failure(string msg, int code = 500) =>
        new() { IsSuccess = false, Message = msg, Code = code };
}