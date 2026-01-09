import { $api } from '~/composables/useHttp'
import type { ApiResult } from '~/types/auth'
import type { NoteDto } from '~/types/note'

export const useNoteApi = () => {

    /**
     * 获取首页 Feed 流
     * @param page 页码
     * @param pageSize 每页条数
     */
    const getFeed = async (page: number, pageSize: number = 10) => {
        return await $api<ApiResult<NoteDto[]>>('/api/note/feed', {
            query: { page, pageSize }
        })
    }

    /**
     * 获取笔记详情 (预留)
     */
    const getDetail = async (id: string) => {
        return await $api<ApiResult<NoteDto>>(`/api/note/${id}`)
    }

    return {
        getFeed,
        getDetail
    }
}