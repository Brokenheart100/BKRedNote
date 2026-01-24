<script setup lang="ts">
// 企业级技巧：随机生成高度，模拟瀑布流的错落感
const randomHeight = Math.floor(Math.random() * (320 - 200 + 1)) + 200;
</script>

<template>
    <div
        class="mb-4 bg-white dark:bg-zinc-900 rounded-xl overflow-hidden border border-gray-100 dark:border-zinc-800 shadow-sm">
        <!-- 1. 模拟图片区域 -->
        <USkeleton class="w-full" :style="{ height: `${randomHeight}px` }" :ui="{ rounded: 'rounded-none' }" />

        <div class="p-3 space-y-3">
            <!-- 2. 模拟标题 (两行) -->
            <div class="space-y-2">
                <USkeleton class="h-4 w-[90%]" />
                <USkeleton class="h-4 w-[60%]" />
            </div>

            <!-- 3. 模拟底部作者信息 -->
            <div class="flex items-center justify-between pt-2">
                <div class="flex items-center gap-2">
                    <!-- 模拟圆形头像 -->
                    <USkeleton class="h-5 w-5" :ui="{ rounded: 'rounded-full' }" />
                    <!-- 模拟名字 -->
                    <USkeleton class="h-3 w-12" />
                </div>
                <!-- 模拟点赞图标 -->
                <USkeleton class="h-3 w-8" />
            </div>
        </div>
    </div>
</template>