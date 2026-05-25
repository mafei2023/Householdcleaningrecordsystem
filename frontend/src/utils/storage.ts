const TOKEN_KEY = 'cleaning_token'
const SETTINGS_PREFIX = 'cleaning_setting_'

export interface TokenData {
  roomCode: string
  userToken: string
  memberId: number
  displayName: string
  role: string
}

export function getToken(): TokenData | null {
  try {
    const raw = localStorage.getItem(TOKEN_KEY)
    if (!raw) return null
    const data = JSON.parse(raw) as TokenData
    if (!data.roomCode || !data.userToken) return null
    return data
  } catch {
    return null
  }
}

export function setToken(
  roomCode: string,
  userToken: string,
  memberId: number,
  displayName: string,
  role: string
): void {
  const data: TokenData = { roomCode, userToken, memberId, displayName, role }
  localStorage.setItem(TOKEN_KEY, JSON.stringify(data))
}

export function clearToken(): void {
  localStorage.removeItem(TOKEN_KEY)
}

export function getSetting<T = any>(key: string, defaultVal?: T): T | undefined {
  try {
    const raw = localStorage.getItem(SETTINGS_PREFIX + key)
    if (raw === null) return defaultVal
    return JSON.parse(raw) as T
  } catch {
    return defaultVal
  }
}

export function setSetting<T = any>(key: string, val: T): void {
  localStorage.setItem(SETTINGS_PREFIX + key, JSON.stringify(val))
}
