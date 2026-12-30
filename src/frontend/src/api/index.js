import axios from 'axios'

const http = axios.create({
  baseURL: '',
  timeout: 30000,
})

http.interceptors.response.use(
  (response) => response.data,
  (error) => {
    const data = error.response?.data
    const pick = (value) => (typeof value === 'string' && value.trim() ? value.trim() : '')
    let message = pick(data?.message) || pick(data?.detail) || pick(data?.title)

    if (!message) {
      if (error.code === 'ECONNABORTED') {
        message = '请求超时，请稍后重试'
      } else if (error.response) {
        message = `请求失败（${error.response.status}）`
      } else {
        message = '网络异常，无法连接服务器'
      }
    }

    return Promise.reject(new Error(message))
  },
)

export function fetchTrending(params) {
  return http.get('/api/trending', { params })
}

export function downloadTrending() {
  return http.post('/api/trending/download', null, { timeout: 120000 })
}

export function fetchSettings() {
  return http.get('/api/settings')
}

export function saveSettings(payload) {
  return http.put('/api/settings', payload)
}
