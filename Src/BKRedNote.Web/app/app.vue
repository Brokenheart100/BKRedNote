<script setup lang="ts">
// 可选：全局 setup 逻辑（例如全局状态、事件监听等）
// 如果你有需要全局执行的代码，可以放在这里
</script>

<template>
  <!-- 新版 @nuxt/ui 必须用 UApp 作为根组件，它会自动处理 toast、modal 等 -->
  <UApp>
    <!-- 可选：加载进度条（NuxtLoadingIndicator），如果你之前有这个，可以保留 -->
    <NuxtLoadingIndicator />

    <!-- 布局和页面 -->
    <NuxtLayout>
      <NuxtPage />
    </NuxtLayout>
  </UApp>
</template>