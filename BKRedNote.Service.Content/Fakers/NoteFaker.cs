using Bogus;
using BKRedNote.Service.Content.Entities;
using IdGen;

namespace BKRedNote.Service.Content.Fakers;

public class NoteFaker : Faker<Note>
{
    // 预定义一些“小红书味”的标题模板
    private static readonly string[] XhsTitles = new[]
    {
        "绝绝子！这家店真的太好吃了😭",
        "OOTD｜早秋穿搭分享，这也太显瘦了吧！",
        "避雷！千万不要买这个，谁买谁后悔",
        "沉浸式护肤｜睡前一套流程，早上皮肤发光✨",
        "我的平价彩妆分享，学生党必看💄",
        "职场干货｜如何用 .NET Aspire 构建企业级应用？",
        "周末去哪儿｜北京周边游推荐，治愈一切不开心",
        "装修灵感｜极简风客厅，这也太好住了吧🏠",
        "减脂餐｜十分钟搞定这道菜，巨好吃😋",
        "数码测评｜iPhone 16 到底值不值得买？"
    };

    public NoteFaker(IIdGenerator<long> idGen) : base("zh_CN") // 使用中文语料库
    {
        // 1. ID：使用雪花算法
        RuleFor(n => n.Id, f => idGen.CreateId());

        // 2. 标题：随机挑选或生成
        RuleFor(n => n.Title, f => f.PickRandom(XhsTitles) + " " + f.Lorem.Word());

        // 3. 内容：随机生成段落
        RuleFor(n => n.Content, f => f.Lorem.Paragraphs(2));

        // 4. 作者：模拟真实用户
        RuleFor(n => n.AuthorId, f => f.Random.Long(10000, 99999));
        RuleFor(n => n.AuthorName, f => f.Name.LastName() + f.Name.FirstName());
        // 使用 DiceBear 生成稳定的随机头像
        RuleFor(n => n.AuthorAvatar, (f, n) => $"https://api.dicebear.com/7.x/avataaars/svg?seed={n.AuthorId}");

        // 5. 图片：模拟不同比例的图片 (为了测试瀑布流)
        RuleFor(n => n.CoverImage, (f, n) =>
        {
            // 随机宽高：600x800(长图), 600x600(方图), 600x450(横图)
            int width = 600;
            int height = f.PickRandom(new[] { 800, 600, 450 });
            // 加 random 参数防止浏览器缓存图片
            return $"https://picsum.photos/{width}/{height}?random={n.Id}";
        });

        // 6. 图片列表：确保包含封面图
        RuleFor(n => n.ImageUrls, (f, n) => new List<string> { n.CoverImage });

        // 7. 其他状态
        RuleFor(n => n.Status, 1); // 已发布
        RuleFor(n => n.LikeCount, f => f.Random.Int(0, 5000));
        RuleFor(n => n.CreatedAt, f => f.Date.Past(1).ToUniversalTime()); // 过去一年内
    }
}