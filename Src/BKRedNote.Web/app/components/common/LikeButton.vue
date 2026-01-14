<script setup lang="ts">
import { useSocialApi } from '~/composables/api/social'
import { consola } from 'consola'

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
    } catch (err) {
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
    <button @click="toggle" class="flex items-center gap-1 group cursor-pointer active:scale-90 transition-transform">
        <div class="relative w-5 h-5">
            <!-- 空心心 (未点赞) - 使用 SVG -->
            <svg v-show="!isLiked" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" stroke-width="1.5"
                stroke="currentColor"
                class="w-5 h-5 text-gray-500 group-hover:text-gray-700 transition-colors absolute inset-0">
                <path stroke-linecap="round" stroke-linejoin="round"
                    d="M21 8.25c0-2.485-2.099-4.5-4.688-4.5-1.935 0-3.597 1.126-4.312 2.733-.715-1.607-2.377-2.733-4.313-2.733C5.1 3.75 3 5.765 3 8.25c0 7.22 9 12 9 12s9-4.78 9-12Z" />
            </svg>

            <!-- 实心心 (已点赞) - 使用 SVG -->
            <svg v-show="isLiked" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor"
                class="w-5 h-5 text-red-500 absolute inset-0" :class="{ 'animate-ping-once': isAnimating }">
                <path
                    d="M11.645 20.91l-.007-.003-.022-.012a15.247 15.247 0 01-.383-.218 25.18 25.18 0 01-4.244-3.17C4.688 15.36 2.25 12.174 2.25 8.25 2.25 5.322 4.714 3 7.688 3A5.5 5.5 0 0112 5.052 5.5 5.5 0 0116.313 3c2.973 0 5.437 2.322 5.437 5.25 0 3.925-2.438 7.111-4.739 9.256a25.175 25.175 0 01-4.244 3.17 15.247 15.247 0 01-.383.219l-.022.012-.007.004-.003.001a.752.752 0 01-.704 0l-.003-.001z" />
            </svg>
        </div>

        <span class="text-xs font-medium tabular-nums" :class="isLiked ? 'text-red-500' : 'text-gray-500'">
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