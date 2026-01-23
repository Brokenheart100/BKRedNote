<script setup lang="ts">
import { useSocialApi } from '~/composables/api/social'
import { ref } from 'vue';

const props = defineProps<{
    id: string
    initialLiked: boolean
    initialCount: number
}>()

const socialApi = useSocialApi()

// 内部状态
const isLiked = ref(props.initialLiked)
const count = ref(props.initialCount)
const isAnimating = ref(false)

const toggle = async (e: Event) => {
    e.stopPropagation() // 阻止冒泡，防止跳转详情页

    // 1. 乐观更新
    const previousState = isLiked.value
    const previousCount = count.value

    isLiked.value = !isLiked.value
    count.value += isLiked.value ? 1 : -1
    isAnimating.value = true

    // 2. 发送请求
    try {
        const res = await socialApi.toggleLike(props.id)
        // 注意：如果你的后端没开启 SocialService，这里会 404，
        // 前端会回滚状态。这是符合预期的。
        if (!res.isSuccess) throw new Error(res.message)
    } catch {
        // 3. 失败回滚
        isLiked.value = previousState
        count.value = previousCount
        // consola.error('点赞失败，已回滚') // 调试时可打开
    } finally {
        setTimeout(() => isAnimating.value = false, 300)
    }
}
</script>

<template>
    <button class="flex items-center gap-1 group cursor-pointer active:scale-90 transition-transform" @click="toggle">
        <!-- Nuxt UI 动态图标 -->
        <UIcon :name="isLiked ? 'i-heroicons-heart-20-solid' : 'i-heroicons-heart'" class="w-5 h-5 transition-colors"
            :class="isLiked ? 'text-primary-500' : 'text-gray-500 group-hover:text-gray-700'" />

        <span class="text-xs font-medium tabular-nums" :class="isLiked ? 'text-primary-500' : 'text-gray-500'">
            {{ count > 0 ? count : '赞' }}
        </span>
    </button>
</template>

<style scoped>
@keyframes heart-burst {
    0% {
        transform: scale(1);
    }

    50% {
        transform: scale(1.3);
    }

    100% {
        transform: scale(1);
    }
}

.animate-ping-once {
    animation: heart-burst 0.3s cubic-bezier(0.175, 0.885, 0.32, 1.275);
}
</style>