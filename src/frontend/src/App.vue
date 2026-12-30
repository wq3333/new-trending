<script setup>
import { ref } from 'vue'
import TrendingPage from '@/components/TrendingPage.vue'
import SettingsPage from '@/components/SettingsPage.vue'
import ToastHost from '@/components/ToastHost.vue'

const tabs = [
  { id: 'trending', label: '榜单', hint: 'Trending' },
  { id: 'settings', label: '系统配置', hint: 'Settings' },
]

const activeTab = ref('trending')
</script>

<template>
  <div class="relative flex min-h-screen flex-col overflow-x-hidden">
    <div
      class="pointer-events-none absolute inset-x-0 top-0 -z-0 h-[460px] bg-[radial-gradient(900px_360px_at_8%_-12%,#dbeafe_0%,transparent_62%),radial-gradient(760px_340px_at_96%_-8%,#ffedd5_0%,transparent_58%)]"
      aria-hidden="true"
    ></div>

    <header class="sticky top-0 z-30 border-b border-ink-200/70 bg-white/80 backdrop-blur-xl">
      <div class="mx-auto flex max-w-[1240px] items-center justify-between gap-3 px-4 py-3.5 sm:px-6 lg:px-8">
        <button
          type="button"
          class="group flex min-w-0 items-center gap-3 rounded-xl text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/40"
          aria-label="返回榜单首页"
          @click="activeTab = 'trending'"
        >
          <span
            class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-ink-950 text-flame-500 shadow-[0_10px_20px_-12px_rgba(11,20,36,0.9)] transition-transform group-hover:-translate-y-0.5"
            aria-hidden="true"
          >
            <svg viewBox="0 0 24 24" class="h-5 w-5" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
              <path d="M4 16.5 9 11.5l3.5 3.5L19 8" />
              <path d="M14.5 8H19v4.5" />
            </svg>
          </span>
          <span class="min-w-0">
            <span class="block truncate text-[15px] font-semibold tracking-tight text-ink-950">GitHub Trending</span>
            <span class="mt-0.5 hidden font-mono text-[10px] uppercase tracking-[0.18em] text-ink-500 sm:block">Daily Digest · 每日热门仓库</span>
          </span>
        </button>

        <nav class="flex shrink-0 items-center gap-1 rounded-full border border-ink-200/90 bg-ink-50/90 p-1" role="tablist" aria-label="主导航">
          <button
            v-for="tab in tabs"
            :key="tab.id"
            type="button"
            role="tab"
            :aria-selected="activeTab === tab.id"
            :class="[
              'rounded-full px-3.5 py-2 text-[13px] font-medium transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/40 sm:px-4',
              activeTab === tab.id
                ? 'bg-ink-950 text-white shadow-[0_8px_16px_-10px_rgba(11,20,36,0.9)]'
                : 'text-ink-600 hover:bg-white hover:text-ink-950',
            ]"
            @click="activeTab = tab.id"
          >
            {{ tab.label }}
          </button>
        </nav>
      </div>
    </header>

    <main class="relative z-10 mx-auto w-full max-w-[1240px] flex-1 px-4 pb-14 pt-7 sm:px-6 lg:px-8 lg:pt-10">
      <TrendingPage v-if="activeTab === 'trending'" />
      <SettingsPage v-else />
    </main>

    <footer class="relative z-10 border-t border-ink-200/70 bg-white/50">
      <div class="mx-auto flex max-w-[1240px] flex-col gap-1 px-4 py-5 text-[12px] text-ink-500 sm:flex-row sm:items-center sm:justify-between sm:px-6 lg:px-8">
        <span>NewTrending · GitHub Trending 收录</span>
        <span>数据来源 GitHub Trending · 每小时自动同步</span>
      </div>
    </footer>

    <ToastHost />
  </div>
</template>
