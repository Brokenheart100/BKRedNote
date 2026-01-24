<script setup lang="ts">
import { computed } from 'vue';
import type { NoteDto } from '~/types/note'

const props = defineProps<{ note: NoteDto }>()

const aspectRatio = computed(() => {
    // 简单的防守：防止除以0
    return props.note.coverWidth > 0
        ? props.note.coverHeight / props.note.coverWidth
        : 1.33 // 默认 3:4
})

const emit = defineEmits(['click'])

const goDetail = () => {
    // router.push 已被移除，改为发射事件
    emit('click', props.note)
}
</script>

<template>
    <UCard as="article" class="mb-4 cursor-pointer group overflow-hidden border-none" :ui="{
        root: 'transition-all duration-300 hover:-translate-y-1 hover:ring-2 hover:ring-primary-500 shadow-sm hover:shadow-xl rounded-xl',
        body: 'p-0 sm:p-0'
    }" @click="goDetail">
        <!-- 1. 图片封面区域 -->
        <div class="relative w-full bg-gray-100 overflow-hidden">
            <!-- 动态占位 -->
            <div :style="{ paddingBottom: `${aspectRatio * 100}%` }" />
            <NuxtImg :src="note.coverUrl" alt="cover" width="300" format="webp" loading="lazy"
                class="absolute top-0 left-0 w-full h-full object-cover transition-transform duration-500 group-hover:scale-105" />

            <!-- 视频标识 -->
            <div v-if="note.coverHeight > 800"
                class="absolute top-2 right-2 bg-black/30 backdrop-blur-md rounded-full p-1.5">
                <UIcon name="i-heroicons-play-20-solid" class="w-4 h-4 text-white" />
            </div>
        </div>

        <!-- 2. 文字与交互内容区 -->
        <div class="p-3 space-y-2.5">
            <h3 class="text-sm font-bold text-gray-800 dark:text-gray-100 leading-snug line-clamp-2 min-h-10">
                {{ note.title }}
            </h3>

            <div class="flex items-center justify-between">
                <UUser :name="note.authorName" :avatar="{
                    src: note.authorAvatar,
                    alt: note.authorName,
                    size: 'xs'
                }" :ui="{
                    root: 'gap-2 overflow-hidden max-w-[120px]',
                    name: 'text-[11px] font-medium truncate text-gray-600 dark:text-gray-400'
                }" />

                <!-- 自动引入的组件 -->
                <CommonLikeButton :id="note.id" :initial-liked="note.isLiked" :initial-count="note.likeCount" />
            </div>
        </div>
    </UCard>
</template>

<style scoped>
.break-inside-avoid {
    break-inside: avoid;
}
</style>