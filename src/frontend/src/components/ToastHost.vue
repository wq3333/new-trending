<script setup>
import { useToast } from '@/composables/useToast'

const { toasts, removeToast } = useToast()

const toneClasses = {
  success: 'border-brand-200 text-ink-800',
  error: 'border-red-200 text-ink-800',
  info: 'border-ink-200 text-ink-800',
}

const iconClasses = {
  success: 'bg-brand-50 text-brand-600',
  error: 'bg-red-50 text-red-600',
  info: 'bg-ink-100 text-ink-600',
}
</script>

<template>
  <div class="pointer-events-none fixed right-4 top-[76px] z-50 flex w-[min(380px,calc(100vw-2rem))] flex-col gap-2 sm:right-6" aria-live="polite">
    <TransitionGroup name="toast">
      <div
        v-for="toast in toasts"
        :key="toast.id"
        :role="toast.type === 'error' ? 'alert' : 'status'"
        class="pointer-events-auto flex items-start gap-3 rounded-xl border bg-white/95 px-3.5 py-3 shadow-[0_18px_40px_-20px_rgba(15,27,45,0.45)] backdrop-blur"
        :class="toneClasses[toast.type] || toneClasses.info"
      >
        <span class="mt-0.5 flex h-7 w-7 shrink-0 items-center justify-center rounded-lg" :class="iconClasses[toast.type] || iconClasses.info" aria-hidden="true">
          <svg v-if="toast.type === 'success'" viewBox="0 0 24 24" class="h-4 w-4" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round">
            <path d="m5 12.5 4.2 4.2L19 7" />
          </svg>
          <svg v-else-if="toast.type === 'error'" viewBox="0 0 24 24" class="h-4 w-4" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round">
            <circle cx="12" cy="12" r="8.5" />
            <path d="M12 8v4.5" />
            <path d="M12 16h.01" />
          </svg>
          <svg v-else viewBox="0 0 24 24" class="h-4 w-4" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round">
            <circle cx="12" cy="12" r="8.5" />
            <path d="M12 11v5" />
            <path d="M12 7.8h.01" />
          </svg>
        </span>
        <p class="min-w-0 flex-1 break-words pt-1 text-[13px] leading-5">{{ toast.message }}</p>
        <button
          type="button"
          class="-mr-1 -mt-0.5 flex h-7 w-7 shrink-0 items-center justify-center rounded-lg text-ink-400 transition hover:bg-ink-100 hover:text-ink-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink-300"
          aria-label="关闭提示"
          @click="removeToast(toast.id)"
        >
          <svg viewBox="0 0 24 24" class="h-3.5 w-3.5" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round">
            <path d="m6 6 12 12M18 6 6 18" />
          </svg>
        </button>
      </div>
    </TransitionGroup>
  </div>
</template>
