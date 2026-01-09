using IdGen;
using Microsoft.Extensions.DependencyInjection;

namespace BKRedNote.Shared.Extensions;

public static class IdGeneratorExtensions
{
    /// <summary>
    /// 注册雪花算法生成器
    /// </summary>
    /// <param name="services">DI 容器</param>
    /// <param name="generatorId">机器码 (0-1023)，每个微服务必须唯一</param>
    public static IServiceCollection AddSnowflakeId(this IServiceCollection services, int generatorId)
    {
        // 注册为单例，全生命周期使用同一个生成器实例
        var generator = new IdGenerator(generatorId);
        services.AddSingleton<IIdGenerator<long>>(generator);

        return services;
    }
}