<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useUserStore } from '~/stores/user'

definePageMeta({ layout: false })

const userStore = useUserStore()
const router = useRouter()

const form = reactive({
    mobile: '',
    password: ''
})
const isLoading = ref(false)

const handleRegister = async () => {
    isLoading.value = true
    const success = await userStore.register(form)
    isLoading.value = false

    if (success) {
        alert('注册成功！请登录') // 简单处理，实际可使用 Toast
        router.push('/login')
    } else {
        alert('注册失败')
    }
}
</script>

<template>
    <div class="min-h-screen flex flex-col items-center justify-center bg-white p-6">
        <div class="w-full max-w-sm">
            <h2 class="text-2xl font-bold text-gray-800 mb-8 ml-2">注册账号</h2>

            <div class="space-y-4">
                <input v-model="form.mobile" type="tel" placeholder="手机号"
                    class="w-full px-5 py-4 bg-gray-50 rounded-full border border-gray-100 focus:outline-none focus:border-red-500">
                <input v-model="form.password" type="password" placeholder="设置密码"
                    class="w-full px-5 py-4 bg-gray-50 rounded-full border border-gray-100 focus:outline-none focus:border-red-500">

                <button :disabled="isLoading"
                    class="w-full py-4 mt-6 bg-red-500 text-white font-bold rounded-full shadow-lg active:scale-95 transition-all"
                    @click="handleRegister">
                    {{ isLoading ? '提交中...' : '立即注册' }}
                </button>

                <div class="text-center mt-4">
                    <NuxtLink to="/login" class="text-sm text-gray-500 hover:text-red-500">
                        已有账号？去登录
                    </NuxtLink>
                </div>
            </div>
        </div>
    </div>
</template>