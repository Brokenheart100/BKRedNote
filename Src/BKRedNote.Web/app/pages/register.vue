<script setup lang="ts">
import { z } from 'zod'
import type { FormSubmitEvent } from '#ui/types'

definePageMeta({ layout: false })

const userStore = useUserStore()
const router = useRouter()
const toast = useToast()

// 1. 定义注册校验规则 (包含二次密码确认)
const schema = z.object({
    mobile: z.string().regex(/^1[3-9]\d{9}$/, '请输入正确的11位手机号'),
    password: z.string().min(6, '密码至少需要6位'),
    confirmPassword: z.string()
}).refine((data) => data.password === data.confirmPassword, {
    message: "两次输入的密码不一致",
    path: ["confirmPassword"] // 错误提示挂在确认密码字段上
})

type Schema = z.output<typeof schema>

const state = reactive({
    mobile: '',
    password: '',
    confirmPassword: ''
})

const isLoading = ref(false)

const onSubmit = async (event: FormSubmitEvent<Schema>) => {
    isLoading.value = true
    try {
        // 映射 DTO：后端注册只需要手机号和密码
        const success = await userStore.register({
            mobile: event.data.mobile,
            password: event.data.password
        })

        if (success) {
            toast.add({
                title: '注册成功',
                description: '账号已创建，请前往登录',
                color: 'success',
                icon: 'i-heroicons-check-circle'
            })
            router.push('/login')
        } else {
            toast.add({
                title: '注册失败',
                description: '该手机号可能已被占用',
                color: 'error'
            })
        }
    } catch (error: unknown) {
        toast.add({
            title: '注册异常',
            description: error instanceof Error ? error.message : '系统繁忙',
            color: 'error'
        })
    } finally {
        isLoading.value = false
    }
}
</script>

<template>
    <div
        class="min-h-screen flex flex-col items-center justify-center bg-gray-50 dark:bg-zinc-950 p-6 relative overflow-hidden">
        <!-- 装饰背景 -->
        <div
            class="absolute inset-0 bg-[radial-gradient(#e5e7eb_1px,transparent_1px)] bg-size-[16px_16px] mask-[radial-gradient(ellipse_50%_50%_at_50%_50%,#000_70%,transparent_100%)]" />

        <UCard class="w-full max-w-sm relative z-10 shadow-2xl" :ui="{ body: 'p-8', root: 'rounded-2xl' }">
            <div class="mb-8">
                <h2 class="text-2xl font-black text-gray-900 dark:text-white">创建新账号</h2>
                <p class="text-zinc-400 text-sm mt-1">加入 RedNote 社区，分享美好生活</p>
            </div>

            <UForm :schema="schema" :state="state" class="space-y-5" @submit="onSubmit">
                <UFormField label="手机号" name="mobile">
                    <UInput v-model="state.mobile" icon="i-heroicons-device-phone-mobile" placeholder="请输入11位手机号"
                        size="xl" color="neutral" />
                </UFormField>

                <UFormField label="设置密码" name="password">
                    <UInput v-model="state.password" type="password" icon="i-heroicons-lock-closed"
                        placeholder="建议6位以上数字字母组合" size="xl" color="neutral" />
                </UFormField>

                <UFormField label="确认密码" name="confirmPassword">
                    <UInput v-model="state.confirmPassword" type="password" icon="i-heroicons-shield-check"
                        placeholder="请再次输入密码" size="xl" color="neutral" />
                </UFormField>

                <div class="pt-2">
                    <UButton type="submit" block size="xl" :loading="isLoading"
                        class="font-black shadow-lg shadow-primary-500/20">
                        立 即 注 册
                    </UButton>
                </div>

                <div class="text-center mt-6">
                    <p class="text-xs text-zinc-400">
                        点击注册即代表同意
                        <span class="text-primary-500 cursor-pointer hover:underline">用户协议</span>
                        与
                        <span class="text-primary-500 cursor-pointer hover:underline">隐私政策</span>
                    </p>
                    <div class="mt-4">
                        <NuxtLink to="/login"
                            class="text-sm font-bold text-zinc-600 hover:text-primary-500 transition-colors">
                            已有账号？去登录
                        </NuxtLink>
                    </div>
                </div>
            </UForm>
        </UCard>
    </div>
</template>