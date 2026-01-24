export interface NoteDto {
    imageUrls?: string[]
    id: string
    title: string
    content?: string

    coverImage: string

    coverUrl: string
    coverWidth: number
    coverHeight: number

    authorId: string
    authorName: string
    authorAvatar: string

    isLiked: boolean
    likeCount: number
    createdAt?: string
    tags: string[];
}