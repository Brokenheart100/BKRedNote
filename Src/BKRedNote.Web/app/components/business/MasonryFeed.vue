<script setup lang="ts">
import type { NoteDto } from '~/types/note'
import { useIntersectionObserver, useWindowSize } from '@vueuse/core'
import { ref, computed, watch, onMounted } from 'vue'
import { consola } from 'consola'


const props = defineProps<{
    items: NoteDto[]
    loadMore: () => void
    isLoading: boolean
}>()

const emit = defineEmits(['select'])

// 处理卡片点击
const handleCardClick = (note: NoteDto) => {
    consola.log('2. [Feed] 收到卡片点击，向上发射 select', note.id)
    emit('select', note)
}

// 1. 响应式布局参数 (兼容 SSR)
const { width } = useWindowSize()
const isMounted = ref(false)

onMounted(() => {
    isMounted.value = true
})

// 计算列数
const columnCount = computed(() => {
    if (!isMounted.value) return 2
    if (width.value < 640) return 2
    if (width.value < 1024) return 3
    return 4
})

// 2. 核心状态
const columns = ref<NoteDto[][]>([])
const columnHeights = ref<number[]>([])
const processedCount = ref(0)

const initColumns = () => {
    columns.value = Array.from({ length: columnCount.value }, () => [])
    columnHeights.value = Array(columnCount.value).fill(0)
    processedCount.value = 0
}

const distributeItems = (list: NoteDto[]) => {
    list.forEach(item => {
        // 贪心算法：寻找最短列
        const minHeight = Math.min(...columnHeights.value)
        const minHeightIndex = columnHeights.value.indexOf(minHeight)

        // [修复 1] 安全访问数组元素，防止 minHeightIndex 为 -1 或数组未初始化
        const targetColumn = columns.value[minHeightIndex]
        if (targetColumn) {
            targetColumn.push(item)

            // 高度估算
            const aspectRatio = item.coverHeight / item.coverWidth
            const estimatedHeight = aspectRatio * 100 + 80

            // 安全更新高度
            const currentHeight = columnHeights.value[minHeightIndex] ?? 0
            columnHeights.value[minHeightIndex] = currentHeight + estimatedHeight
        }
    })
}

// 3. 监听器
watch(columnCount, () => {
    initColumns()
    distributeItems(props.items)
    processedCount.value = props.items.length
}, { flush: 'post' })

watch(() => props.items, (newVal) => {
    if (newVal.length === 0 || newVal.length < processedCount.value) {
        initColumns()
    }

    if (newVal.length > processedCount.value) {
        const newItems = newVal.slice(processedCount.value)
        if (columns.value.length === 0) initColumns()
        distributeItems(newItems)
        processedCount.value = newVal.length
    }
}, { immediate: true, deep: true })

// 4. 无限滚动
const bottomRef = ref<HTMLElement | null>(null)
useIntersectionObserver(
    bottomRef,
    (entries) => {
        // [修复 2] 不在参数中解构数组，先判断第一个 entry 是否存在
        const entry = entries[0]
        if (entry?.isIntersecting && !props.isLoading && processedCount.value > 0) {
            props.loadMore()
        }
    },
    { rootMargin: '400px' }
)
</script>

<template>
    <div class="w-full">
        <!-- 瀑布流主容器 -->
        <div class="flex gap-4 items-start">
            <div v-for="(col, colIdx) in columns" :key="colIdx" class="flex-1 flex flex-col gap-4">
                <TransitionGroup name="fade-slide">
                    <!-- 使用自动引入的组件名 -->
                    <BusinessNoteCard v-for="note in col" :key="note.id" :note="note" @click="handleCardClick(note)" />
                </TransitionGroup>
            </div>
        </div>

        <!-- 底部状态栏 (使用 Nuxt UI 风格) -->
        <div ref="bottomRef" class="py-12 flex justify-center items-center gap-2">
            <template v-if="isLoading">
                <UIcon name="i-heroicons-arrow-path" class="w-5 h-5 animate-spin text-primary-500" />
                <span class="text-sm text-gray-500 font-medium">正在发现更多美好...</span>
            </template>
            <div v-else class="h-1 w-full max-w-25 bg-gray-100 rounded-full" />
        </div>
    </div>
</template>

<style scoped>
.fade-slide-enter-active {
    transition: all 0.4s cubic-bezier(0.3, 0, 0.2, 1);
}

.fade-slide-enter-from {
    opacity: 0;
    transform: translateY(30px);
}

.fade-slide-move {
    transition: transform 0.4s ease;
}
</style>