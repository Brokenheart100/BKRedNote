import { defineNuxtRouteMiddleware, navigateTo } from 'nuxt/app'
import { useUserStore } from '~/stores/user'

export default defineNuxtRouteMiddleware((to, from) => {
    const userStore = useUserStore()

    if (import.meta.server) {
        console.log('[Middleware-SSR] Token:', userStore.token)
    } else {
        console.log('[Middleware-Client] Token:', userStore.token)
    }

    if (!userStore.isLoggedIn) {
        console.log('未登录，拦截跳转 -> /login')
        return navigateTo('/login')
    }
})