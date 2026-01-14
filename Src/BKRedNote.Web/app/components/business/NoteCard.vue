<script setup lang="ts">
import type { NoteDto } from '~/types/note'
import LikeButton from '~/components/common/LikeButton.vue'

const props = defineProps<{ note: NoteDto }>()
const router = useRouter()

// 计算图片显示时的宽高比
const aspectRatio = computed(() => {
    return (props.note.coverHeight / props.note.coverWidth)
})

const goDetail = () => {
    router.push(`/note/${props.note.id}`)
}
</script>

<template>
    <!-- [修复] 移除多余的外层 div，只保留一个根节点 -->
    <div @click="goDetail"
        class="group bg-white rounded-xl break-inside-avoid mb-4 overflow-hidden shadow-sm hover:shadow-md transition-shadow duration-300 cursor-pointer border border-gray-100">
        <!-- 图片区域 -->
        <div class="relative w-full bg-gray-100 overflow-hidden">
            <!-- 占位防止抖动 -->
            <div :style="{ paddingBottom: `${aspectRatio * 100}%` }"></div>

            <img :src="note.coverUrl" loading="lazy" alt="cover"
                class="absolute top-0 left-0 w-full h-full object-cover transition-transform duration-500 group-hover:scale-105" />

            <!-- 视频标识 -->
            <div class="absolute top-2 right-2 bg-black/20 backdrop-blur-sm rounded-full p-1">
                <!-- 这里为了通用性，换成 SVG 图标 -->
                <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor"
                    class="w-3 h-3 text-white">
                    <path fill-rule="evenodd"
                        d="M4.5 5.653c0-1.426 1.529-2.33 2.779-1.643l11.54 6.348c1.295.712 1.295 2.573 0 3.285L7.28 19.991c-1.25.687-2.779-.217-2.779-1.643V5.653z"
                        clip-rule="evenodd" />
                </svg>
            </div>
        </div>

        <!-- 内容区域 -->
        <div class="p-3">
            <!-- 标题 -->
            <h3 class="text-sm font-bold text-gray-800 leading-snug line-clamp-2 mb-2">
                {{ note.title }}
            </h3>

            <!-- 底部信息 -->
            <div class="flex items-center justify-between">
                <!-- 作者 -->
                <div class="flex items-center gap-2">
                    <img :src="note.authorAvatar" class="w-5 h-5 rounded-full object-cover border border-gray-100">
                    <span class="text-xs text-gray-500 truncate max-w-[80px]">{{ note.authorName }}</span>
                </div>

                <!-- [关键修复] 只保留 LikeButton，删除了旧的 SVG 代码 -->
                <LikeButton :id="note.id" :initial-liked="note.isLiked" :initial-count="note.likeCount" />
            </div>
        </div>
    </div>
</template>