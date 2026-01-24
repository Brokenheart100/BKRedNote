/* eslint-disable @typescript-eslint/no-explicit-any */
import { useCookie, useFetch, useRuntimeConfig, type UseFetchOptions } from 'nuxt/app'
import { consola } from 'consola'
import type { FetchOptions, FetchContext, FetchResponse } from 'ofetch' // [修复] 引入 FetchContext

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
function handleAuthError(response: unknown) {
    // 类型守卫：判断对象是否包含 status 或 url 属性
    function isErrorLike(obj: unknown): obj is { status?: number; url?: string } {
        return Boolean(obj && typeof obj === 'object' && ('status' in obj || 'url' in obj))
    }

    if (isErrorLike(response) && response.status === 401) {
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
/**
 * 场景 A: 页面加载时获取数据 (SSR 友好)
 */
export const useHttp = <T>(url: string, options: UseFetchOptions<T> = {}) => {
    const config = useRuntimeConfig()
    const baseURL = config.public.apiBase as string
    const token = useCookie('accessToken')

    // 使用 FetchContext 替代 any
    return useFetch(url, {
        baseURL,
        ...options,
        onRequest(context: FetchContext) {
            const { options } = context
            const authHeaders = createAuthHeaders(token.value)
            options.headers = { ...options.headers, ...authHeaders }
        },
        onResponseError(context: FetchContext & { response: FetchResponse<any> }) {
            const { response } = context
            handleAuthError(response)
        }
    } as any)
}
/**
 * 场景 B: 用户交互时请求 (点击按钮、提交表单)
 * 用法: const data = await $api('/api/...')
 */
export const $api = <T>(url: string, options: FetchOptions = {}) => {
    const config = useRuntimeConfig()
    const baseURL = config.public.apiBase as string
    const token = useCookie('accessToken')

    const mergedOptions: FetchOptions = {
        baseURL,
        ...options,
        onRequest({ options }: FetchContext) {
            const authHeaders = createAuthHeaders(token.value)
            options.headers = { ...options.headers, ...authHeaders }
        },
        onResponseError({ response }: FetchContext) {
            handleAuthError(response)
        }
    }

    // ▼▼▼ [关键修复] 添加 ESLint 忽略注释，并断言为 any ▼▼▼
    // 原因：ofetch 的 method 类型是 string，而 nuxt $fetch 要求字面量类型，两者 TS 定义不兼容但运行时兼容。
    return $fetch<T>(url, mergedOptions as any)
}