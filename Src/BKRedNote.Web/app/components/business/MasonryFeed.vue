<script setup lang="ts">
import type { NoteDto } from '~/types/note'
import { useIntersectionObserver, useWindowSize } from '@vueuse/core'
import NoteCard from '~/components/business/NoteCard.vue'

const props = defineProps<{
    items: NoteDto[]
    loadMore: () => void
    isLoading: boolean
}>()

// 1. 响应式列数
const { width } = useWindowSize()
const columnCount = computed(() => {
    if (width.value < 640) return 2 // sm
    if (width.value < 1024) return 3 // lg
    return 4 // xl+
})

// 2. 状态管理
const columns = ref<NoteDto[][]>([])
const columnHeights = ref<number[]>([])
// [关键新增] 内部计数器，精准追踪已渲染的条数，防止重复
const processedCount = ref(0)

// 初始化
const initColumns = () => {
    columns.value = Array.from({ length: columnCount.value }, () => [])
    columnHeights.value = Array(columnCount.value).fill(0)
    processedCount.value = 0
}

// 核心分配算法
const distributeItems = (list: NoteDto[]) => {
    list.forEach(item => {
        const minHeightIndex = columnHeights.value.indexOf(Math.min(...columnHeights.value))

        // 安全访问
        if (!columns.value[minHeightIndex]) {
            columns.value[minHeightIndex] = []
        }
        columns.value[minHeightIndex].push(item)

        const currentHeight = columnHeights.value[minHeightIndex] ?? 0
        // 必填字段，直接计算
        const itemHeight = (item.coverHeight / item.coverWidth) * 100 + 80

        columnHeights.value[minHeightIndex] = currentHeight + itemHeight
    })
}

// 3. 监听逻辑 (只保留一份！)

// A. 监听窗口缩放/列数变化 -> 全部重排
watch(columnCount, () => {
    initColumns() // 清空
    distributeItems(props.items) // 重新分配所有
    processedCount.value = props.items.length // 同步计数器
})

// B. 监听数据源变化 -> 增量追加
watch(() => props.items, (newVal) => {
    // 情况 1: 列表被外部清空 (下拉刷新)
    if (newVal.length < processedCount.value) {
        initColumns()
        // 此时 processedCount 已在 initColumns 中归零
    }

    // 情况 2: 有新数据追加
    if (newVal.length > processedCount.value) {
        // [关键] 只截取还没有处理过的新数据
        const newItems = newVal.slice(processedCount.value)

        // 防御性检查：如果列还没初始化
        if (columns.value.length === 0) {
            columns.value = Array.from({ length: columnCount.value }, () => [])
            columnHeights.value = Array(columnCount.value).fill(0)
        }

        distributeItems(newItems)

        // 更新指针
        processedCount.value = newVal.length
    }
}, { immediate: true, deep: true })


// 4. 无限滚动触底检测
const bottomRef = ref<HTMLElement | null>(null)
useIntersectionObserver(
    bottomRef,
    (entries) => {
        const entry = entries[0]
        if (entry?.isIntersecting && !props.isLoading) {
            props.loadMore()
        }
    },
    { rootMargin: '200px' }
)
</script>

<template>
    <div class="w-full">
        <!-- 瀑布流容器 -->
        <div class="flex gap-3 md:gap-4 items-start">
            <div v-for="(col, index) in columns" :key="index" class="flex-1 flex flex-col gap-3 md:gap-4">
                <NoteCard v-for="note in col" :key="note.id" :note="note" />
            </div>
        </div>

        <!-- 触底加载状态 -->
        <div ref="bottomRef" class="py-8 text-center text-gray-400 text-sm">
            <span v-if="isLoading">
                <span class="inline-block animate-spin mr-2">⟳</span> 正在加载更多好笔记...
            </span>
            <span v-else class="h-4 block"></span>
        </div>
    </div>
</template>