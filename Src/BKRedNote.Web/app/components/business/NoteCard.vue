<script setup lang="ts">
import type { NoteDto } from '~/types/note'

const props = defineProps<{ note: NoteDto }>()

// 计算图片显示时的宽高比 (Height / Width * 100%)
// 使用 padding-bottom hack 或者 aspect-ratio 属性来占位
const aspectRatio = computed(() => {
    return (props.note.coverHeight / props.note.coverWidth)
})
</script>

<template>
    <div
        class="group bg-white rounded-xl break-inside-avoid mb-4 overflow-hidden shadow-sm hover:shadow-md transition-shadow duration-300 cursor-pointer border border-gray-100">

        <!-- 图片区域：相对定位 -->
        <div class="relative w-full bg-gray-100 overflow-hidden">
            <!-- 
        核心技巧：使用 style 设置宽高比，
        即使图片还没加载出来，div 也会撑开正确的高度，
        彻底杜绝“布局抖动”！
      -->
            <div :style="{ paddingBottom: `${aspectRatio * 100}%` }"></div>

            <img :src="note.coverUrl" loading="lazy" alt="cover"
                class="absolute top-0 left-0 w-full h-full object-cover transition-transform duration-500 group-hover:scale-105" />

            <!-- 视频标识 (可选) -->
            <div class="absolute top-2 right-2 bg-black/20 backdrop-blur-sm rounded-full p-1">
                <div class="i-heroicons-play w-3 h-3 text-white"></div>
            </div>
        </div>

        <!-- 内容区域 -->
        <div class="p-3">
            <!-- 标题 -->
            <h3 class="text-sm font-bold text-gray-800 leading-snug line-clamp-2 mb-2">
                {{ note.title }}
            </h3>

            <!-- 底部信息：作者 + 点赞 -->
            <div class="flex items-center justify-between">
                <div class="flex items-center gap-2">
                    <img :src="note.authorAvatar" class="w-5 h-5 rounded-full object-cover border border-gray-100">
                    <span class="text-xs text-gray-500 truncate max-w-[80px]">{{ note.authorName }}</span>
                </div>

                <div class="flex items-center gap-1 text-gray-400">
                    <!-- 喜欢图标 (你可以用 Iconify 或 SVG) -->
                    <svg xmlns="http://www.w3.org/2000/svg"
                        :class="note.isLiked ? 'text-red-500 fill-current' : 'text-gray-400'"
                        class="w-4 h-4 transition-colors" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2"
                        fill="none">
                        <path stroke-linecap="round" stroke-linejoin="round"
                            d="M4.318 6.318a4.5 4.5 0 000 6.364L12 20.364l7.682-7.682a4.5 4.5 0 00-6.364-6.364L12 7.636l-1.318-1.318a4.5 4.5 0 00-6.364 0z" />
                    </svg>
                    <span class="text-xs">{{ note.likeCount }}</span>
                </div>
            </div>
        </div>
    </div>
</template>