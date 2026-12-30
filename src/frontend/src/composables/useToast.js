import { reactive } from 'vue'

const toasts = reactive([])
let nextId = 1

export function useToast() {
  function removeToast(id) {
    const index = toasts.findIndex((toast) => toast.id === id)
    if (index >= 0) toasts.splice(index, 1)
  }

  function showToast(message, type = 'info', duration = 3600) {
    const id = nextId++
    toasts.push({ id, message, type })
    window.setTimeout(() => removeToast(id), duration)
    return id
  }

  return { toasts, showToast, removeToast }
}
