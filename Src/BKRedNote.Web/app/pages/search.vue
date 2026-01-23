<script setup lang="ts">
import { useRoute, useRouter, useRuntimeConfig } from 'nuxt/app'
import { computed, ref, watch } from 'vue'
import MasonryFeed from '~/components/business/MasonryFeed.vue'
import { useNoteApi } from '~/composables/api/note'
import type { NoteDto } from '~/types/note'

const route = useRoute()
const router = useRouter()
const noteApi = useNoteApi()
const config = useRuntimeConfig()
const gatewayBase = config.public.apiBase as string

const keyword = computed(() => route.query.q as string || '')
const searchList = ref<NoteDto[]>([])
const isLoading = ref(false)

// [修复 1] 确保有 return
const resolveCoverUrl = (path: string) => {
    if (!path) return 'https://placehold.co/600x400?text=No+Image'
    if (path.startsWith('http')) return path
    return `${gatewayBase}/api/file/image/${path}`
}

const doSearch = async () => {
    if (!keyword.value) return
    isLoading.value = true

    try {
        const res = await noteApi.searchNotes(keyword.value)
        if (res.isSuccess && res.data) {
            // [修复] 补全 NoteDto 缺失的字段
            searchList.value = res.data.map(item => ({
                ...item,
                coverUrl: resolveCoverUrl(item.coverImage),
                coverWidth: 600,
                coverHeight: 800,
                isLiked: !!item.isLiked,
                likeCount: item.likeCount || 0,
                // 补全 NoteDto 要求的其他必填字段 (即使 API 没返回)
                authorId: item.authorId || '',
                authorName: item.authorName || 'Unknown',
                authorAvatar: item.authorAvatar || '',
                imageUrls: []
            }))
        }
    } finally {
        isLoading.value = false
    }
}

watch(keyword, doSearch, { immediate: true })
</script>

<template>
    <div class="min-h-screen bg-[#0f0f0f] text-gray-100">
        <div class="sticky top-0 z-50 bg-[#1a1a1a] border-b border-gray-800 p-4 flex items-center gap-4">
            <button class="text-2xl" @click="router.back()">←</button>
            <div class="flex-1 bg-[#2a2a2a] rounded-full px-4 py-2 flex items-center">
                <span class="mr-2 text-gray-500">🔍</span>
                <!-- [修复 2] 添加类型断言 ($event.target as HTMLInputElement).value -->
                <input :value="keyword" class="bg-transparent border-none outline-none text-sm text-white w-full"
                    @keyup.enter="router.push(`/search?q=${($event.target as HTMLInputElement).value}`)">
            </div>
        </div>

        <div class="p-4">
            <h2 class="mb-4 text-gray-400 text-sm">"{{ keyword }}" 的搜索结果</h2>

            <MasonryFeed :items="searchList" :is-loading="isLoading" :load-more="() => { }" />

            <div v-if="!isLoading && searchList.length === 0" class="text-center py-20 text-gray-500">
                没有找到相关笔记
            </div>
        </div>
    </div>
</template>