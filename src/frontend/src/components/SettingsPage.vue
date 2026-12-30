<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { fetchSettings, saveSettings } from '@/api'
import { useToast } from '@/composables/useToast'

const DEFAULT_PROXY_URL = 'http://localhost:7890'

const { showToast } = useToast()

const loading = ref(true)
const saving = ref(false)
const loadError = ref('')
const urlError = ref('')

const saved = reactive({
  proxyEnabled: false,
  proxyUrl: DEFAULT_PROXY_URL,
})

const form = reactive({
  proxyEnabled: false,
  proxyUrl: DEFAULT_PROXY_URL,
})

const dirty = computed(
  () => form.proxyEnabled !== saved.proxyEnabled || form.proxyUrl.trim() !== saved.proxyUrl,
)

onMounted(load)

async function load() {
  loading.value = true
  loadError.value = ''

  try {
    const data = await fetchSettings()
    const next = {
      proxyEnabled: Boolean(data.proxyEnabled),
      proxyUrl: data.proxyUrl || DEFAULT_PROXY_URL,
    }
    Object.assign(saved, next)
    Object.assign(form, next)
    urlError.value = ''
  } catch (error) {
    loadError.value = error.message || '加载配置失败，请稍后重试'
  } finally {
    loading.value = false
  }
}

function validateProxyUrl(value) {
  const url = value.trim()
  if (!url) return '代理服务器地址不能为空'

  try {
    const parsed = new URL(url)
    if ((parsed.protocol !== 'http:' && parsed.protocol !== 'https:') || !parsed.hostname) {
      return '代理服务器地址必须是有效的 http 或 https 地址'
    }
  } catch {
    return '代理服务器地址必须是有效的 http 或 https 地址'
  }

  return ''
}

async function handleSave() {
  urlError.value = validateProxyUrl(form.proxyUrl)
  if (urlError.value) return

  saving.value = true
  try {
    const payload = {
      proxyEnabled: form.proxyEnabled,
      proxyUrl: form.proxyUrl.trim(),
    }
    const data = await saveSettings(payload)
    const next = {
      proxyEnabled: Boolean(data.proxyEnabled),
      proxyUrl: data.proxyUrl || payload.proxyUrl,
    }
    Object.assign(saved, next)
    Object.assign(form, next)
    showToast('配置已保存，将在下次抓取时生效', 'success')
  } catch (error) {
    showToast(error.message || '保存失败，请稍后重试', 'error')
  } finally {
    saving.value = false
  }
}

function handleReset() {
  Object.assign(form, saved)
  urlError.value = ''
}
</script>

<template>
  <div class="space-y-6">
    <section>
      <div class="flex items-center gap-2 font-mono text-[11px] font-medium uppercase tracking-[0.2em] text-brand-600">
        <span class="h-1.5 w-1.5 rounded-full bg-brand-500" aria-hidden="true"></span>
        System Settings
      </div>
      <h1 class="mt-2 text-[26px] font-semibold leading-tight tracking-tight text-ink-950 sm:text-[30px]">系统配置</h1>
      <p class="mt-2 max-w-2xl text-sm leading-6 text-ink-600">
        配置访问 GitHub 时使用的代理服务器。保存后立即生效，无需重启服务。
      </p>
    </section>

    <div class="grid items-start gap-6 lg:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]">
      <section class="card p-5 sm:p-6" aria-label="代理配置">
        <div v-if="loading" class="animate-pulse space-y-5" aria-hidden="true">
          <div class="flex items-center justify-between">
            <div class="h-5 w-28 rounded-full bg-ink-100"></div>
            <div class="h-6 w-20 rounded-full bg-ink-100"></div>
          </div>
          <div class="h-[88px] rounded-xl bg-ink-50"></div>
          <div class="space-y-2.5">
            <div class="h-3.5 w-28 rounded-full bg-ink-100"></div>
            <div class="h-11 rounded-xl bg-ink-100"></div>
          </div>
          <div class="flex justify-end gap-2.5">
            <div class="h-11 w-24 rounded-xl bg-ink-100"></div>
            <div class="h-11 w-28 rounded-xl bg-ink-100"></div>
          </div>
        </div>

        <div v-else-if="loadError" class="flex flex-col items-center px-2 py-12 text-center">
          <span class="flex h-12 w-12 items-center justify-center rounded-2xl bg-red-50 text-red-500" aria-hidden="true">
            <svg viewBox="0 0 24 24" class="h-6 w-6" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round">
              <circle cx="12" cy="12" r="8.5" />
              <path d="M12 7.5V13" />
              <path d="M12 16.5h.01" />
            </svg>
          </span>
          <h2 class="mt-4 text-base font-semibold text-ink-900">配置加载失败</h2>
          <p class="mt-1.5 max-w-md text-sm leading-6 text-ink-500">{{ loadError }}</p>
          <button type="button" class="btn btn-ghost mt-5 px-5" @click="load">重新加载</button>
        </div>

        <form v-else novalidate @submit.prevent="handleSave">
          <div class="flex flex-wrap items-center justify-between gap-3">
            <div class="flex items-center gap-2.5">
              <h2 class="text-base font-semibold text-ink-950">网络代理</h2>
              <span
                class="inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-[11px] font-medium"
                :class="form.proxyEnabled ? 'bg-brand-50 text-brand-700' : 'bg-ink-100 text-ink-600'"
              >
                <span class="h-1.5 w-1.5 rounded-full" :class="form.proxyEnabled ? 'bg-brand-500' : 'bg-ink-400'" aria-hidden="true"></span>
                {{ form.proxyEnabled ? '已启用' : '未启用' }}
              </span>
            </div>
          </div>

          <div class="mt-5 flex items-start justify-between gap-5 rounded-xl border border-ink-200 bg-ink-50/60 p-4 sm:p-5">
            <div class="min-w-0">
              <p id="proxy-enabled-label" class="text-sm font-medium text-ink-900">启用代理服务器</p>
              <p class="mt-1.5 text-[13px] leading-5 text-ink-500">
                开启后，手动下载和每小时自动抓取都会通过下方代理访问 GitHub；关闭时直接连接，不使用系统代理。
              </p>
            </div>
            <label class="relative mt-0.5 inline-flex shrink-0 cursor-pointer items-center">
              <input v-model="form.proxyEnabled" type="checkbox" class="peer sr-only" aria-labelledby="proxy-enabled-label" />
              <span
                class="h-7 w-12 rounded-full bg-ink-300 transition-colors peer-checked:bg-brand-600 peer-focus-visible:ring-2 peer-focus-visible:ring-brand-500/40 peer-focus-visible:ring-offset-2"
                aria-hidden="true"
              ></span>
              <span
                class="absolute left-1 top-1 h-5 w-5 rounded-full bg-white shadow-sm transition-transform peer-checked:translate-x-5"
                aria-hidden="true"
              ></span>
            </label>
          </div>

          <div class="mt-5">
            <label for="proxy-url" class="field-label">代理服务器地址</label>
            <input
              id="proxy-url"
              v-model="form.proxyUrl"
              type="text"
              inputmode="url"
              class="field-input font-mono text-[13px]"
              :class="{ 'field-input-error': urlError }"
              placeholder="http://localhost:7890"
              autocomplete="off"
              spellcheck="false"
              :aria-invalid="Boolean(urlError)"
              aria-describedby="proxy-url-help"
              @input="urlError = ''"
            />
            <p v-if="urlError" id="proxy-url-help" class="mt-2 flex items-start gap-1.5 text-[12px] leading-5 text-red-600">
              <svg viewBox="0 0 24 24" class="mt-0.5 h-3.5 w-3.5 shrink-0" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" aria-hidden="true">
                <circle cx="12" cy="12" r="8.5" />
                <path d="M12 7.5V13" />
                <path d="M12 16.5h.01" />
              </svg>
              {{ urlError }}
            </p>
            <p v-else id="proxy-url-help" class="mt-2 text-[12px] leading-5 text-ink-500">
              支持 http / https 地址，例如 http://localhost:7890 或 http://127.0.0.1:7890。关闭代理时不会使用该地址。
            </p>
          </div>

          <div class="mt-6 flex flex-col-reverse gap-3 border-t border-ink-100 pt-5 sm:flex-row sm:items-center sm:justify-between">
            <span class="inline-flex items-center gap-2 text-[12px] text-ink-500" :class="dirty ? 'text-flame-600' : ''" aria-live="polite">
              <span class="h-1.5 w-1.5 rounded-full" :class="dirty ? 'bg-flame-500' : 'bg-ink-300'" aria-hidden="true"></span>
              {{ dirty ? '有未保存的修改' : '当前配置已保存' }}
            </span>

            <div class="flex items-center gap-2.5">
              <button type="button" class="btn btn-ghost flex-1 px-5 sm:flex-none" :disabled="!dirty || saving" @click="handleReset">撤销修改</button>
              <button type="submit" class="btn btn-brand flex-1 px-6 sm:flex-none" :disabled="saving">
                <svg v-if="saving" viewBox="0 0 24 24" class="h-4 w-4 animate-spin-slow" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" aria-hidden="true">
                  <path d="M12 3a9 9 0 1 0 9 9" />
                </svg>
                <svg v-else viewBox="0 0 24 24" class="h-4 w-4" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                  <path d="M5 5h11l3 3v11H5Z" />
                  <path d="M8 5v4.5h7V5" />
                  <path d="M8.5 19v-5.5h7V19" />
                </svg>
                {{ saving ? '保存中…' : '保存配置' }}
              </button>
            </div>
          </div>
        </form>
      </section>

      <aside class="overflow-hidden rounded-2xl bg-ink-950 p-6 text-white shadow-[0_24px_48px_-30px_rgba(11,20,36,0.9)]">
        <div class="flex items-start justify-between gap-4">
          <div>
            <p class="font-mono text-[10px] uppercase tracking-[0.2em] text-flame-500">How it works</p>
            <h2 class="mt-1.5 text-lg font-semibold tracking-tight">抓取流程</h2>
          </div>
          <span class="flex h-10 w-10 items-center justify-center rounded-xl bg-white/10 text-flame-500" aria-hidden="true">
            <svg viewBox="0 0 24 24" class="h-5 w-5" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">
              <circle cx="12" cy="12" r="3.2" />
              <path d="M12 3.5v2.2M12 18.3v2.2M3.5 12h2.2M18.3 12h2.2M6 6l1.6 1.6M16.4 16.4 18 18M18 6l-1.6 1.6M7.6 16.4 6 18" />
            </svg>
          </span>
        </div>

        <ol class="mt-6 space-y-5">
          <li class="flex gap-3.5">
            <span class="mt-0.5 flex h-6 w-6 shrink-0 items-center justify-center rounded-lg bg-white/10 font-mono text-[11px] font-semibold text-flame-500">1</span>
            <div>
              <p class="text-sm font-medium text-white">请求 GitHub Trending 页面</p>
              <p class="mt-1 text-[13px] leading-5 text-ink-300">启用代理时通过配置的代理服务器请求，否则直接连接。</p>
            </div>
          </li>
          <li class="flex gap-3.5">
            <span class="mt-0.5 flex h-6 w-6 shrink-0 items-center justify-center rounded-lg bg-white/10 font-mono text-[11px] font-semibold text-flame-500">2</span>
            <div>
              <p class="text-sm font-medium text-white">解析仓库信息并去重</p>
              <p class="mt-1 text-[13px] leading-5 text-ink-300">提取名称、描述、语言、Stars、Forks 和今日新增 Stars，并按 owner/repo 判断是否已存在。</p>
            </div>
          </li>
          <li class="flex gap-3.5">
            <span class="mt-0.5 flex h-6 w-6 shrink-0 items-center justify-center rounded-lg bg-white/10 font-mono text-[11px] font-semibold text-flame-500">3</span>
            <div>
              <p class="text-sm font-medium text-white">仅写入尚未收录的仓库</p>
              <p class="mt-1 text-[13px] leading-5 text-ink-300">已存在的仓库会被跳过，不会更新旧记录；新仓库记录首次入库时间。</p>
            </div>
          </li>
        </ol>

        <div class="mt-7 grid grid-cols-2 gap-3 border-t border-white/10 pt-5">
          <div class="rounded-xl bg-white/[0.06] px-3.5 py-3">
            <p class="text-[11px] text-ink-400">默认地址</p>
            <p class="mt-1 truncate font-mono text-[12px] text-white" title="http://localhost:7890">localhost:7890</p>
          </div>
          <div class="rounded-xl bg-white/[0.06] px-3.5 py-3">
            <p class="text-[11px] text-ink-400">默认状态</p>
            <p class="mt-1 text-[12px] text-white">未启用</p>
          </div>
        </div>
      </aside>
    </div>
  </div>
</template>
