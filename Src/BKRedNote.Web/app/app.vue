<script setup lang="ts">
// 这里没有任何 UI 库的引用，纯 Vue 3
import { computed } from 'vue'

const config = useRuntimeConfig()
// 获取网关地址
const gatewayUrl = config.public.apiBase

// 发起测试请求
// 注意：如果后端还没写 /api/health-check，这里报错 404 也是正常的，只要能通就行
const { data, error } = await useHttp('/api/health-check')

// 计算状态样式和文字
const status = computed(() => {
  if (!gatewayUrl) {
    return {
      label: '未配置网关',
      color: 'bg-gray-100 text-gray-500 border-gray-200',
      icon: '⚪'
    }
  }
  if (error.value) {
    return {
      label: `请求异常 (${error.value.statusCode || 'Error'})`,
      color: 'bg-red-50 text-red-700 border-red-200',
      icon: '🔴'
    }
  }
  return {
    label: '连接成功',
    color: 'bg-green-50 text-green-700 border-green-200',
    icon: '🟢'
  }
})
</script>

<template>
  <!-- 纯 Tailwind CSS 布局 -->
  <div class="min-h-screen flex flex-col items-center justify-center bg-slate-50 p-6">

    <div class="w-full max-w-lg bg-white rounded-xl shadow-lg border border-slate-100 overflow-hidden">
      <!-- 头部 -->
      <div class="bg-slate-900 px-6 py-4">
        <h1 class="text-white font-bold text-lg flex items-center gap-2">
          <span>🚀</span> Aspire & Nuxt 握手测试
        </h1>
      </div>

      <!-- 内容区 -->
      <div class="p-6 space-y-6">

        <!-- 1. 环境变量检查 -->
        <div>
          <h2 class="text-xs font-bold text-slate-400 uppercase tracking-wider mb-2">
            Gateway URL (NUXT_PUBLIC_API_BASE)
          </h2>
          <div class="flex items-center gap-3 p-3 rounded-lg bg-slate-50 border border-slate-200">
            <code class="text-sm font-mono text-blue-600 break-all">
              {{ gatewayUrl || '⚠️ 环境变量未注入' }}
            </code>
          </div>
        </div>

        <!-- 2. 连接状态 -->
        <div>
          <h2 class="text-xs font-bold text-slate-400 uppercase tracking-wider mb-2">
            Status
          </h2>
          <div :class="`flex items-center gap-3 p-3 rounded-lg border ${status.color}`">
            <span class="text-lg">{{ status.icon }}</span>
            <span class="font-medium text-sm">{{ status.label }}</span>
          </div>
        </div>

        <!-- 3. 详细调试信息 (折叠/展开) -->
        <details class="group">
          <summary
            class="cursor-pointer text-xs text-slate-400 hover:text-slate-600 flex items-center gap-1 select-none">
            <span>查看详细响应数据</span>
            <span class="transition-transform group-open:rotate-180">▼</span>
          </summary>
          <div class="mt-2 p-3 bg-slate-800 rounded-lg overflow-x-auto">
            <pre class="text-xs font-mono text-green-400" v-if="data">{{ data }}</pre>
            <pre class="text-xs font-mono text-red-400" v-else-if="error">{{ error }}</pre>
            <pre class="text-xs font-mono text-slate-500" v-else>No Data</pre>
          </div>
        </details>

      </div>

      <!-- 底部 -->
      <div class="bg-slate-50 px-6 py-3 border-t border-slate-100 text-center">
        <p class="text-xs text-slate-400">
          Powered by .NET Aspire & Nuxt 3 (Tailwind Only)
        </p>
      </div>
    </div>

    <!-- Nuxt 页面出口 -->
    <div class="mt-8 w-full max-w-4xl">
      <NuxtPage />
    </div>

  </div>
</template>