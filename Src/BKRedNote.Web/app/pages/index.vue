<script setup lang="ts">
import { useUserStore } from '~/stores/user'
import MasonryFeed from '~/components/business/MasonryFeed.vue'
import type { NoteDto } from '~/types/note'
import { useNoteApi } from '~/composables/api/note' // 引入 API
import { consola } from 'consola'
import { useSocialApi } from '~/composables/api/social' // 引入 social api

const socialApi = useSocialApi()
const userStore = useUserStore()
const router = useRouter()
const noteApi = useNoteApi()


// npm install @opentelemetry/api \
//             @opentelemetry/sdk-node \
//             @opentelemetry/auto-instrumentations-node \
//             @opentelemetry/exporter-trace-otlp-http

// ==========================================
// 业务逻辑
// ==========================================
const feedList = ref<NoteDto[]>([])
const isLoading = ref(false)
const page = ref(1)
const isFinished = ref(false) // 是否已加载完所有数据

const config = useRuntimeConfig()
// 获取网关地址 (例如 http://localhost:5043)
const gatewayBase = config.public.apiBase

// 图片 URL 处理工具 (解决 Docker 内部 minio 地址前端无法访问的问题)
const resolveCoverUrl = (path: string) => {
    if (!path) return 'https://placehold.co/600x400?text=No+Image'

    // 兼容旧数据：如果是 http 开头的完整 URL，直接返回
    if (path.startsWith('http')) return path

    // 新数据 (Key)：拼接后端代理接口
    // 最终结果: http://localhost:5043/api/file/image/2026/01/09/abc.png
    return `${gatewayBase}/api/file/image/${path}`
}

const loadMoreNotes = async () => {
    if (isLoading.value || isFinished.value) return
    isLoading.value = true

    try {
        // 1. 调用 BFF 接口
        const res = await noteApi.getFeed(page.value)

        if (res.isSuccess && res.data && res.data.length > 0) {

            // 2. 简单适配
            const adaptedNotes = res.data.map(item => ({
                ...item,
                coverUrl: resolveCoverUrl(item.coverImage),
                coverWidth: 600,
                coverHeight: 600 + Math.floor(Math.random() * 400),
                authorName: item.authorName || 'Momo',
                authorAvatar: item.authorAvatar || `https://api.dicebear.com/7.x/avataaars/svg?seed=${item.authorId || item.id}`, // 兼容处理
                isLiked: !!item.isLiked,
                likeCount: item.likeCount || 0
            }))
            // 3. 去重并追加
            const existingIds = new Set(feedList.value.map(n => n.id))
            const uniqueNotes = adaptedNotes.filter(n => !existingIds.has(n.id))

            if (uniqueNotes.length > 0) {
                feedList.value = [...feedList.value, ...uniqueNotes]
                page.value++
            }
        } else {
            isFinished.value = true
        }
    } catch (e) {
        consola.error('加载Feed流失败', e)
    } finally {
        isLoading.value = false
    }
}
// 初始化
onMounted(() => {
    loadMoreNotes()
})

const handleLogout = () => {
    userStore.logout()
    router.push('/login')
}
</script>

<template>
    <div class="min-h-screen bg-[#0f0f0f] text-gray-100">
        <nav class="bg-[#1a1a1a] border-b border-gray-800 sticky top-0 z-50">
            <div class="max-w-[1920px] mx-auto px-4 sm:px-6 lg:px-8">
                <div class="flex justify-between h-16">
                    <div class="flex items-center cursor-pointer" @click="router.push('/')">
                        <h1 class="text-2xl font-black text-red-500 tracking-tighter">RedNote</h1>
                    </div>

                    <div class="hidden md:flex flex-1 max-w-2xl mx-10 items-center">
                        <div class="w-full bg-[#2a2a2a] rounded-full px-4 py-2.5 flex items-center">
                            <span class="mr-3 text-gray-500">🔍</span>
                            <input type="text" placeholder="搜索笔记..."
                                class="bg-transparent border-none outline-none text-sm text-white w-full" />
                        </div>
                    </div>

                    <div class="flex items-center space-x-4">
                        <button @click="router.push('/publish')"
                            class="bg-white text-black px-4 py-1.5 rounded-full text-sm font-bold hover:opacity-90">
                            + 发布
                        </button>

                        <div v-if="userStore.isLoggedIn" class="flex items-center gap-3">
                            <span class="text-sm font-bold">{{ userStore.userInfo?.nickname || '我' }}</span>
                            <button @click="handleLogout" class="text-gray-400 text-sm hover:text-white">退出</button>
                        </div>
                        <div v-else>
                            <NuxtLink to="/login" class="text-gray-300 hover:text-white text-sm font-bold">登录</NuxtLink>
                        </div>
                    </div>
                </div>
            </div>
        </nav>

        <!-- 主内容区 -->
        <main class="max-w-[1920px] mx-auto py-6 px-2 sm:px-4 lg:px-8">
            <MasonryFeed :items="feedList" :is-loading="isLoading" :load-more="loadMoreNotes" />

            <!-- 空状态 / 结束状态 -->
            <div v-if="isFinished && feedList.length > 0" class="text-center py-8 text-gray-600 text-sm">
                - 到底啦，再去发一篇吧 -
            </div>
            <div v-if="isFinished && feedList.length === 0" class="text-center py-20 text-gray-500">
                <div class="text-4xl mb-4">📭</div>
                <p>暂无内容，快去发布第一篇笔记吧！</p>
                <button @click="router.push('/publish')"
                    class="mt-4 px-6 py-2 bg-red-600 text-white rounded-full text-sm">去发布</button>
            </div>
        </main>
    </div>
</template>