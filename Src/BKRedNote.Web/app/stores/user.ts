import { defineStore } from 'pinia'
import { consola } from 'consola'
import type { LoginRequest, RegisterRequest, UserProfile, ApiResult, AuthResponse } from '~/types/auth'
import { $api } from '~/composables/useHttp'

export const useUserStore = defineStore('user', () => {
    // ==========================================
    // State
    // ==========================================

    const cookieOptions = {
        maxAge: 60 * 60 * 24 * 7,
        sameSite: 'lax' as const,
        path: '/',
        watch: true
    }

    const token = useCookie<string | null>('accessToken', cookieOptions)
    const refreshToken = useCookie<string | null>('refreshToken', cookieOptions)
    const userInfo = useState<UserProfile | null>('user-profile', () => null)

    // ==========================================
    // Getters
    // ==========================================
    const isLoggedIn = computed(() => !!token.value)

    // ==========================================
    // Actions
    // ==========================================

    async function login(form: LoginRequest): Promise<boolean> {
        try {
            consola.info('[Auth] 开始登录...', form.mobile)

            const result = await $api<ApiResult<AuthResponse>>('/api/auth/login', {
                method: 'POST',
                body: form
            })

            if (!result.isSuccess) {
                consola.error('[Auth] 登录失败:', result.message)
                return false
            }

            const authData = result.data

            // ▼▼▼ [关键修复] 打印后端原始数据，用于调试 ▼▼▼
            console.log('🔍 [Debug] 后端返回的 Token 数据:', authData)

            // ▼▼▼ [关键修复] 兼容大小写 (防止后端返回 AccessToken 导致取不到值) ▼▼▼
            // @ts-ignore
            const accessTokenVal = authData.accessToken || authData.AccessToken
            // @ts-ignore
            const refreshTokenVal = authData.refreshToken || authData.RefreshToken

            if (!accessTokenVal) {
                consola.error('🔴 致命错误: 无法获取 AccessToken，请检查后端返回字段名!')
                return false
            }

            // 1. 写入 Cookie
            token.value = accessTokenVal
            refreshToken.value = refreshTokenVal

            // 2. 设置用户信息
            userInfo.value = {
                id: '0',
                nickname: `用户${form.mobile.slice(-4)}`,
                avatar: `https://api.dicebear.com/7.x/avataaars/svg?seed=${form.mobile}`,
                mobile: form.mobile
            }

            // 3. 等待响应式更新和 Cookie 写入
            await nextTick()

            // 4. 双重确认
            if (!token.value) {
                consola.error('🔴 Cookie 写入失败，请检查浏览器设置')
                return false
            }

            consola.success('[Auth] 登录成功')
            return true

        } catch (e) {
            consola.error('[Auth] 登录异常:', e)
            return false
        }
    }

    async function register(form: RegisterRequest): Promise<boolean> {
        try {
            const result = await $api<ApiResult<number>>('/api/auth/register', {
                method: 'POST',
                body: form
            })
            if (result.isSuccess) {
                consola.success('[Auth] 注册成功')
                return true
            }
            return false
        } catch (e) {
            consola.error('[Auth] 注册异常:', e)
            return false
        }
    }

    function logout() {
        token.value = null
        refreshToken.value = null
        userInfo.value = null
        if (import.meta.client) {
            window.location.href = '/login'
        }
    }

    return {
        token,
        userInfo,
        isLoggedIn,
        login,
        register,
        logout
    }
})