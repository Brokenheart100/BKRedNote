<script setup lang="ts">
import { useNoteApi } from '~/composables/api/note'
import type { NoteDto } from '~/types/note'
import LikeButton from '~/components/common/LikeButton.vue'
import { consola } from 'consola'

const props = defineProps<{
    noteId: string
}>()

const noteApi = useNoteApi()
const config = useRuntimeConfig()
const gatewayBase = config.public.apiBase as string

// 状态
const note = ref<NoteDto | null>(null)
const loading = ref(true)
const currentImageIndex = ref(0)

// 图片处理
const fixUrl = (path: string) => {
    if (!path) return 'https://placehold.co/600x400?text=No+Image'
    if (path.startsWith('http')) return path.replace('http://minio:', 'http://localhost:')
    return `${gatewayBase}/api/file/image/${path}`
}

// 加载数据
onMounted(async () => {
    loading.value = true
    try {
        // 这里用 $api 而不是 useAsyncData，因为是在客户端动态加载
        const res = await noteApi.getDetail(props.noteId)
        if (res.isSuccess && res.data) {
            const item = res.data
            note.value = {
                ...item,
                coverUrl: fixUrl(item.coverImage),
                imageUrls: (item.imageUrls && item.imageUrls.length > 0)
                    ? item.imageUrls.map(fixUrl)
                    : [fixUrl(item.coverImage)],
                authorName: item.authorName || 'Momo',
                authorAvatar: item.authorAvatar || `https://api.dicebear.com/7.x/avataaars/svg?seed=${item.authorId}`,
                isLiked: !!item.isLiked,
                likeCount: item.likeCount || 0
            } as NoteDto
        }
    } catch (e) {
        consola.error('加载详情失败', e)
    } finally {
        loading.value = false
    }
})

// 切换图片
const nextImage = () => {
    if (!note.value?.imageUrls) return
    if (currentImageIndex.value < note.value.imageUrls.length - 1) currentImageIndex.value++
}
const prevImage = () => {
    if (currentImageIndex.value > 0) currentImageIndex.value--
}
</script>

<template>
    <div class="bg-white w-full h-full flex flex-col md:flex-row overflow-hidden relative">

        <!-- 加载状态 -->
        <div v-if="loading" class="absolute inset-0 flex items-center justify-center bg-white z-50">
            <UIcon name="i-heroicons-arrow-path" class="w-10 h-10 animate-spin text-gray-400" />
        </div>

        <div v-else-if="note" class="flex flex-col md:flex-row w-full h-full">
            <!-- 左侧：图片画廊 -->
            <div
                class="w-full md:w-3/5 bg-black relative flex items-center justify-center h-[50vh] md:h-auto select-none group">
                <img :src="note.imageUrls?.[currentImageIndex]" class="max-w-full max-h-full object-contain">

                <!-- 切换按钮 -->
                <div v-if="note.imageUrls && note.imageUrls.length > 1"
                    class="absolute inset-0 flex items-center justify-between px-4 pointer-events-none opacity-0 group-hover:opacity-100 transition-opacity">
                    <button
                        class="pointer-events-auto bg-white/20 hover:bg-white/40 text-white rounded-full p-2 backdrop-blur-md"
                        @click="prevImage">
                        <div class="i-heroicons-chevron-left w-6 h-6" />
                    </button>
                    <button
                        class="pointer-events-auto bg-white/20 hover:bg-white/40 text-white rounded-full p-2 backdrop-blur-md"
                        @click="nextImage">
                        <div class="i-heroicons-chevron-right w-6 h-6" />
                    </button>
                </div>

                <!-- 指示点 -->
                <div v-if="note.imageUrls && note.imageUrls.length > 1" class="absolute bottom-4 flex gap-2">
                    <div v-for="(_, idx) in note.imageUrls" :key="idx" class="w-1.5 h-1.5 rounded-full transition-all"
                        :class="idx === currentImageIndex ? 'bg-white w-3' : 'bg-white/50'" />
                </div>
            </div>

            <!-- 右侧：内容区 -->
            <div class="w-full md:w-2/5 flex flex-col h-full bg-white relative">
                <!-- 作者栏 -->
                <div class="p-4 flex items-center justify-between border-b border-gray-50 shrink-0">
                    <div class="flex items-center gap-3">
                        <UAvatar :src="note.authorAvatar" :alt="note.authorName" />
                        <span class="font-bold text-gray-800 text-sm">{{ note.authorName }}</span>
                    </div>
                    <UButton size="xs" variant="outline" label="关注" color="primary" class="rounded-full px-4" />
                </div>

                <!-- 滚动内容 -->
                <div class="flex-1 overflow-y-auto p-5 scrollbar-thin">
                    <h1 class="text-lg font-bold text-gray-900 mb-3">{{ note.title }}</h1>
                    <p class="text-gray-700 whitespace-pre-wrap leading-relaxed text-sm">{{ note.content }}</p>
                    <div class="mt-4 text-gray-400 text-xs">
                        发布于 {{ new Date(note.createdAt || Date.now()).toLocaleDateString() }}
                    </div>
                    <hr class="my-4 border-gray-100">
                    <!-- 评论区占位 -->
                    <div class="py-8 text-center text-gray-300 text-xs">暂无评论</div>
                </div>

                <!-- 底部操作栏 -->
                <div class="p-3 border-t border-gray-100 flex items-center justify-between shrink-0">
                    <div class="flex items-center gap-1 bg-gray-100 rounded-full px-4 py-2 flex-1 mr-4">
                        <span class="text-gray-400 text-xs">✎ 说点什么...</span>
                    </div>
                    <div class="flex items-center gap-4 text-gray-600">
                        <div class="flex flex-col items-center">
                            <LikeButton :id="note.id" :initial-liked="note.isLiked" :initial-count="note.likeCount" />
                        </div>
                        <UIcon name="i-heroicons-star" class="w-6 h-6 hover:text-yellow-500 cursor-pointer" />
                        <UIcon name="i-heroicons-share" class="w-6 h-6 hover:text-blue-500 cursor-pointer" />
                    </div>
                </div>
            </div>
        </div>
    </div>
</template>

<style scoped>
.scrollbar-thin::-webkit-scrollbar {
    width: 4px;
}

.scrollbar-thin::-webkit-scrollbar-thumb {
    background-color: #eee;
    border-radius: 2px;
}
</style>