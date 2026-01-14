<script setup lang="ts">
import MasonryFeed from '~/components/business/MasonryFeed.vue'
import type { NoteDto } from '~/types/note'
import { useUserStore } from '~/stores/user'

definePageMeta({ layout: false }) // 不使用默认布局，因为有全屏背景图

const route = useRoute()
const userId = route.params.id as string
const userStore = useUserStore()

// 模拟用户信息 (实际应调用 useSocialApi.getUserProfile)
const userInfo = ref({
  id: userId,
  nickname: 'Momo',
  avatar: `https://api.dicebear.com/7.x/avataaars/svg?seed=${userId}`,
  bgImage: 'https://picsum.photos/800/400?blur',
  bio: '分享生活，记录美好 📷',
  following: 128,
  followers: 4562,
  likesAndCollects: '12.5k'
})

// Tab 状态
const activeTab = ref(0) // 0: 笔记, 1: 收藏, 2: 点赞
const feedList = ref<NoteDto[]>([])

// 模拟加载用户数据 (复用之前的 Mock 生成器逻辑，或者调用 API)
const loadUserNotes = async () => {
  // 这里暂时用空数组占位，等待对接 api/note/user 接口
  // 实际开发中调用: const res = await socialApi.getUserNotes(userId, activeTab.value)
  console.log(`加载 Tab ${activeTab.value} 的数据...`)
}

watch(activeTab, () => {
  feedList.value = [] // 切换 Tab 清空列表
  loadUserNotes()
})
</script>

<template>
  <div class="min-h-screen bg-white">
    <!-- 顶部背景图 -->
    <div class="h-48 md:h-64 overflow-hidden relative">
      <img :src="userInfo.bgImage" class="w-full h-full object-cover opacity-90">
      <div class="absolute inset-0 bg-gradient-to-t from-black/60 to-transparent"></div>

      <!-- 返回按钮 -->
      <button @click="$router.back()"
        class="absolute top-4 left-4 text-white bg-black/20 p-2 rounded-full backdrop-blur-md">
        <div class="i-heroicons-arrow-left w-6 h-6"></div>
      </button>
    </div>

    <!-- 个人信息卡片 -->
    <div class="max-w-5xl mx-auto px-4 relative -mt-16 mb-6">
      <div class="flex flex-col md:flex-row items-end md:items-center gap-4">
        <img :src="userInfo.avatar"
          class="w-24 h-24 md:w-32 md:h-32 rounded-full border-4 border-white shadow-md z-10 bg-white">

        <div class="flex-1 text-white md:text-gray-800 mb-2 md:mb-0 md:mt-16">
          <h1 class="text-2xl font-bold">{{ userInfo.nickname }}</h1>
          <p class="text-sm opacity-90 md:text-gray-500 font-mono mt-1">小红书号: {{ userInfo.id }}</p>
        </div>

        <div class="flex gap-2 mb-2 md:mt-16">
          <button
            class="px-6 py-2 bg-red-500 text-white rounded-full font-bold shadow-md hover:bg-red-600 transition">关注</button>
          <button
            class="px-4 py-2 border border-gray-300 rounded-full font-bold bg-white text-gray-700 hover:bg-gray-50">私信</button>
        </div>
      </div>

      <!-- 简介与数据 -->
      <div class="mt-4">
        <p class="text-gray-600 whitespace-pre-wrap">{{ userInfo.bio }}</p>
        <div class="flex gap-6 mt-4 text-sm">
          <div><span class="font-bold text-gray-900">{{ userInfo.following }}</span> <span
              class="text-gray-500">关注</span></div>
          <div><span class="font-bold text-gray-900">{{ userInfo.followers }}</span> <span
              class="text-gray-500">粉丝</span></div>
          <div><span class="font-bold text-gray-900">{{ userInfo.likesAndCollects }}</span> <span
              class="text-gray-500">获赞与收藏</span></div>
        </div>
      </div>
    </div>

    <!-- Sticky Tabs -->
    <div class="sticky top-0 bg-white z-20 border-b border-gray-100 shadow-sm">
      <div class="max-w-5xl mx-auto flex justify-center md:justify-start gap-8 px-4">
        <button v-for="(tab, idx) in ['笔记', '收藏', '赞过']" :key="idx" @click="activeTab = idx"
          class="py-3 px-2 text-sm font-bold relative transition-colors"
          :class="activeTab === idx ? 'text-gray-900' : 'text-gray-400 hover:text-gray-600'">
          {{ tab }}
          <div v-if="activeTab === idx"
            class="absolute bottom-0 left-1/2 -translate-x-1/2 w-8 h-0.5 bg-red-500 rounded-full"></div>
        </button>
      </div>
    </div>

    <!-- 内容列表 -->
    <div class="max-w-5xl mx-auto px-2 md:px-4 py-4 min-h-[500px]">
      <MasonryFeed :items="feedList" :is-loading="false" :load-more="loadUserNotes" />
      <!-- 空状态 -->
      <div v-if="feedList.length === 0" class="flex flex-col items-center justify-center py-20 text-gray-300">
        <div class="text-4xl mb-2">📂</div>
        <p class="text-sm">空空如也</p>
      </div>
    </div>
  </div>
</template>