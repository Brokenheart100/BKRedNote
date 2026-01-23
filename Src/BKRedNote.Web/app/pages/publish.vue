<script setup lang="ts">
import { useToast } from '@nuxt/ui/runtime/composables/useToast.js'
import { consola } from 'consola'
import { useRouter } from 'nuxt/app'
import { reactive, ref } from 'vue'
import { $api } from '~/composables/useHttp'
import { useOssUpload } from '~/composables/useOssUpload'

// 1. 路由与中间件
definePageMeta({ middleware: 'auth' })

const router = useRouter()
const toast = useToast()
const { uploadFile } = useOssUpload()

// 2. 表单状态
const form = reactive({
    title: '',
    content: '',
    images: [] as string[]
})

// 3. UI 状态
const fileInput = ref<HTMLInputElement | null>(null)
const previewImage = ref<string | null>(null)
const selectedFile = ref<File | null>(null)
const isUploading = ref(false)

// 4. 选择图片逻辑
const handleFileSelect = (event: Event) => {
    const input = event.target as HTMLInputElement
    if (input.files && input.files[0]) {
        const file = input.files[0]

        // [修复] orange -> warning
        if (!file.type.startsWith('image/')) {
            toast.add({ title: '格式错误', description: '请选择图片文件', color: 'warning', icon: 'i-heroicons-exclamation-circle' })
            return
        }
        if (file.size > 10 * 1024 * 1024) {
            toast.add({ title: '文件过大', description: '图片不能超过 10MB', color: 'warning' })
            return
        }

        selectedFile.value = file
        previewImage.value = URL.createObjectURL(file)
    }
}

// 5. 提交发布
const handleSubmit = async () => {
    if (!selectedFile.value) {
        toast.add({ title: '请上传图片', color: 'warning', icon: 'i-heroicons-photo' })
        return
    }
    if (!form.title.trim()) {
        toast.add({ title: '标题不能为空', color: 'warning' })
        return
    }

    isUploading.value = true

    try {
        const ossUrl = await uploadFile(selectedFile.value)
        form.images = [ossUrl]

        const res = await $api<{ isSuccess: boolean; data?: Record<string, unknown>; message?: string }>('/api/note', {
            method: 'POST',
            body: {
                title: form.title,
                content: form.content,
                coverImage: form.images[0],
                images: form.images
            }
        })

        if (res.isSuccess) {
            consola.success('[Publish] 成功:', res.data)
            // [修复] green -> success
            toast.add({
                title: '发布成功',
                color: 'success',
                icon: 'i-heroicons-check-circle'
            })
            router.push('/')
        } else {
            throw new Error(res.message)
        }

    } catch (e) { // 不要写 : any
        // 如果是 unknown，需要先进行类型收窄
        const message = e instanceof Error ? e.message : '未知错误';

        consola.error('[Publish] 失败:', e);
        toast.add({
            title: '发布失败',
            description: message, // 使用处理后的 message
            color: 'error',
            icon: 'i-heroicons-x-circle'
        });
    } finally {
        isUploading.value = false
    }
}
</script>

<template>
    <div class="min-h-screen bg-gray-50 py-8 px-4">
        <!-- [修复] UCard 的 ui 配置：body 直接写 class 字符串 -->
        <UCard class="max-w-5xl mx-auto shadow-xl" :ui="{ body: 'p-0 sm:p-0' }">
            <div class="flex flex-col md:flex-row min-h-150">

                <!-- 左侧 -->
                <div
                    class="md:w-1/2 bg-gray-100/50 p-8 flex items-center justify-center border-b md:border-b-0 md:border-r border-gray-100">
                    <div v-if="!previewImage"
                        class="w-full aspect-3/4 border-2 border-dashed border-gray-300 rounded-2xl flex flex-col items-center justify-center cursor-pointer hover:border-primary-500 hover:bg-primary-50/30 transition-all group"
                        @click="fileInput?.click()">
                        <UIcon name="i-heroicons-photo"
                            class="w-16 h-16 text-gray-300 group-hover:text-primary-500 mb-4" />
                        <p class="text-gray-500 group-hover:text-primary-600 font-bold">点击上传封面图</p>
                    </div>

                    <div v-else class="relative w-full group overflow-hidden rounded-2xl shadow-lg">
                        <img :src="previewImage" class="w-full h-auto max-h-150 object-cover">
                        <div
                            class="absolute inset-0 bg-black/40 opacity-0 group-hover:opacity-100 transition-opacity flex items-center justify-center">
                            <!-- [修复] white -> neutral -->
                            <UButton color="neutral" variant="ghost" icon="i-heroicons-arrow-path" label="更换图片"
                                @click="fileInput?.click()" />
                        </div>
                    </div>
                    <input ref="fileInput" type="file" accept="image/*" class="hidden" @change="handleFileSelect">
                </div>

                <!-- 右侧 -->
                <div class="md:w-1/2 p-10 flex flex-col">
                    <div class="flex items-center gap-2 mb-8">
                        <div class="w-2 h-6 bg-primary-500 rounded-full" />
                        <h2 class="text-2xl font-black text-gray-900">发布笔记</h2>
                    </div>

                    <div class="space-y-8 flex-1">
                        <UInput v-model="form.title" placeholder="填写标题" variant="none" size="xl"
                            :ui="{ base: 'text-xl font-bold px-0 border-b border-gray-100 focus:border-primary-500' }" />
                        <UTextarea v-model="form.content" placeholder="添加正文..." variant="none" autoresize :rows="12"
                            :ui="{ base: 'px-0 text-base text-gray-700' }" />
                    </div>

                    <div class="mt-10 flex items-center gap-4">
                        <UButton size="xl" block :loading="isUploading" class="flex-1" label="发布笔记"
                            @click="handleSubmit" />
                        <!-- [修复] gray -> neutral -->
                        <UButton size="xl" variant="soft" color="neutral" class="px-8" label="存草稿" />
                    </div>
                </div>
            </div>
        </UCard>
    </div>
</template>