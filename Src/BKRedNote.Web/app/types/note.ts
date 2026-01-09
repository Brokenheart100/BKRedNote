export interface NoteDto {
    id: string
    title: string
    content?: string

    // 1. 后端原始字段
    coverImage: string

    // 2. [新增] 前端适配字段 (必须设为必填，因为 index.vue 里的 adapter 保证了它们有值)
    coverUrl: string
    coverWidth: number
    coverHeight: number

    authorId: string
    authorName: string
    // 3. [修改] 设为必填，因为我们在 index.vue 里做了 || 默认值处理
    authorAvatar: string

    isLiked: boolean
    likeCount: number
    createdAt?: string
}