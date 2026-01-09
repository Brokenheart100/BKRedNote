<script setup lang="ts">
import { useUserStore } from '~/stores/user'

definePageMeta({
    layout: false // 登录页不需要通用布局
})

const userStore = useUserStore()
const router = useRouter()

// 表单数据
const form = reactive({
    mobile: '',
    password: ''
})

const isLoading = ref(false)
const errorMessage = ref('')

// 提交登录
const handleLogin = async () => {
    errorMessage.value = ''

    if (!form.mobile || !form.password) {
        errorMessage.value = '请输入手机号和密码'
        return
    }

    isLoading.value = true
    try {
        const success = await userStore.login(form)
        if (success) {
            // 登录成功，跳转回首页
            router.push('/')
        } else {
            errorMessage.value = '登录失败，请检查账号密码'
        }
    } catch (e) {
        errorMessage.value = '网络请求异常'
    } finally {
        isLoading.value = false
    }
}
</script>

<template>
    <div class="min-h-screen flex flex-col items-center justify-center bg-white p-6">

        <!-- Logo 区域 -->
        <div class="mb-10 text-center">
            <h1 class="text-4xl font-black text-red-500 tracking-tighter mb-2">
                小红书
            </h1>
            <p class="text-gray-400 text-sm font-medium tracking-widest uppercase">
                YOUR LIFE GUIDE
            </p>
        </div>

        <!-- 表单区域 -->
        <div class="w-full max-w-sm space-y-6">

            <!-- 手机号 -->
            <div class="relative">
                <input v-model="form.mobile" type="tel" placeholder="请输入手机号"
                    class="w-full px-5 py-4 bg-gray-50 rounded-full border border-gray-100 focus:outline-none focus:border-red-500 focus:bg-white transition-colors text-gray-800 placeholder-gray-400" />
            </div>

            <!-- 密码 -->
            <div class="relative">
                <input v-model="form.password" type="password" placeholder="请输入密码"
                    class="w-full px-5 py-4 bg-gray-50 rounded-full border border-gray-100 focus:outline-none focus:border-red-500 focus:bg-white transition-colors text-gray-800 placeholder-gray-400"
                    @keyup.enter="handleLogin" />
            </div>

            <!-- 错误提示 -->
            <div v-if="errorMessage" class="text-red-500 text-sm text-center font-medium animate-pulse">
                {{ errorMessage }}
            </div>

            <!-- 登录按钮 -->
            <button @click="handleLogin" :disabled="isLoading"
                class="w-full py-4 bg-red-500 hover:bg-red-600 active:scale-95 text-white font-bold rounded-full shadow-lg shadow-red-200 transition-all disabled:opacity-50 disabled:cursor-not-allowed">
                <span v-if="isLoading">登录中...</span>
                <span v-else>登 录</span>
            </button>

            <!-- 底部链接 -->
            <div class="flex justify-center items-center text-sm text-gray-500 space-x-4 mt-6">
                <NuxtLink to="/register" class="hover:text-red-500 transition-colors">
                    注册新账号
                </NuxtLink>
                <span class="text-gray-300">|</span>
                <span class="cursor-pointer hover:text-gray-800">忘记密码</span>
            </div>

        </div>
    </div>
</template>