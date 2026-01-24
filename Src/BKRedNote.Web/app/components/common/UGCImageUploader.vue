<script setup lang="ts">
// 定义 Props 和 Emit
const props = withDefaults(defineProps<{
    modelValue?: string[]  // 加个问号，变为可选
    max?: number
}>(), {
    modelValue: () => [], // 默认空数组
    max: 9
})

const emit = defineEmits(['update:modelValue', 'change'])

const fileInput = ref<HTMLInputElement | null>(null)
const previewList = ref<{ file?: File; url: string }[]>([])

// 1. 处理文件选择
const onFileChange = (e: Event) => {
    const files = (e.target as HTMLInputElement).files
    if (!files) return
    addFiles(Array.from(files))
}

// 2. 处理拖拽
const isDragging = ref(false)
const onDrop = (e: DragEvent) => {
    isDragging.value = false
    const files = e.dataTransfer?.files
    if (files) addFiles(Array.from(files))
}

const addFiles = (files: File[]) => {
    const limit = props.max || 9
    const remaining = limit - previewList.value.length

    const validFiles = files
        .filter(f => f.type.startsWith('image/'))
        .slice(0, remaining)

    validFiles.forEach(file => {
        const url = URL.createObjectURL(file)
        previewList.value.push({ file, url })
    })

    // 通知父组件选中的原始文件
    emit('change', previewList.value.map(p => p.file).filter(Boolean))
}

// 3. 删除图片
const remove = (index: number) => {
    previewList.value.splice(index, 1)
    emit('change', previewList.value.map(p => p.file).filter(Boolean))
}
</script>

<template>
    <div class="space-y-4">
        <div class="grid grid-cols-3 gap-2">
            <!-- 预览列表 -->
            <div v-for="(item, index) in previewList" :key="item.url"
                class="relative aspect-square rounded-lg overflow-hidden group border border-gray-100">
                <img :src="item.url" class="w-full h-full object-cover">
                <div
                    class="absolute inset-0 bg-black/40 opacity-0 group-hover:opacity-100 transition-opacity flex items-center justify-center">
                    <UButton color="error" variant="ghost" icon="i-heroicons-trash" size="xs" @click="remove(index)" />
                </div>
            </div>

            <!-- 上传按钮 -->
            <div v-if="previewList.length < (max || 9)"
                class="aspect-square border-2 border-dashed rounded-lg flex flex-col items-center justify-center cursor-pointer transition-all"
                :class="isDragging ? 'border-primary-500 bg-primary-50' : 'border-gray-200 bg-gray-50 hover:bg-gray-100'"
                @click="fileInput?.click()" @dragover.prevent="isDragging = true"
                @dragleave.prevent="isDragging = false" @drop.prevent="onDrop">
                <UIcon name="i-heroicons-plus" class="w-8 h-8 text-gray-400" />
                <span class="text-[10px] text-gray-400 mt-1">{{ previewList.length }} / {{ max || 9 }}</span>
            </div>
        </div>

        <input ref="fileInput" type="file" multiple accept="image/*" class="hidden" @change="onFileChange">
    </div>
</template>