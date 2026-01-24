<script setup lang="ts">
import { consola } from 'consola'
import type { NoteDto } from '~/types/note'
import { useUserStore } from '~/stores/user'
import { useRouter, useRuntimeConfig } from 'nuxt/app'
import { useNoteApi } from '~/composables/api/note'
import { onMounted, ref } from 'vue'
import MasonryFeed from '~/components/business/MasonryFeed.vue'
import NoteDetailContent from '~/components/business/NoteDetailContent.vue'

// 1. 业务 API 逻辑
const userStore = useUserStore()
const router = useRouter()
const noteApi = useNoteApi()
const config = useRuntimeConfig()
const gatewayBase = config.public.apiBase as string

// 2. 状态管理
const feedList = ref<NoteDto[]>([])
const isLoading = ref(false)
const page = ref(1)
const isFinished = ref(false)

// 3. 搜索处理
const searchRef = ref('')
const handleSearch = () => {
    if (!searchRef.value.trim()) return
    router.push(`/search?q=${encodeURIComponent(searchRef.value)}`)
}

const isDetailOpen = ref(false)
const selectedNoteId = ref<string>('')

const openDetail = (note: NoteDto) => {
    selectedNoteId.value = note.id
    isDetailOpen.value = true
    consola.log('点击笔记:', note.id)
    // (可选) 修改 URL 但不跳转，方便分享 (HTML5 History API)
    // window.history.pushState({}, '', `/note/${note.id}`)
}

// const handleModalClose = () => {
//     isDetailOpen.value = false
//     // (可选) 恢复 URL
//     // window.history.pushState({}, '', '/')
// }

// 4. 图片 URL 处理 (Docker 内部解析)
const resolveCoverUrl = (path: string) => {
    if (!path) return 'https://placehold.co/600x400?text=No+Image'
    if (path.startsWith('http')) return path
    return `${gatewayBase}/api/file/image/${path}`
}

// 5. 核心加载逻辑
const loadMoreNotes = async () => {
    if (isLoading.value || isFinished.value) return
    isLoading.value = true

    try {
        const res = await noteApi.getFeed(page.value)

        if (res.isSuccess && res.data && res.data.length > 0) {
            const adaptedNotes = res.data.map(item => ({
                ...item,
                coverUrl: resolveCoverUrl(item.coverImage),
                coverWidth: 600,
                coverHeight: 600 + Math.floor(Math.random() * 400),
                authorName: item.authorName || '匿名用户',
                authorAvatar: item.authorAvatar || `https://api.dicebear.com/7.x/avataaars/svg?seed=${item.authorId || item.id}`,
                isLiked: !!item.isLiked,
                likeCount: item.likeCount || 0
            }))

            // 去重并追加
            const existingIds = new Set(feedList.value.map(n => n.id))
            const uniqueNotes = adaptedNotes.filter(n => !existingIds.has(n.id))

            if (uniqueNotes.length > 0) {
                feedList.value = [...feedList.value, ...uniqueNotes]
                page.value++
            }
        } else {
            isFinished.value = true
            consola.info('[Feed] 数据已全部加载完毕')
        }
    } catch (e) {
        consola.error('[Feed] 加载失败:', e)
    } finally {
        isLoading.value = false
    }
}

// 6. 生命周期
onMounted(() => {
    // 依赖 MasonryFeed 内部触发第一次加载，或者此处手动触发
    if (feedList.value.length === 0) loadMoreNotes()
})

const handleLogout = () => {
    userStore.logout()
}
</script>

<template>
    <div class="min-h-screen bg-gray-50 dark:bg-[#0f0f0f] text-gray-900 dark:text-gray-100">

        <!-- 导航栏：企业级吸顶效果 -->
        <header
            class="bg-white dark:bg-[#1a1a1a] border-b border-gray-100 dark:border-gray-800 sticky top-0 z-50 transition-colors">
            <UContainer :ui="{ constrained: 'max-w-[1920px]' }">
                <div class="max-w-480 mx-auto px-4 sm:px-6 lg:px-12">
                    <div class="flex justify-between items-center h-16 gap-4">

                        <!-- Logo Section -->
                        <div class="flex items-center cursor-pointer shrink-0" @click="router.push('/')">
                            <h1 class="text-2xl font-black text-primary-500 tracking-tighter">RedNote</h1>
                        </div>

                        <!-- Search Section：使用 UInput -->
                        <div class="hidden md:flex flex-1 max-w-2xl">
                            <UInput v-model="searchRef" icon="i-heroicons-magnifying-glass" size="md" color="neutral"
                                variant="subtle" placeholder="探索你感兴趣的内容..." class="w-full"
                                :ui="{ root: 'rounded-full' }" @keyup.enter="handleSearch">
                                <template #trailing>
                                    <UKbd size="sm">Enter</UKbd>
                                </template>
                            </UInput>
                        </div>

                        <!-- Action Section：使用 UButton 和 UAvatar -->
                        <div class="flex items-center gap-2 sm:gap-4 shrink-0">
                            <UButton icon="i-heroicons-plus-circle" label="发布" color="primary" variant="solid"
                                class="hidden sm:flex font-bold" @click="router.push('/publish')" />

                            <template v-if="userStore.isLoggedIn">
                                <div class="flex items-center gap-3 pl-2 border-l border-gray-200 dark:border-gray-700">
                                    <UAvatar :src="userStore.userInfo?.avatar"
                                        :alt="userStore.userInfo?.nickname || 'User'" size="sm"
                                        class="cursor-pointer ring-2 ring-transparent hover:ring-primary-500 transition-all" />
                                    <UButton variant="ghost" color="neutral" size="sm" label="退出"
                                        @click="handleLogout" />
                                </div>
                            </template>

                            <template v-else>
                                <UButton label="登录" color="primary" variant="ghost" class="font-bold" to="/login" />
                            </template>
                        </div>
                    </div>
                </div>
            </UContainer>
        </header>

        <!-- 瀑布流内容区 -->
        <main class="max-w-480 mx-auto py-6 px-4 sm:px-6 lg:px-12">

            <!-- 分类标签：暂时使用原生的横向滚动 -->
            <div class="flex gap-3 overflow-x-auto pb-6 mb-2 no-scrollbar">
                <UButton label="推荐" color="primary" variant="solid" size="sm" class="px-6" />
                <UButton v-for="tag in ['穿搭', '美食', '彩妆', '影视', '职场', '家居', '旅行', '健身', '数码']" :key="tag" :label="tag"
                    color="neutral" variant="ghost" size="sm" class="px-5 hover:bg-gray-100 dark:hover:bg-gray-800" />
            </div>

            <!-- 核心瀑布流组件 -->
            <MasonryFeed :items="feedList" :is-loading="isLoading" :load-more="loadMoreNotes" @select="openDetail" />

            <!-- 状态提示：使用语义化文字 -->
            <div class="py-12 text-center">
                <template v-if="isFinished && feedList.length > 0">
                    <p class="text-sm text-gray-400 flex items-center justify-center gap-2">
                        <span class="h-px w-8 bg-gray-200 dark:bg-gray-800" />
                        到底啦，快去分享你的生活吧
                        <span class="h-px w-8 bg-gray-200 dark:bg-gray-800" />
                    </p>
                </template>

                <div v-if="isFinished && feedList.length === 0" class="flex flex-col items-center py-20">
                    <UIcon name="i-heroicons-inbox" class="w-16 h-16 text-gray-200 dark:text-gray-800 mb-4" />
                    <p class="text-gray-500">还没有人发布笔记呢...</p>
                    <UButton label="发布第一篇笔记" color="primary" variant="soft" class="mt-4 px-8"
                        @click="router.push('/publish')" />
                </div>
            </div>


            <UModal v-model:open="isDetailOpen" title="笔记详情" description="查看笔记的详细图文内容" :ui="{
                // 1. 遮罩层
                overlay: 'bg-gray-900/80 backdrop-blur-sm',

                // 2. 弹窗容器尺寸
                content: 'w-full sm:max-w-5xl h-[85vh] bg-white rounded-2xl shadow-2xl overflow-hidden ring-0',

                // 3. [关键修复] 将标题和描述设置为 'sr-only' (Screen Reader Only)
                title: 'sr-only',
                description: 'sr-only'
            }">
                <!-- 4. 内容插槽 -->
                <template #content>
                    <div class="relative w-full h-full">

                        <!-- 关闭按钮 -->
                        <button
                            class="absolute top-4 left-4 z-60 bg-black/20 hover:bg-black/40 text-white rounded-full p-2 transition cursor-pointer backdrop-blur-md"
                            @click="isDetailOpen = false">
                            <UIcon name="i-heroicons-x-mark" class="w-6 h-6" />
                        </button>

                        <!-- 业务组件 -->
                        <NoteDetailContent v-if="isDetailOpen" :note-id="selectedNoteId" />

                    </div>
                </template>
            </UModal>



        </main>
    </div>
</template>

<style scoped>
.no-scrollbar::-webkit-scrollbar {
    display: none;
}

.no-scrollbar {
    -ms-overflow-style: none;
    scrollbar-width: none;
}
</style>