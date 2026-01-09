import process from 'node:process'

// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  compatibilityDate: '2025-07-15',
  devtools: {
    enabled: true,

    timeline: {
      enabled: true,
    },
  },

  css: ['~/assets/css/main.css'],
  modules: ['@nuxtjs/tailwindcss',
    '@pinia/nuxt',
  ],

  // 4. [关键] 运行时配置 (Aspire 握手核心)
  runtimeConfig: {
    public: {
      // 这里的空字符串是占位符。
      // 在运行时，Aspire 注入的环境变量 "NUXT_PUBLIC_API_BASE" 会自动覆盖它！
      apiBase: ''
    }
  },

  // 5. [关键] 监听端口
  // 必须读取 PORT 环境变量，否则 Aspire 无法代理流量
  devServer: {
    port: process.env.PORT ? parseInt(process.env.PORT) : 3000
  },
})