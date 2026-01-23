<script setup lang="ts">
import { useNoteApi } from '~/composables/api/note'
import type { NoteDto } from '~/types/note'
import LikeButton from '~/components/common/LikeButton.vue'
import { createError, useAsyncData, useRoute, useRuntimeConfig, useSeoMeta } from 'nuxt/app'
import { ref } from 'vue'

const route = useRoute()
const noteApi = useNoteApi()
const config = useRuntimeConfig()

// 获取网关地址 (用于拼接图片代理链接)
const gatewayBase = config.public.apiBase
const noteId = route.params.id as string

// ==========================================
// 1. SSR 数据获取 (核心)
// ==========================================
const { data: note, error } = await useAsyncData(`note-${noteId}`, async () => {
  // 调用 BFF 聚合接口
  const res = await noteApi.getDetail(noteId)

  if (!res.isSuccess || !res.data) {
    throw createError({ statusCode: 404, statusMessage: '笔记不存在或已被删除' })
  }

  const item = res.data

  // 图片地址处理逻辑 (与首页保持一致)
  const fixUrl = (path: string) => {
    if (!path) return 'https://placehold.co/600x400?text=No+Image'

    // 1. 兼容旧数据 (完整 http 地址)
    // 如果是 minio 内部地址，替换为 localhost 以便浏览器访问
    if (path.startsWith('http')) {
      return path.replace('http://minio:', 'http://localhost:')
    }

    // 2. 新数据 (Key): 拼接后端代理接口
    // 格式: http://localhost:5043/api/file/image/2026/01/10/xxx.png
    return `${gatewayBase}/api/file/image/${path}`
  }

  // 数据适配
  return {
    ...item,
    coverUrl: fixUrl(item.coverImage),
    // 如果没有多图，用封面图填充数组，保证画廊有图显示
    imageUrls: (item.imageUrls && item.imageUrls.length > 0)
      ? item.imageUrls.map(fixUrl)
      : [fixUrl(item.coverImage)],

    authorName: item.authorName || 'Momo',
    authorAvatar: item.authorAvatar || `https://api.dicebear.com/7.x/avataaars/svg?seed=${item.authorId}`,

    // 确保这些字段有默认值
    isLiked: !!item.isLiked,
    likeCount: item.likeCount || 0,
    createdAt: item.createdAt
  } as NoteDto
})

// ==========================================
// 2. SEO Meta 配置
// ==========================================
useSeoMeta({
  title: () => note.value?.title ? `${note.value.title} - RedNote` : 'RedNote',
  description: () => note.value?.content?.substring(0, 100) || '分享生活，记录美好',
  ogTitle: () => note.value?.title,
  ogImage: () => note.value?.coverUrl
})

// ==========================================
// 3. 画廊交互逻辑
// ==========================================
const currentImageIndex = ref(0)

const nextImage = () => {
  if (!note.value?.imageUrls) return
  if (currentImageIndex.value < note.value.imageUrls.length - 1) {
    currentImageIndex.value++
  }
}

const prevImage = () => {
  if (currentImageIndex.value > 0) {
    currentImageIndex.value--
  }
}
</script>

<template>
  <div class="min-h-screen bg-white md:bg-gray-50 flex items-center justify-center py-0 md:py-8">

    <!-- 404 错误处理 -->
    <div v-if="error" class="text-center">
      <div class="text-6xl mb-4">🛸</div>
      <h1 class="text-2xl font-bold text-gray-800">笔记好像飞走了</h1>
      <NuxtLink to="/" class="text-red-500 hover:underline mt-4 block">返回首页</NuxtLink>
    </div>

    <!-- 详情卡片 -->
    <div v-else-if="note"
      class="bg-white md:rounded-2xl md:shadow-lg w-full max-w-6xl overflow-hidden flex flex-col md:flex-row min-h-[80vh] md:h-[85vh] border border-gray-100">

      <!-- 左侧：图片画廊 -->
      <div class="w-full md:w-3/5 bg-black relative flex items-center justify-center h-[50vh] md:h-auto select-none">

        <!-- 图片显示 -->
        <img :src="note.imageUrls?.[currentImageIndex]"
          class="max-w-full max-h-full object-contain transition-opacity duration-300" >

        <!-- 左右切换按钮 (仅当有多张图时显示) -->
        <div v-if="note.imageUrls && note.imageUrls.length > 1"
          class="absolute inset-0 flex items-center justify-between px-4 pointer-events-none">
          <button class="pointer-events-auto bg-white/20 hover:bg-white/40 text-white rounded-full p-2 backdrop-blur-md transition-opacity"
            :class="{ 'opacity-0 cursor-default': currentImageIndex === 0 }"
            @click="prevImage">
            <div class="i-heroicons-chevron-left w-6 h-6">←</div>
          </button>

          <button class="pointer-events-auto bg-white/20 hover:bg-white/40 text-white rounded-full p-2 backdrop-blur-md transition-opacity"
            :class="{ 'opacity-0 cursor-default': currentImageIndex === (note.imageUrls.length - 1) }"
            @click="nextImage">
            <div class="i-heroicons-chevron-right w-6 h-6">→</div>
          </button>
        </div>

        <!-- 底部指示点 -->
        <div v-if="note.imageUrls && note.imageUrls.length > 1" class="absolute bottom-6 flex gap-2">
          <div v-for="(_, idx) in note.imageUrls" :key="idx" class="w-2 h-2 rounded-full transition-all duration-300"
            :class="idx === currentImageIndex ? 'bg-white w-4' : 'bg-white/40'"/>
        </div>
      </div>

      <!-- 右侧：内容交互区 -->
      <div class="w-full md:w-2/5 flex flex-col h-full bg-white relative">

        <!-- 顶部作者栏 -->
        <div class="p-5 flex items-center justify-between border-b border-gray-50 sticky top-0 bg-white z-10">
          <div class="flex items-center gap-3">
            <div class="p-0.5 border border-gray-200 rounded-full">
              <img :src="note.authorAvatar" class="w-9 h-9 rounded-full object-cover">
            </div>
            <span class="font-bold text-gray-800 text-sm">{{ note.authorName }}</span>
          </div>
          <button
            class="text-red-500 font-bold text-sm border border-red-500 px-5 py-1.5 rounded-full hover:bg-red-50 transition">
            关注
          </button>
        </div>

        <!-- 滚动内容区 -->
        <div class="flex-1 overflow-y-auto p-6 scrollbar-thin">
          <h1 class="text-xl font-bold text-gray-900 mb-3 leading-snug">
            {{ note.title }}
          </h1>

          <p class="text-gray-700 whitespace-pre-wrap leading-relaxed text-base">
            {{ note.content }}
          </p>

          <div class="mt-6 text-gray-400 text-xs flex justify-between">
            <span>发布于 {{ new Date(note.createdAt || Date.now()).toLocaleDateString() }}</span>
            <span>IP属地：未知</span>
          </div>

          <hr class="my-6 border-gray-100" >

          <!-- 评论区占位 -->
          <div class="space-y-4">
            <p class="text-sm text-gray-500 font-bold">共 0 条评论</p>
            <div class="flex flex-col items-center justify-center py-12 text-gray-300 gap-2">
              <div class="text-4xl opacity-50">💬</div>
              <div class="text-xs">还没有人评论，快来抢沙发～</div>
            </div>
          </div>
        </div>

        <!-- 底部操作栏 -->
        <div
          class="p-4 border-t border-gray-100 flex items-center justify-between bg-white absolute bottom-0 w-full md:static z-20">
          <div class="flex items-center gap-1 bg-gray-100 rounded-full px-4 py-2 flex-1 mr-4">
            <span class="text-gray-400">✎</span>
            <input type="text" placeholder="说点什么..."
              class="bg-transparent border-none outline-none text-sm w-full placeholder-gray-400 text-gray-700">
          </div>

          <div class="flex items-center gap-5 text-gray-600">

            <!-- [集成] 点赞按钮组件 -->
            <div class="flex flex-col items-center gap-0.5">
              <LikeButton :id="note.id" :initial-liked="note.isLiked" :initial-count="note.likeCount" />
            </div>

            <button class="flex items-center gap-1 hover:text-yellow-500 transition group cursor-pointer">
              <div class="i-heroicons-star w-6 h-6 group-hover:scale-110 transition-transform">⭐</div>
              <span class="text-xs font-medium tabular-nums">收藏</span>
            </button>

            <button class="flex items-center gap-1 hover:text-blue-500 transition group cursor-pointer">
              <div class="i-heroicons-chat-bubble-oval-left w-6 h-6 group-hover:scale-110 transition-transform">💬</div>
              <span class="text-xs font-medium tabular-nums">评论</span>
            </button>
          </div>
        </div>
      </div>

    </div>
  </div>
</template>

<style scoped>
/* 自定义滚动条样式 */
.scrollbar-thin::-webkit-scrollbar {
  width: 5px;
}

.scrollbar-thin::-webkit-scrollbar-track {
  background: transparent;
}

.scrollbar-thin::-webkit-scrollbar-thumb {
  background-color: #e5e5e5;
  border-radius: 20px;
}

.scrollbar-thin::-webkit-scrollbar-thumb:hover {
  background-color: #d4d4d4;
}
</style>