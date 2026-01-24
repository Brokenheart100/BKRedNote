<script setup lang="ts">
// 引入中文包 (需要 Nuxt UI v3 支持，如果暂时没有可忽略)
// import { zhCN } from '@nuxt/ui/locale'
</script>

<template>
  <!-- 配置通知在顶部居中，更像移动端 App 的体验 -->
  <UApp :toaster="{
    position: 'top-center',
    duration: 3000
  }">
    <NuxtLoadingIndicator color="#FF2442" /> <!-- 品牌红 -->

    <UMain> <!-- 主体（Pro） -->
      <UContainer> <!-- 内容限制宽度（免费） -->
        <NuxtPage />
      </UContainer>
    </UMain>

  </UApp>
</template>