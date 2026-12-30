const numberFormatter = new Intl.NumberFormat('en-US')

export function formatCount(value) {
  const number = Number(value)
  return Number.isFinite(number) ? numberFormatter.format(number) : '0'
}

export function splitFullName(fullName) {
  const value = fullName || ''
  const index = value.indexOf('/')
  if (index < 0) return { owner: '', repo: value || '未知仓库' }
  return {
    owner: value.slice(0, index),
    repo: value.slice(index + 1) || value,
  }
}

export function formatDateTime(value) {
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return { date: '—', time: '' }

  const pad = (number) => String(number).padStart(2, '0')
  return {
    date: `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`,
    time: `${pad(date.getHours())}:${pad(date.getMinutes())}`,
  }
}

const languageColors = {
  JavaScript: '#f1e05a',
  TypeScript: '#3178c6',
  Python: '#3572a5',
  Rust: '#dea584',
  Go: '#00add8',
  Java: '#b07219',
  'C++': '#f34b7d',
  C: '#555555',
  'C#': '#178600',
  Ruby: '#701516',
  PHP: '#4f5d95',
  Swift: '#f05138',
  Kotlin: '#a97bff',
  Shell: '#89e051',
  HTML: '#e34c26',
  CSS: '#563d7c',
  Vue: '#41b883',
  Dart: '#00b4ab',
  Jupyter: '#da5b0b',
  'Jupyter Notebook': '#da5b0b',
  Zig: '#ec915c',
  Lua: '#000080',
  Elixir: '#6e4a7e',
  Scala: '#c22d40',
  Haskell: '#5e5086',
  Nix: '#7e7eff',
  Dockerfile: '#384d54',
}

const fallbackColors = ['#0ea5e9', '#8b5cf6', '#ec4899', '#f97316', '#14b8a6', '#eab308', '#6366f1', '#ef4444']

export function languageColor(language) {
  if (!language) return '#94a3b8'
  if (languageColors[language]) return languageColors[language]

  let hash = 0
  for (let index = 0; index < language.length; index += 1) {
    hash = (hash * 31 + language.charCodeAt(index)) >>> 0
  }
  return fallbackColors[hash % fallbackColors.length]
}
