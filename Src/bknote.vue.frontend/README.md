
这是构建企业级小红书竞品前端（**Xhs.Web**）的详细实现步骤。我们将使用 **Nuxt 3** 并将其完全集成到 **.NET Aspire** 编排中。

---

### 第一阶段：项目初始化与依赖安装

#### 1. 创建 Nuxt 项目

在解决方案的 `src` 目录下初始化 Nuxt 项目。

```bash
cd src
npx nuxi@latest init Xhs.Web
# 选择包管理器: npm 或 pnpm (推荐 pnpm)
# Initialize git: No (因为外层已经是 git 仓库)
```

#### 2. 安装企业级依赖

进入 `src/Xhs.Web` 目录，安装核心库：

* **UI 与 样式**: TailwindCSS (原子样式), Naive UI (组件库), xicons (图标).
* **状态与工具**: Pinia (状态管理), VueUse (常用 Hooks).

```bash
cd Xhs.Web

# 1. 安装 TailwindCSS 模块
npm install -D @nuxtjs/tailwindcss

# 2. 安装 Pinia 模块
npm install @pinia/nuxt

# 3. 安装 Naive UI 及 Nuxt 模块 (用于自动按需引入)
npm install naive-ui @bg-dev/nuxt-naiveui

# 4. 安装工具库
npm install @vueuse/core @vueuse/nuxt
```

---

### 第二阶段：配置 Nuxt 与 Aspire 握手

这是最关键的一步。我们需要配置 Nuxt 以便它能读取 Aspire 注入的环境变量（后端网关地址）。

#### 1. 修改 `nuxt.config.ts`

编辑 `src/Xhs.Web/nuxt.config.ts`：

```typescript
// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  devtools: { enabled: true },
  
  // 注册模块
  modules: [
    '@nuxtjs/tailwindcss',
    '@pinia/nuxt',
    '@bg-dev/nuxt-naiveui',
    '@vueuse/nuxt'
  ],

  // 运行时配置 (连接 Aspire 的关键)
  runtimeConfig: {
    // 私有键 (仅服务端可用)
    // ...
  
    // 公开键 (客户端/服务端均可用)
    public: {
      // 这里的变量名要在 Aspire 中注入
      apiBase: process.env.services__gateway__https__0 || 'https://localhost:7200'
    }
  },

  // 样式配置
  tailwindcss: {
    cssPath: '~/assets/css/main.css',
  },

  // SSR 配置 (小红书类应用必须开启)
  ssr: true
})
```

#### 2. 创建基础样式

创建 `src/Xhs.Web/assets/css/main.css`：

```css
@tailwind base;
@tailwind components;
@tailwind utilities;

/* 全局样式微调 */
body {
  @apply bg-gray-50 text-gray-900;
}
```

---

### 第三阶段：网络层封装 (企业级 Axios 替代方案)

直接使用 Nuxt 的 `useFetch`，但需要封装拦截器来处理 Token 注入和 401 跳转。

创建 `src/Xhs.Web/composables/useHttp.ts`：

```typescript
import type { UseFetchOptions } from '#app'

export const useHttp = <T>(url: string, options: UseFetchOptions<T> = {}) => {
  const config = useRuntimeConfig()
  const token = useCookie('accessToken') // 自动处理 SSR/Client 端的 Cookie

  const defaults: UseFetchOptions<T> = {
    baseURL: config.public.apiBase,
    // 请求拦截
    onRequest({ options }) {
      if (token.value) {
        options.headers.set('Authorization', `Bearer ${token.value}`)
      }
      // 传递用户 ID (如果已有) 用于服务端日志追踪
      // options.headers.set('X-Request-ID', crypto.randomUUID()) 
    },
    // 响应拦截
    onResponseError({ response }) {
      if (response.status === 401) {
        // Token 过期，清空并跳转登录
        token.value = null
        // 如果是在客户端，跳转登录
        if (process.client) {
          window.location.href = '/login'
        }
      }
    }
  }

  // 合并配置
  return useFetch(url, Object.assign(defaults, options))
}
```

---

### 第四阶段：状态管理与认证逻辑

#### 1. 定义 User Store

创建 `src/Xhs.Web/stores/user.ts`：

```typescript
import { defineStore } from 'pinia'

interface UserProfile {
  id: string
  nickname: string
  avatar: string
}

export const useUserStore = defineStore('user', () => {
  // 状态
  const token = useCookie('accessToken', { maxAge: 86400 }) // 1天
  const user = useState<UserProfile | null>('user', () => null)

  // 登录 Action
  const login = async (mobile: string, code: string) => {
    // 调用我们在后端写的 Identity Service 接口 (通过网关转发)
    const { data, error } = await useHttp<any>('/api/auth/login', {
      method: 'POST',
      body: { mobile, password: code } // 暂时复用密码字段
    })

    if (error.value) throw error.value

    if (data.value?.isSuccess) {
      token.value = data.value.data.accessToken
      // 实际项目中应再调一次 /api/auth/me 获取用户信息
      user.value = { id: '1', nickname: '测试用户', avatar: '' } 
      return true
    }
    return false
  }

  const logout = () => {
    token.value = null
    user.value = null
  }

  return { token, user, login, logout }
})
```

---

### 第五阶段：核心页面实现 (瀑布流首页)

#### 1. 封装瀑布流组件

创建 `src/Xhs.Web/components/FeedMasonry.vue`：
*算法核心：贪心算法，将新元素总是追加到当前高度最小的那一列。*

```vue
<script setup lang="ts">
interface FeedItem {
  id: string
  title: string
  coverUrl: string
  authorName: string
  isLiked: boolean
}

const props = defineProps<{ items: FeedItem[] }>()

// 假设两列布局 (移动端风格)
const col1 = ref<FeedItem[]>([])
const col2 = ref<FeedItem[]>([])

// 监听数据变化进行分配
watch(() => props.items, (newVal) => {
  // 简单模拟：奇偶分配。
  // 生产环境应根据图片高度计算：currentHeight_Left vs currentHeight_Right
  col1.value = newVal.filter((_, i) => i % 2 === 0)
  col2.value = newVal.filter((_, i) => i % 2 !== 0)
}, { immediate: true })
</script>

<template>
  <div class="grid grid-cols-2 gap-2 p-2">
    <!-- 左列 -->
    <div class="flex flex-col gap-2">
      <div v-for="item in col1" :key="item.id" class="bg-white rounded-lg shadow overflow-hidden">
        <img :src="item.coverUrl" class="w-full object-cover" loading="lazy" />
        <div class="p-2">
          <h3 class="text-sm font-bold truncate">{{ item.title }}</h3>
          <div class="flex justify-between mt-2 text-xs text-gray-500">
            <span>{{ item.authorName }}</span>
            <span>❤️ {{ item.isLiked ? '1' : '0' }}</span>
          </div>
        </div>
      </div>
    </div>
    <!-- 右列 -->
    <div class="flex flex-col gap-2">
      <div v-for="item in col2" :key="item.id" class="bg-white rounded-lg shadow overflow-hidden">
        <img :src="item.coverUrl" class="w-full object-cover" loading="lazy" />
        <div class="p-2">
          <h3 class="text-sm font-bold truncate">{{ item.title }}</h3>
           <!-- 重复结构，实际应封装为 FeedCard 组件 -->
           <div class="flex justify-between mt-2 text-xs text-gray-500">
            <span>{{ item.authorName }}</span>
            <span>❤️</span>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
```

#### 2. 首页实现

编辑 `src/Xhs.Web/pages/index.vue`：

```vue
<script setup lang="ts">
// 模拟获取数据，实际调用: useHttp('/api/note/feed')
const { data: feedList } = await useAsyncData('home-feed', async () => {
  // 这里目前是 Mock 数据，等 ContentService 跑通后换成真实 API
  return Array.from({ length: 10 }).map((_, i) => ({
    id: `${i}`,
    title: `这是模拟的小红书笔记 ${i}`,
    coverUrl: `https://picsum.photos/300/${400 + (i % 3) * 50}`, // 随机高度图片
    authorName: 'Momo',
    isLiked: false
  }))
})
</script>

<template>
  <div class="min-h-screen pb-20">
    <n-page-header subtitle="发现" class="p-4 bg-white sticky top-0 z-10 shadow-sm">
      <template #title>小红书 Aspire版</template>
    </n-page-header>

    <FeedMasonry v-if="feedList" :items="feedList" />
  </div>
</template>
```

---

### 第六阶段：集成到 AppHost

回到后端，配置 Aspire 启动前端。

**1. 编辑 `src/Xhs.AppHost/Program.cs`**

```csharp
var builder = DistributedApplication.CreateBuilder(args);

// ... (之前的 Redis, Postgres, Gateway 定义) ...

var gateway = builder.AddProject<Projects.Xhs_Gateway>("gateway")
                     // ...
                     ;

// 添加前端项目
// npm run dev 将被执行
builder.AddNpmApp("frontend", "../Xhs.Web")
       .WithReference(gateway) // 这一步至关重要！
       .WithHttpEndpoint(env: "PORT") // 告诉 Aspire 监听哪个环境变量作为端口
       .WithExternalHttpEndpoints();  // 允许外部访问

builder.Build().Run();
```

**关键点解释**：
当调用 `.WithReference(gateway)` 时，Aspire 会自动将 Gateway 的 HTTPS 地址注入到名为 `services__gateway__https__0` 的环境变量中。这正是我们在 `nuxt.config.ts` 中读取的那个变量。

---

### 第七阶段：运行与验证

1. **启动项目**：
   确保 `Xhs.AppHost` 是启动项目，按 **F5**。
2. **Aspire Dashboard**：
   你会看到一个新的资源 `frontend`。
3. **访问前端**：
   点击 `frontend` 对应的 Endpoint (通常是 localhost:xxxx)。
4. **验证连接**：
   在浏览器开发者工具 -> Network 中，如果以后有了真实 API，你应该能看到前端发出的请求地址是 `https://localhost:{GatewayPort}/api/...`。

至此，一个具备 SSR、Tailwind 样式、瀑布流布局且已连接微服务网关的前端架构搭建完成。
