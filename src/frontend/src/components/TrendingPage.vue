<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { downloadTrending, fetchTrending } from '@/api'
import { useToast } from '@/composables/useToast'
import { formatCount, formatDateTime, languageColor, splitFullName } from '@/utils/format'

const PAGE_SIZES = [10, 20, 50]

const { showToast } = useToast()

const form = reactive({
  name: '',
  startDate: '',
  endDate: '',
  onlyToday: true,
})

const applied = reactive({
  name: '',
  startDate: '',
  endDate: '',
  onlyToday: true,
})

const items = ref([])
const total = ref(0)
const page = ref(1)
const pageSize = ref(20)
const loading = ref(true)
const errorMessage = ref('')
const downloading = ref(false)
let requestSeq = 0

const totalPages = computed(() => Math.max(1, Math.ceil(total.value / pageSize.value)))
const hasFilters = computed(
  () => Boolean(applied.name.trim() || applied.startDate || applied.endDate || !applied.onlyToday),
)

const pageNumbers = computed(() => {
  const lastPage = totalPages.value
  const current = page.value
  if (lastPage <= 7) return Array.from({ length: lastPage }, (_, index) => index + 1)

  const pages = [1]
  const left = Math.max(2, current - 1)
  const right = Math.min(lastPage - 1, current + 1)
  if (left > 2) pages.push('left-ellipsis')
  for (let number = left; number <= right; number += 1) pages.push(number)
  if (right < lastPage - 1) pages.push('right-ellipsis')
  pages.push(lastPage)
  return pages
})

onMounted(load)

async function load() {
  const seq = ++requestSeq
  loading.value = true
  errorMessage.value = ''

  try {
    const data = await fetchTrending({
      name: applied.name.trim() || undefined,
      startDate: applied.startDate || undefined,
      endDate: applied.endDate || undefined,
      onlyToday: applied.onlyToday,
      page: page.value,
      pageSize: pageSize.value,
    })
    if (seq !== requestSeq) return

    const nextItems = data.items ?? []
    const nextTotal = data.total ?? 0

    // 数据减少导致当前页超出范围时，回到最后一页重新加载。
    if (nextItems.length === 0 && nextTotal > 0 && page.value > totalPages.value) {
      page.value = totalPages.value
      return load()
    }

    items.value = nextItems
    total.value = nextTotal
  } catch (error) {
    if (seq !== requestSeq) return
    items.value = []
    total.value = 0
    errorMessage.value = error.message || '加载失败，请稍后重试'
  } finally {
    if (seq === requestSeq) loading.value = false
  }
}

function applyFilters() {
  if (form.startDate && form.endDate && form.startDate > form.endDate) {
    showToast('开始日期不能晚于结束日期', 'error')
    return
  }

  applied.name = form.name
  applied.startDate = form.startDate
  applied.endDate = form.endDate
  applied.onlyToday = form.onlyToday
  page.value = 1
  load()
}

function resetFilters() {
  form.name = ''
  form.startDate = ''
  form.endDate = ''
  form.onlyToday = true

  applied.name = ''
  applied.startDate = ''
  applied.endDate = ''
  applied.onlyToday = true
  page.value = 1
  load()
}

function changePage(nextPage) {
  if (nextPage < 1 || nextPage > totalPages.value || nextPage === page.value) return
  page.value = nextPage
  load()
}

function changePageSize(event) {
  const nextSize = Number(event.target.value)
  if (!PAGE_SIZES.includes(nextSize) || nextSize === pageSize.value) return
  pageSize.value = nextSize
  page.value = 1
  load()
}

async function handleDownload() {
  if (downloading.value) return
  downloading.value = true

  try {
    const result = await downloadTrending()
    const summary = `抓取完成：获取 ${result.fetched} 个，新增 ${result.inserted} 个，跳过 ${result.skipped} 个`
    showToast(summary, result.inserted > 0 ? 'success' : 'info')
    page.value = 1
    await load()
  } catch (error) {
    showToast(error.message || '下载失败，请稍后重试', 'error')
  } finally {
    downloading.value = false
  }
}
</script>

<template>
  <div class="space-y-6">
    <section class="flex flex-col gap-5 sm:flex-row sm:items-end sm:justify-between">
      <div class="min-w-0">
        <div class="flex items-center gap-2 font-mono text-[11px] font-medium uppercase tracking-[0.2em] text-brand-600">
          <span class="h-1.5 w-1.5 rounded-full bg-brand-500" aria-hidden="true"></span>
          Daily Trending
        </div>
        <h1 class="mt-2 text-[26px] font-semibold leading-tight tracking-tight text-ink-950 sm:text-[30px]">每日 Trending 榜单</h1>
        <p class="mt-2 max-w-2xl text-sm leading-6 text-ink-600">
          每小时自动同步 GitHub 每日热门仓库；同一仓库只收录一次，重复抓取自动跳过。
        </p>
      </div>

      <button type="button" class="btn btn-primary shrink-0 self-start sm:self-auto" :disabled="downloading" @click="handleDownload">
        <svg v-if="!downloading" viewBox="0 0 24 24" class="h-4 w-4 text-flame-500" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path d="M12 4v11" />
          <path d="m7.5 11 4.5 4.5 4.5-4.5" />
          <path d="M5 19.5h14" />
        </svg>
        <svg v-else viewBox="0 0 24 24" class="h-4 w-4 animate-spin-slow" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" aria-hidden="true">
          <path d="M12 3a9 9 0 1 0 9 9" />
        </svg>
        {{ downloading ? '正在抓取…' : '手动下载榜单' }}
      </button>
    </section>

    <section class="card p-5 sm:p-6" aria-label="榜单筛选">
      <form novalidate @submit.prevent="applyFilters">
        <div class="grid gap-4 md:grid-cols-2 xl:grid-cols-[1.35fr_1fr_1fr]">
          <div>
            <label for="filter-name" class="field-label">名称</label>
            <div class="relative">
              <svg viewBox="0 0 24 24" class="pointer-events-none absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-ink-400" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true">
                <circle cx="11" cy="11" r="6.5" />
                <path d="m16 16 4 4" />
              </svg>
              <input
                id="filter-name"
                v-model="form.name"
                type="text"
                class="field-input pl-10"
                placeholder="输入仓库名称，例如 vuejs / microsoft"
                autocomplete="off"
                spellcheck="false"
                maxlength="200"
              />
            </div>
          </div>

          <div>
            <label for="filter-start-date" class="field-label">创建日期开始</label>
            <input id="filter-start-date" v-model="form.startDate" type="date" class="field-input" :max="form.endDate || undefined" />
          </div>

          <div>
            <label for="filter-end-date" class="field-label">创建日期结束</label>
            <input id="filter-end-date" v-model="form.endDate" type="date" class="field-input" :min="form.startDate || undefined" />
          </div>
        </div>

        <div class="mt-4 flex flex-col gap-4 border-t border-ink-100 pt-4 sm:flex-row sm:items-center sm:justify-between">
          <label class="inline-flex cursor-pointer select-none items-center gap-2.5 text-sm text-ink-700">
            <input v-model="form.onlyToday" type="checkbox" class="peer sr-only" />
            <span
              class="flex h-5 w-5 items-center justify-center rounded-md border border-ink-300 bg-white text-transparent transition peer-checked:border-brand-600 peer-checked:bg-brand-600 peer-checked:text-white peer-focus-visible:ring-2 peer-focus-visible:ring-brand-500/40 peer-focus-visible:ring-offset-1"
              aria-hidden="true"
            >
              <svg viewBox="0 0 24 24" class="h-3.5 w-3.5" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round">
                <path d="m5 12.5 4.2 4.2L19 7" />
              </svg>
            </span>
            <span>只显示今日更新</span>
            <span class="hidden text-[12px] text-ink-400 lg:inline">仅显示今天入库的记录</span>
          </label>

          <div class="flex items-center gap-2.5">
            <button type="button" class="btn btn-ghost px-5" @click="resetFilters">重置</button>
            <button type="submit" class="btn btn-brand px-6">
              <svg viewBox="0 0 24 24" class="h-4 w-4" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true">
                <circle cx="11" cy="11" r="6.5" />
                <path d="m16 16 4 4" />
              </svg>
              查询
            </button>
          </div>
        </div>
      </form>
    </section>

    <section class="card overflow-hidden" aria-label="榜单列表" :aria-busy="loading">
      <div class="h-0.5 w-full overflow-hidden bg-ink-100" :class="loading && items.length ? '' : 'invisible'">
        <div class="progress-run h-full w-1/3 rounded-full bg-brand-500"></div>
      </div>

      <!-- 首次加载 / 重试时的骨架屏 -->
      <div v-if="loading && items.length === 0" aria-hidden="true">
        <div v-for="row in 6" :key="row" class="flex items-center gap-5 border-b border-ink-100 px-5 py-5 last:border-b-0 sm:px-6">
          <div class="min-w-0 flex-1 animate-pulse space-y-2.5">
            <div class="h-4 w-2/5 rounded-full bg-ink-100"></div>
            <div class="h-3 w-4/5 rounded-full bg-ink-50"></div>
          </div>
          <div class="hidden h-4 w-16 animate-pulse rounded-full bg-ink-100 sm:block"></div>
          <div class="h-4 w-14 animate-pulse rounded-full bg-ink-100"></div>
          <div class="hidden h-7 w-20 animate-pulse rounded-full bg-flame-50 sm:block"></div>
          <div class="hidden h-4 w-20 animate-pulse rounded-full bg-ink-100 md:block"></div>
        </div>
      </div>

      <!-- 请求失败 -->
      <div v-else-if="!items.length && errorMessage" class="flex flex-col items-center px-6 py-16 text-center">
        <span class="flex h-12 w-12 items-center justify-center rounded-2xl bg-red-50 text-red-500" aria-hidden="true">
          <svg viewBox="0 0 24 24" class="h-6 w-6" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round">
            <circle cx="12" cy="12" r="8.5" />
            <path d="M12 7.5V13" />
            <path d="M12 16.5h.01" />
          </svg>
        </span>
        <h2 class="mt-4 text-base font-semibold text-ink-900">榜单加载失败</h2>
        <p class="mt-1.5 max-w-md text-sm leading-6 text-ink-500">{{ errorMessage }}</p>
        <button type="button" class="btn btn-ghost mt-5 px-5" @click="load">重新加载</button>
      </div>

      <!-- 无数据 -->
      <div v-else-if="!items.length" class="flex flex-col items-center px-6 py-16 text-center">
        <span class="flex h-12 w-12 items-center justify-center rounded-2xl bg-ink-100 text-ink-500" aria-hidden="true">
          <svg viewBox="0 0 24 24" class="h-6 w-6" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">
            <path d="M4 7.5A2.5 2.5 0 0 1 6.5 5H10l2 2h5.5A2.5 2.5 0 0 1 20 9.5v7A2.5 2.5 0 0 1 17.5 19h-11A2.5 2.5 0 0 1 4 16.5Z" />
            <path d="M4 10h16" />
          </svg>
        </span>
        <h2 class="mt-4 text-base font-semibold text-ink-900">{{ hasFilters ? '没有符合条件的仓库' : '还没有收录任何仓库' }}</h2>
        <p class="mt-1.5 max-w-md text-sm leading-6 text-ink-500">
          {{ hasFilters ? '试试调整名称或日期范围，或者重置筛选条件。' : '点击右上角“手动下载榜单”，或等待服务启动后的自动抓取。' }}
        </p>
        <button v-if="hasFilters" type="button" class="btn btn-ghost mt-5 px-5" @click="resetFilters">重置筛选条件</button>
      </div>

      <!-- 数据表格 -->
      <template v-else>
        <div class="overflow-x-auto">
          <table class="w-full min-w-[840px] border-collapse text-left">
            <caption class="sr-only">GitHub Trending 仓库列表</caption>
            <thead>
              <tr class="border-b border-ink-200/80 bg-ink-50/70 text-[11px] font-semibold uppercase tracking-[0.12em] text-ink-500">
                <th scope="col" class="px-5 py-3.5 sm:pl-6">仓库</th>
                <th scope="col" class="px-4 py-3.5">语言</th>
                <th scope="col" class="px-4 py-3.5 text-right">Stars</th>
                <th scope="col" class="px-4 py-3.5 text-right">今日新增</th>
                <th scope="col" class="px-4 py-3.5 text-right">Forks</th>
                <th scope="col" class="px-5 py-3.5 text-right sm:pr-6">入库时间</th>
              </tr>
            </thead>
            <tbody :class="loading ? 'opacity-45' : ''" class="transition-opacity">
              <tr
                v-for="item in items"
                :key="item.id"
                class="group border-b border-ink-100 transition-colors last:border-b-0 hover:bg-ink-50/70"
              >
                <td class="max-w-[440px] px-5 py-4 align-top sm:pl-6">
                  <a
                    :href="item.url"
                    target="_blank"
                    rel="noopener noreferrer"
                    class="inline-flex max-w-full items-center gap-1.5 rounded-md text-[15px] leading-5 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/40"
                    :title="`在 GitHub 打开 ${item.fullName}`"
                  >
                    <span class="truncate">
                      <span class="font-normal text-ink-500">{{ splitFullName(item.fullName).owner }}/</span>
                      <span class="font-semibold text-ink-950 decoration-brand-500 decoration-2 underline-offset-4 group-hover:text-brand-700 group-hover:underline">{{ splitFullName(item.fullName).repo }}</span>
                    </span>
                    <svg viewBox="0 0 24 24" class="h-3.5 w-3.5 shrink-0 text-ink-400 transition group-hover:text-brand-600" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                      <path d="M8 16 16 8" />
                      <path d="M9.5 8H16v6.5" />
                    </svg>
                  </a>
                  <p v-if="item.description" class="mt-1.5 line-clamp-2 text-[13px] leading-5 text-ink-600" :title="item.description">
                    {{ item.description }}
                  </p>
                  <p v-else class="mt-1.5 text-[13px] leading-5 text-ink-400">暂无仓库描述</p>
                </td>

                <td class="whitespace-nowrap px-4 py-4 align-top">
                  <span v-if="item.language" class="inline-flex items-center gap-2 text-[13px] text-ink-700">
                    <span
                      class="h-2.5 w-2.5 rounded-full"
                      :style="{ backgroundColor: languageColor(item.language) }"
                      aria-hidden="true"
                    ></span>
                    {{ item.language }}
                  </span>
                  <span v-else class="text-[13px] text-ink-400">—</span>
                </td>

                <td class="whitespace-nowrap px-4 py-4 text-right align-top font-mono text-[13px] font-medium tabular-nums text-ink-800">
                  {{ formatCount(item.stars) }}
                </td>

                <td class="whitespace-nowrap px-4 py-4 text-right align-top">
                  <span class="inline-flex items-center gap-1 rounded-full bg-flame-50 px-2.5 py-1 font-mono text-[12px] font-semibold tabular-nums text-flame-600 ring-1 ring-inset ring-flame-100">
                    <svg viewBox="0 0 24 24" class="h-3 w-3" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                      <path d="M12 19V5" />
                      <path d="m6.5 10.5 5.5-5.5 5.5 5.5" />
                    </svg>
                    +{{ formatCount(item.starsToday) }}
                  </span>
                </td>

                <td class="whitespace-nowrap px-4 py-4 text-right align-top font-mono text-[13px] tabular-nums text-ink-600">
                  {{ formatCount(item.forks) }}
                </td>

                <td class="whitespace-nowrap px-5 py-4 text-right align-top sm:pr-6">
                  <span class="block font-mono text-[12px] tabular-nums text-ink-700">{{ formatDateTime(item.createdAt).date }}</span>
                  <span class="mt-0.5 block font-mono text-[11px] tabular-nums text-ink-400">{{ formatDateTime(item.createdAt).time }}</span>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <div class="flex flex-col gap-4 border-t border-ink-200/70 px-5 py-4 sm:flex-row sm:items-center sm:justify-between sm:px-6">
          <div class="flex flex-wrap items-center gap-x-4 gap-y-2 text-[13px] text-ink-600">
            <span>
              共 <strong class="font-mono font-semibold tabular-nums text-ink-900">{{ formatCount(total) }}</strong> 条记录
            </span>
            <span class="hidden h-4 w-px bg-ink-200 sm:block" aria-hidden="true"></span>
            <span class="font-mono text-[12px] tabular-nums text-ink-500">第 {{ page }} / {{ totalPages }} 页</span>
            <label class="inline-flex items-center gap-2">
              每页
              <select
                class="h-8 rounded-lg border border-ink-200 bg-white px-2 text-[13px] text-ink-800 outline-none transition focus:border-brand-500 focus:ring-2 focus:ring-brand-500/20"
                :value="pageSize"
                aria-label="每页条数"
                @change="changePageSize"
              >
                <option v-for="size in PAGE_SIZES" :key="size" :value="size">{{ size }} 条</option>
              </select>
            </label>
          </div>

          <nav class="flex items-center gap-1" aria-label="分页导航">
            <button
              type="button"
              class="flex h-9 w-9 items-center justify-center rounded-lg border border-ink-200 bg-white text-ink-600 transition hover:border-ink-300 hover:text-ink-950 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/30 disabled:cursor-not-allowed disabled:opacity-40 disabled:hover:border-ink-200 disabled:hover:text-ink-600"
              :disabled="page <= 1"
              aria-label="上一页"
              @click="changePage(page - 1)"
            >
              <svg viewBox="0 0 24 24" class="h-4 w-4" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="m14.5 6-6 6 6 6" />
              </svg>
            </button>

            <template v-for="(entry, index) in pageNumbers" :key="`${entry}-${index}`">
              <span v-if="typeof entry === 'string'" class="hidden w-6 text-center text-ink-400 sm:inline" aria-hidden="true">…</span>
              <button
                v-else
                type="button"
                class="h-9 min-w-9 rounded-lg px-2.5 font-mono text-[12px] font-medium tabular-nums transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/30"
                :class="
                  entry === page
                    ? 'bg-ink-950 text-white shadow-[0_8px_16px_-10px_rgba(11,20,36,0.9)]'
                    : 'text-ink-600 hover:bg-ink-100 hover:text-ink-950'
                "
                :aria-current="entry === page ? 'page' : undefined"
                :aria-label="`第 ${entry} 页`"
                @click="changePage(entry)"
              >
                {{ entry }}
              </button>
            </template>

            <button
              type="button"
              class="flex h-9 w-9 items-center justify-center rounded-lg border border-ink-200 bg-white text-ink-600 transition hover:border-ink-300 hover:text-ink-950 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/30 disabled:cursor-not-allowed disabled:opacity-40 disabled:hover:border-ink-200 disabled:hover:text-ink-600"
              :disabled="page >= totalPages"
              aria-label="下一页"
              @click="changePage(page + 1)"
            >
              <svg viewBox="0 0 24 24" class="h-4 w-4" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="m9.5 6 6 6-6 6" />
              </svg>
            </button>
          </nav>
        </div>
      </template>
    </section>
  </div>
</template>
