// 统一响应结构 (对应后端 Result<T>)
export interface ApiResult<T> {
    isSuccess: boolean
    message: string
    code: number
    data: T
}

// 登录请求 DTO
export interface LoginRequest {
    mobile: string
    password: string // 实际生产中可能传输加密后的哈希，这里演示传明文
}

// 注册请求 DTO
export interface RegisterRequest {
    mobile: string
    password: string
}

// 登录响应 DTO (对应后端 AuthResponse)
export interface AuthResponse {
    accessToken: string
    refreshToken: string
    expiresIn: number
}

// 用户信息模型
export interface UserProfile {
    id: string
    nickname: string
    avatar: string
    mobile: string
}
