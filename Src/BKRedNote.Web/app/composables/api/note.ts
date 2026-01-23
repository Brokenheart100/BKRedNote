import { $api } from '~/composables/useHttp'
import type { ApiResult } from '~/types/auth'
import type { NoteDto } from '~/types/note'

export const useNoteApi = () => {

    /**
     * 获取首页 Feed 流
     * [修改] 现在调用 BFF 聚合接口，它会直接返回包含 isLiked 的完整数据
     */
    const getFeed = async (page: number, pageSize: number = 10) => {
        // 原来是: /api/note/feed
        // 现在改: /api/bff/feed
        return await $api<ApiResult<NoteDto[]>>('/api/bff/feed', {
            query: { page, pageSize }
        })
    }

    /**
     * 获取笔记详情
     */
    const getDetail = async (id: string) => {
        // 详情页如果有聚合需求，也可以迁到 BFF，比如 /api/bff/note/{id}
        // 目前暂时保持原样，或者也改到 BFF
        return await $api<ApiResult<NoteDto>>(`/api/note/${id}`)
    }

    const searchNotes = async (keyword: string) => {
        return await $api<ApiResult<NoteDto[]>>('/api/bff/search', {
            query: { q: keyword }
        })
    }

    return {
        getFeed,
        getDetail,
        searchNotes
    }
}