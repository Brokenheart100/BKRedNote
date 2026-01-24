import process from 'node:process'
import { defineNuxtConfig } from 'nuxt/config'

// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  // 1. 兼容性日期
  compatibilityDate: '2025-07-15',

  // 2. 开启 Nuxt 4 的目录结构支持 (因为你的文件在 app/ 目录下)
  future: {
    compatibilityVersion: 4,
  },

  // 3. 开发者工具
  devtools: {
    enabled: true,
    timeline: { enabled: true },
  },

  // 4. 全局 CSS
  css: ['~/assets/css/main.css'],

  typescript: {
    typeCheck: false, // 运行和打包时绝对不要进行类型检查
    strict: false     // 告诉 Nuxt 框架本身也不要太严格
  },
  // 5. 模块配置
  modules: [
    '@nuxt/ui',
    '@pinia/nuxt',
    '@vueuse/nuxt',
    '@nuxt/eslint',
    '@nuxt/image'
  ],

  // vite: {
  //   plugins: [
  //     tailwindcss(),
  //   ],
  // },
  // 6. 运行时配置 (Aspire 注入)
  runtimeConfig: {
    public: {
      // 运行时会被 Aspire 注入的 NUXT_PUBLIC_API_BASE 覆盖
      apiBase: ''
    }
  },

  // 7. 端口配置
  devServer: {
    port: process.env.PORT ? parseInt(process.env.PORT) : 3000
  },

})

//powershell -ExecutionPolicy Bypass -Command "npx nuxi prepare"