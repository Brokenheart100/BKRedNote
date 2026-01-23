<script setup lang="ts">
import { z } from 'zod'
import type { FormSubmitEvent } from '#ui/types'
import { useUserStore } from '~/stores/user'
import { useRouter } from 'nuxt/app'
import { useToast } from '@nuxt/ui/runtime/composables/useToast.js'
import { reactive, ref } from 'vue'

// 1. 页面元数据
definePageMeta({ layout: false })

const userStore = useUserStore()
const router = useRouter()
const toast = useToast()

// 2. 定义表单校验 Schema (企业级标准：Schema 驱动验证)
const schema = z.object({
    mobile: z.string().regex(/^1[3-9]\d{9}$/, '请输入正确的11位手机号'),
    password: z.string().min(6, '密码至少需要6位')
})

type Schema = z.output<typeof schema>

// 3. 表单状态
const state = reactive({
    mobile: '',
    password: ''
})
const isLoading = ref(false)

// 4. 提交处理
const onSubmit = async (event: FormSubmitEvent<Schema>) => {
    isLoading.value = true

    try {
        const success = await userStore.login(event.data)

        if (success) {
            toast.add({
                title: '登录成功',
                description: '欢迎回到 RedNote 社区',
                color: 'success',
                icon: 'i-heroicons-check-circle'
            })
            router.push('/')
        } else {
            toast.add({
                title: '登录失败',
                description: '账号或密码不正确',
                color: 'error',
                icon: 'i-heroicons-x-circle'
            })
        }
        // eslint-disable-next-line @typescript-eslint/no-unused-vars
    } catch (error) {
        toast.add({
            title: '系统异常',
            description: '网络连接超时，请稍后再试',
            color: 'error'
        })
    } finally {
        isLoading.value = false
    }
}
</script>

<template>
    <div class="min-h-screen flex flex-col items-center justify-center bg-gray-50 dark:bg-zinc-950 p-6">

        <!-- 装饰背景 (提升企业级质感) -->
        <div
            class="absolute inset-0 bg-[radial-gradient(#e5e7eb_1px,transparent_1px)] bg-size-[16px_16px] mask-[radial-gradient(ellipse_50%_50%_at_50%_50%,#000_70%,transparent_100%)]" />

        <UCard class="w-full max-w-sm relative z-10 rounded-2xl" :ui="{ body: 'p-8' }">
            <!-- Logo 区域 -->
            <div class="mb-10 text-center">
                <h1 class="text-4xl font-black text-primary-500 tracking-tighter mb-2 italic">RedNote</h1>
                <p class="text-zinc-400 text-[10px] font-bold tracking-[0.4em] uppercase">Enterprise Edition</p>
            </div>

            <!-- 使用 UForm 组件 -->
            <UForm :schema="schema" :state="state" class="space-y-6" @submit="onSubmit">

                <!-- 手机号输入 -->
                <UFormField label="手机号" name="mobile">
                    <UInput v-model="state.mobile" icon="i-heroicons-device-phone-mobile" placeholder="请输入11位手机号"
                        size="xl" color="neutral" />
                </UFormField>

                <!-- 密码输入 -->
                <UFormField label="密码" name="password">
                    <UInput v-model="state.password" type="password" icon="i-heroicons-lock-closed"
                        placeholder="请输入登录密码" size="xl" color="neutral" />
                </UFormField>

                <!-- 登录按钮 -->
                <UButton type="submit" block size="xl" :loading="isLoading"
                    class="font-black mt-4 shadow-lg shadow-primary-500/20">
                    登 录
                </UButton>

                <!-- 辅助链接 -->
                <div class="flex justify-between items-center text-xs mt-6">
                    <NuxtLink to="/register" class="text-zinc-500 hover:text-primary-500 transition-colors font-medium">
                        注册新账号
                    </NuxtLink>
                    <span
                        class="text-zinc-400 cursor-pointer hover:text-zinc-800 dark:hover:text-white transition-colors">
                        忘记密码？
                    </span>
                </div>
            </UForm>
        </UCard>

        <!-- 底部版权 -->
        <p class="mt-8 text-zinc-400 text-[10px] uppercase tracking-widest relative z-10">
            &copy; 2026 BKRedNote Infrastructure
        </p>
    </div>
</template>

<style scoped>
/* 增加一个轻微的入场动画 */
.UCard {
    animation: slideUp 0.6s cubic-bezier(0.16, 1, 0.3, 1);
}

@keyframes slideUp {
    from {
        opacity: 0;
        transform: translateY(20px);
    }

    to {
        opacity: 1;
        transform: translateY(0);
    }
}
</style>