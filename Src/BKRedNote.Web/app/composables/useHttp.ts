import type { UseFetchOptions } from 'nuxt/app'
import { consola } from 'consola'

// 提取公共逻辑：请求头处理
function createAuthHeaders(token: string | null | undefined) {
    const headers: Record<string, string> = {
        'X-Request-ID': crypto.randomUUID()
    }
    if (token) {
        headers['Authorization'] = `Bearer ${token}`
    }
    return headers
}

// 提取公共逻辑：错误处理
function handleAuthError(response: any) {
    if (response.status === 401) {
        // [关键增加日志]
        consola.error('🔴 [Auth Error] 发现 401 未授权错误！')
        consola.error('触发接口:', response.url)

        const token = useCookie('accessToken')
        token.value = null

        if (import.meta.client) {
            consola.info('正在强制重定向到登录页...')
            window.location.href = '/login'
        }
    }
}
/**
 * 场景 A: 页面加载时获取数据 (SSR 友好)
 * 用法: const { data } = await useHttp('/api/...')
 */
export const useHttp = <T>(url: string, options: UseFetchOptions<T> = {}) => {
    const config = useRuntimeConfig()
    const baseURL = config.public.apiBase as string
    const token = useCookie('accessToken')

    return useFetch(url, {
        baseURL,
        ...options,
        onRequest({ options }) {
            const authHeaders = createAuthHeaders(token.value)
            options.headers = { ...options.headers, ...authHeaders }
        },
        onResponseError({ response }) {
            handleAuthError(response)
        }
    })
}

/**
 * 场景 B: 用户交互时请求 (点击按钮、提交表单)
 * 用法: const data = await $api('/api/...')
 */
export const $api = <T>(url: string, options: any = {}) => {
    const config = useRuntimeConfig()
    const baseURL = config.public.apiBase as string
    const token = useCookie('accessToken')

    return $fetch<T>(url, {
        baseURL,
        ...options,
        onRequest({ options }) {
            const authHeaders = createAuthHeaders(token.value)
            options.headers = { ...options.headers, ...authHeaders }
        },
        onResponseError({ response }) {
            handleAuthError(response)
        }
    })
}