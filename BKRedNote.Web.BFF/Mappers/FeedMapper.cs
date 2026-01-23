using BKRedNote.Web.BFF.Models;
using Riok.Mapperly.Abstractions;

namespace BKRedNote.Web.BFF.Mappers;

[Mapper]
public static partial class FeedMapper
{
    // [关键修复] 修改第二个参数类型为 Dictionary<string, InteractionStateDto>
    public static FeedItemViewModel ToViewModel(this NoteDto note, Dictionary<string, InteractionStateDto> likeStatusMap)
    {
        var vm = MapCore(note);

        // [逻辑升级] 同时映射 IsLiked 和 实时 LikeCount
        if (likeStatusMap.TryGetValue(note.Id.ToString(), out var state))
        {
            vm.IsLiked = state.IsLiked;
            vm.LikeCount = state.Count; // 优先使用 Redis 里的实时计数
        }
        else
        {
            vm.IsLiked = false;
            // vm.LikeCount 保持 note.LikeCount (数据库旧值)
        }

        return vm;
    }

    [MapProperty(nameof(NoteDto.Id), nameof(FeedItemViewModel.Id), Use = nameof(MapIdToString))]
    private static partial FeedItemViewModel MapCore(NoteDto note);

    private static string MapIdToString(long id) => id.ToString();
}