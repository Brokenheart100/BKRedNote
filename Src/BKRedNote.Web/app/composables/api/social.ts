import { $api } from '~/composables/useHttp'
import type { ApiResult } from '~/types/auth'
import type { NoteDto } from '~/types/note' // 建议引入 NoteDto

export const useSocialApi = () => {

    /**
     * 点赞/取消点赞
     * 后端返回的是 bool (true=已赞, false=取消)，不是数字
     * 数量由前端乐观更新维护，或单独调用获取详情接口
     */
    const toggleLike = async (targetId: string) => {
        // [修改] 
        // 1. URL 变短了 (去掉 /${targetId})
        // 2. ID 放入 body
        return await $api<ApiResult<boolean>>(`/api/social/like`, {
            method: 'POST',
            body: {
                targetId: targetId
            }
        })
    }
    /**
     * 收藏/取消收藏
     */
    const toggleCollect = async (targetId: string) => {
        // [修复] 将 number 改为 boolean
        return await $api<ApiResult<boolean>>(`/api/social/collect/${targetId}`, {
            method: 'POST'
        })
    }

    /**
     * 获取用户个人信息
     */
    const getUserProfile = async (userId: string) => {
        // [建议] 后续定义 UserProfileDto 替换 any，提升类型安全
        return await $api<ApiResult<any>>(`/api/user/${userId}/profile`)
    }

    /**
     * 获取用户的笔记列表
     * @param type 0=发布, 1=收藏, 2=点赞
     */
    const getUserNotes = async (userId: string, type: number = 0, page: number = 1) => {
        // [建议] 将 any[] 替换为 NoteDto[]，这样在页面渲染时才有智能提示
        return await $api<ApiResult<NoteDto[]>>(`/api/note/user/${userId}`, {
            query: { type, page }
        })
    }

    const getBatchLikeStatus = async (targetIds: string[]) => {
        if (targetIds.length === 0) return {}

        const res = await $api<ApiResult<Record<string, boolean>>>('/api/social/status/batch', {
            method: 'POST',
            body: { targetIds }
        })

        return res.isSuccess ? res.data : {}
    }


    return {
        toggleLike,
        toggleCollect,
        getUserProfile,
        getUserNotes,
        getBatchLikeStatus
    }
}