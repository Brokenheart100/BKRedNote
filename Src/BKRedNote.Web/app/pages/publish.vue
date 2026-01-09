<script setup lang="ts">
import { useOssUpload } from '~/composables/useOssUpload'
import { $api } from '~/composables/useHttp'
import { consola } from 'consola'

// 强制登录检查
definePageMeta({ middleware: 'auth' }) // 如果你还没写中间件，先注释这行，手动跳转

const router = useRouter()
const { uploadFile } = useOssUpload()

// 表单状态
const form = reactive({
    title: '',
    content: '',
    images: [] as string[] // 存储上传成功后的 URL
})

// UI 状态
const fileInput = ref<HTMLInputElement | null>(null)
const previewImage = ref<string | null>(null) // 本地预览图
const selectedFile = ref<File | null>(null)   // 选中的原始文件
const isUploading = ref(false)

// 1. 选择图片
const handleFileSelect = (event: Event) => {
    const input = event.target as HTMLInputElement
    if (input.files && input.files[0]) {
        const file = input.files[0]

        // 简单校验
        if (!file.type.startsWith('image/')) {
            alert('请选择图片文件')
            return
        }
        if (file.size > 10 * 1024 * 1024) { // 10MB
            alert('图片大小不能超过 10MB')
            return
        }

        selectedFile.value = file
        // 生成本地预览地址 (不占用网络)
        previewImage.value = URL.createObjectURL(file)
    }
}

// 2. 提交发布
const handleSubmit = async () => {
    if (!selectedFile.value) return alert('请上传一张图片')
    if (!form.title) return alert('请输入标题')

    isUploading.value = true

    try {
        // --- 步骤 A: 上传图片到 OSS ---
        // 实际项目中这里应该是 Promise.all 上传多张图
        const ossUrl = await uploadFile(selectedFile.value)
        form.images = [ossUrl] // 目前先只支持单图

        // --- 步骤 B: 提交笔记数据到后端 ---
        const res = await $api<any>('/api/note', {
            method: 'POST',
            body: {
                title: form.title,
                content: form.content,
                coverImage: form.images[0],
                images: form.images
            }
        })

        if (res.isSuccess) {
            consola.success('笔记发布成功！ID:', res.data)
            // 跳转回首页，并在 URL 带个参数让首页刷新
            router.push('/?refresh=true')
        } else {
            alert('发布失败: ' + res.message)
        }

    } catch (e) {
        consola.error(e)
        alert('发布遇到错误，请重试')
    } finally {
        isUploading.value = false
    }
}
</script>

<template>
    <div class="min-h-screen bg-gray-50 py-8 px-4">
        <div class="max-w-5xl mx-auto bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">

            <div class="flex flex-col md:flex-row min-h-[600px]">

                <!-- 左侧：图片上传区 -->
                <div
                    class="md:w-1/2 bg-gray-50 p-8 flex items-center justify-center border-b md:border-b-0 md:border-r border-gray-100">

                    <!-- 未选择时显示上传按钮 -->
                    <div v-if="!previewImage" @click="fileInput?.click()"
                        class="w-full h-full min-h-[300px] border-2 border-dashed border-gray-300 rounded-xl flex flex-col items-center justify-center cursor-pointer hover:border-red-400 hover:bg-red-50 transition-all group">
                        <div class="i-heroicons-photo w-12 h-12 text-gray-300 group-hover:text-red-400 mb-2"></div>
                        <p class="text-gray-400 group-hover:text-red-500 font-medium">点击上传封面图</p>
                        <p class="text-xs text-gray-300 mt-2">支持 JPG, PNG, WEBP</p>
                    </div>

                    <!-- 已选择时显示预览 -->
                    <div v-else class="relative w-full h-full flex items-center justify-center group">
                        <img :src="previewImage" class="max-h-[500px] w-auto object-contain rounded-lg shadow-sm" />

                        <!-- 重新上传蒙层 -->
                        <div class="absolute inset-0 bg-black/40 hidden group-hover:flex items-center justify-center rounded-lg cursor-pointer"
                            @click="fileInput?.click()">
                            <span class="text-white font-bold border border-white px-4 py-2 rounded-full">更换图片</span>
                        </div>
                    </div>

                    <!-- 隐藏的文件输入框 -->
                    <input ref="fileInput" type="file" accept="image/*" class="hidden" @change="handleFileSelect" />
                </div>

                <!-- 右侧：文本编辑区 -->
                <div class="md:w-1/2 p-8 flex flex-col">
                    <h2 class="text-xl font-bold text-gray-800 mb-6">发布新笔记</h2>

                    <div class="space-y-6 flex-1">
                        <!-- 标题输入 -->
                        <div>
                            <input v-model="form.title" type="text" placeholder="填写标题会有更多赞哦～"
                                class="w-full text-lg font-bold border-b border-gray-200 py-3 focus:outline-none focus:border-red-500 placeholder-gray-400 transition-colors"
                                maxlength="20" />
                            <div class="text-right text-xs text-gray-400 mt-1">{{ form.title.length }}/20</div>
                        </div>

                        <!-- 正文输入 -->
                        <div class="flex-1 h-full">
                            <textarea v-model="form.content" placeholder="添加正文"
                                class="w-full h-64 resize-none text-base text-gray-600 border-none focus:ring-0 p-0 placeholder-gray-400"></textarea>
                        </div>
                    </div>

                    <!-- 提交按钮 -->
                    <div class="mt-8 flex gap-4">
                        <button @click="handleSubmit" :disabled="isUploading"
                            class="flex-1 bg-red-500 text-white font-bold py-3 rounded-full hover:bg-red-600 active:scale-95 transition-all disabled:opacity-50 disabled:cursor-not-allowed flex items-center justify-center">
                            <span v-if="isUploading" class="animate-spin mr-2">⟳</span>
                            {{ isUploading ? '发布中...' : '发布笔记' }}
                        </button>
                        <button
                            class="px-6 py-3 border border-gray-200 rounded-full text-gray-600 hover:bg-gray-50 font-medium">
                            存草稿
                        </button>
                    </div>

                </div>
            </div>
        </div>
    </div>
</template>