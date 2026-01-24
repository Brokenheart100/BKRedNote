<script setup lang="ts">
import { consola } from 'consola'
import { useNoteApi } from '~/composables/api/note';
import type { NoteDto } from '~/types/note'

const props = defineProps<{ noteId: string }>()
const noteApi = useNoteApi()
const config = useRuntimeConfig()
const gatewayBase = config.public.apiBase as string

// 1. 状态管理
const note = ref<NoteDto | null>(null)
const loading = ref(true)

// 2. 图片处理函数
const fixUrl = (path: string) => {
    if (!path) return 'https://placehold.co/600x400?text=No+Image'
    if (path.startsWith('http')) return path.replace('http://minio:', 'http://localhost:')
    return `${gatewayBase}/api/file/image/${path}`
}

onMounted(async () => {
    loading.value = true
    try {
        const res = await noteApi.getDetail(props.noteId)
        if (res.isSuccess && res.data) {
            const item = res.data
            note.value = {
                ...item,
                imageUrls: (item.imageUrls?.length ? item.imageUrls : [item.coverImage]).map(fixUrl),
                authorName: item.authorName || '匿名用户',
                authorAvatar: item.authorAvatar || `https://api.dicebear.com/7.x/avataaars/svg?seed=${item.authorId}`,
                isLiked: !!item.isLiked,
                likeCount: item.likeCount || 0,
                tags: item.tags || []
            } as NoteDto
        }
    } catch (e) {
        consola.error('[Detail] Error:', e)
    } finally {
        loading.value = false
    }
})
</script>

<template>
    <div class="bg-white dark:bg-zinc-900 w-full h-full flex flex-col md:flex-row overflow-hidden relative">

        <!-- 加载状态 -->
        <div v-if="loading" class="absolute inset-0 flex items-center justify-center bg-white dark:bg-zinc-900 z-50">
            <UIcon name="i-heroicons-arrow-path" class="w-10 h-10 animate-spin text-primary-500" />
        </div>

        <template v-else-if="note">
            <!-- 左侧：图片展示区 (按照官网示例重构) -->
            <div class="w-full md:w-3/5 bg-black flex items-center justify-center relative group select-none">

                <!-- 
                  [企业级规范写法]
                  - v-slot="{ item }": 遵循官网默认插槽用法
                  - arrows / indicators: 开启内置组件
                  - :prev-button / :next-button: 使用对象形式配置按钮样式，避开 TS 插槽报错
                -->
                <UCarousel v-if="note.imageUrls?.length" v-slot="{ item }" :items="note.imageUrls" arrows indicators
                    :prev-button="{
                        color: 'neutral',
                        variant: 'subtle',
                        icon: 'i-heroicons-chevron-left-20-solid',
                        class: 'rounded-full bg-black/20 backdrop-blur-md opacity-0 group-hover:opacity-100 transition-opacity ml-4'
                    }" :next-button="{
                        color: 'neutral',
                        variant: 'subtle',
                        icon: 'i-heroicons-chevron-right-20-solid',
                        class: 'rounded-full bg-black/20 backdrop-blur-md opacity-0 group-hover:opacity-100 transition-opacity mr-4'
                    }" class="w-full h-full" :ui="{
                        item: 'flex-[0_0_100%] h-full flex items-center justify-center',
                        dots: 'absolute bottom-6 left-1/2 -translate-x-1/2 flex gap-2 z-10',
                        dot: 'w-1.5 h-1.5 rounded-full bg-white/40 data-[active=true]:bg-white data-[active=true]:w-4 transition-all duration-300'
                    }">
                    <img :src="item" draggable="false" class="max-w-full max-h-full object-contain" />
                </UCarousel>
            </div>

            <!-- 右侧：交互区 -->
            <div
                class="w-full md:w-2/5 flex flex-col h-full bg-white dark:bg-zinc-900 border-l border-gray-50 dark:border-zinc-800">
                <!-- 顶部：用户 -->
                <header class="p-4 flex items-center justify-between border-b border-gray-50 dark:border-zinc-800">
                    <UUser :name="note.authorName" :description="`ID: ${note.authorId?.substring(0, 8)}`"
                        :avatar="{ src: note.authorAvatar }" />
                    <UButton size="xs" variant="outline" label="关注" class="rounded-full px-5 font-bold" />
                </header>

                <!-- 中间：内容滚动 -->
                <UScrollArea class="flex-1" :ui="{ viewport: 'p-6' }">
                    <div class="space-y-4">
                        <h1 class="text-xl font-black">{{ note.title }}</h1>
                        <p class="text-gray-700 dark:text-gray-300 whitespace-pre-wrap text-sm leading-relaxed">
                            {{ note.content }}
                        </p>
                        <div v-if="note.tags?.length" class="flex flex-wrap gap-2">
                            <span v-for="tag in note.tags" :key="tag" class="text-blue-500 text-sm">#{{ tag }}</span>
                        </div>
                        <div class="text-[10px] text-gray-400">发布于 {{ new Date(note.createdAt || '').toLocaleString() }}
                        </div>
                        <UDivider class="my-6" />
                        <UEmpty icon="i-heroicons-chat-bubble-left" title="暂无评论" :ui="{ root: 'py-10' }" />
                    </div>
                </UScrollArea>

                <!-- 底部：点赞 -->
                <footer class="p-4 border-t border-gray-50 dark:border-zinc-800 flex items-center gap-4">
                    <div class="flex-1 bg-gray-100 dark:bg-zinc-800 rounded-full px-4 py-2 text-xs text-gray-400">
                        说点什么...</div>
                    <CommonLikeButton :id="note.id" :initial-liked="note.isLiked" :initial-count="note.likeCount" />
                    <UIcon name="i-heroicons-star" class="w-6 h-6 text-gray-400" />
                </footer>
            </div>
        </template>
    </div>
</template>