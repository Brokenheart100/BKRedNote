<script setup lang="ts">
import { z } from 'zod'
import type { FormSubmitEvent } from '#ui/types'
import { consola } from 'consola'
import type { ApiResult } from '~/types/auth'
import UGCImageUploader from '~/components/common/UGCImageUploader.vue'

definePageMeta({ middleware: 'auth' })

const router = useRouter()
const toast = useToast()
const { uploadFile } = useOssUpload()

// 1. 企业级 Schema 定义
const schema = z.object({
    title: z.string().min(2, '标题太短').max(30),
    content: z.string().min(5, '再多写点内容吧'),
    tags: z.array(z.string()).min(1, '请至少添加一个话题').max(5, '话题太多啦'),
    coverImage: z.string().min(1, '请上传至少一张图片')
})

type Schema = z.output<typeof schema>

const state = reactive({
    title: '',
    content: '',
    tags: [] as string[],
    coverImage: '' // 这里存首图路径
})

// 选中的原始文件流
const selectedFiles = ref<File[]>([])
const handleFilesChange = (files: File[]) => {
    selectedFiles.value = files
    state.coverImage = files.length > 0 ? 'validating' : '' // 触发验证
}

const isUploading = ref(false)

// 2. 提交逻辑
const onSubmit = async (event: FormSubmitEvent<Schema>) => {
    isUploading.value = true
    try {
        // A. 批量上传图片 (并发)
        consola.info('[Publish] 正在上传图片数组...')
        const uploadTasks = selectedFiles.value.map(file => uploadFile(file))
        const uploadedUrls = await Promise.all(uploadTasks)

        // B. 提交业务数据
        const res = await $api<ApiResult<number>>('/api/note', {
            method: 'POST',
            body: {
                ...event.data,
                coverImage: uploadedUrls[0], // 第一张作为封面
                imageUrls: uploadedUrls,      // 全部图集
                tags: state.tags             // 话题标签
            }
        })

        if (res.isSuccess) {
            toast.add({ title: '发布成功', color: 'success' })
            router.push('/')
        }
    } catch (e: unknown) {
        // 类型收窄处理
        const msg = e instanceof Error ? e.message : '发布失败'
        toast.add({ title: '发布失败', description: msg, color: 'error' })
    } finally {
        isUploading.value = false
    }
}


</script>

<template>
    <UContainer class="py-10">
        <UForm :schema="schema" :state="state" class="max-w-4xl mx-auto flex flex-col md:flex-row gap-10"
            @submit="onSubmit">

            <!-- 左侧：多图上传器 -->
            <div class="md:w-5/12">
                <UFormField name="coverImage" label="添加图片">
                    <UGCImageUploader :max="9" @change="handleFilesChange" />
                </UFormField>
            </div>

            <!-- 右侧：表单内容 -->
            <div class="md:w-7/12 space-y-6">
                <UFormField name="title" label="标题">
                    <UInput v-model="state.title" placeholder="填写标题会有更多推荐哦" variant="none" size="xl"
                        class="border-b font-bold" />
                </UFormField>

                <UFormField name="content" label="正文">
                    <UTextarea v-model="state.content" placeholder="分享此刻..." :rows="10" variant="none" autoresize />
                </UFormField>

                <!-- 话题标签：使用 UInputMenu (支持创建新标签) -->
                <!-- <UFormField name="tags" label="添加话题">
                    <UInputMenu v-model="state.tags" :items="items" multiple creatable by="label"
                        placeholder="输入并回车添加话题" icon="i-heroicons-hashtag">
                        <template #item="{ item }">
                            <span class="text-primary-500 font-bold">
                                {{ item.create ? `添加新话题: #${item.label}` : `# ${item.label}` }}
                            </span>
                        </template>


</UInputMenu>
</UFormField> -->

                <div class="pt-6">
                    <UButton type="submit" block size="xl" :loading="isUploading" label="发布笔记" />
                </div>
            </div>
        </UForm>
    </UContainer>
</template>