import { useSyncExternalStore } from 'react'
import { ApiError, browserAction, messageFor, request } from './api'

export interface Session {
  accessToken: string
  sessionId: string
  userId: string
  userName: string
  userRole: number
}
interface AuthState {
  phase: 'checking' | 'guest' | 'authenticated' | 'unavailable'
  session: Session | null
  notice: string
}

let state: AuthState = { phase: 'checking', session: null, notice: '' }
const listeners = new Set<() => void>()
let refreshPromise: Promise<Session | null> | undefined
let queue = Promise.resolve<unknown>(undefined)
let generation = 0
const channel = typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel('starterkit-session')

function update(next: AuthState) { state = next; for (const listener of listeners) listener() }
function validSession(value: Session): boolean {
  return Boolean(value && typeof value.accessToken === 'string' && value.accessToken && value.sessionId && value.userId && typeof value.userName === 'string')
}

// Serialize cookie rotation across tabs. The queue also covers browsers without Web Locks.
async function exclusive<T>(work: () => Promise<T>): Promise<T> {
  if (navigator.locks) return navigator.locks.request('starterkit-browser-session', work)
  const pending = queue.then(work, work)
  queue = pending.catch(() => undefined)
  return pending
}

export function useAuth() {
  return useSyncExternalStore(listener => { listeners.add(listener); return () => { listeners.delete(listener) } }, () => state)
}

export function restoreSession(expectedAccessToken?: string): Promise<Session | null> {
  if (refreshPromise) return refreshPromise
  const started = generation
  refreshPromise = exclusive(async () => {
    if (generation !== started) return state.session
    if (expectedAccessToken && state.session?.accessToken !== expectedAccessToken && state.session) return state.session
    try {
      const session = await browserAction<Session>('RefreshTokens')
      if (!validSession(session)) throw new ApiError('We couldn’t restore your session. Please try again.')
      if (generation === started) update({ phase: 'authenticated', session, notice: '' })
      return generation === started ? session : state.session
    } catch (error) {
      if (generation !== started) return state.session
      if (error instanceof ApiError && error.status === 401) {
        generation++
        update({ phase: 'guest', session: null, notice: expectedAccessToken ? 'Your session has expired. Please sign in again.' : '' })
        if (expectedAccessToken) channel?.postMessage({ type: 'expired' })
        return null
      }
      if (!state.session) update({ phase: 'unavailable', session: null, notice: `${messageFor(error)} Your browser session has been kept.` })
      throw error
    }
  }).finally(() => { refreshPromise = undefined })
  return refreshPromise
}

export async function signIn(usernameOrEmail: string, password: string): Promise<void> {
  await exclusive(async () => {
    const session = await browserAction<Session>('Authenticate', { usernameOrEmail, password })
    if (!validSession(session)) throw new ApiError('The server returned an invalid session. Please try again.')
    generation++
    update({ phase: 'authenticated', session, notice: '' })
    channel?.postMessage({ type: 'changed' })
  })
}

export async function signOut(): Promise<void> {
  await exclusive(async () => {
    await browserAction<void>('Logout')
    generation++
    update({ phase: 'guest', session: null, notice: '' })
    channel?.postMessage({ type: 'signed-out' })
  })
}

export function forgetSession(): void {
  generation++
  update({ phase: 'guest', session: null, notice: '' })
  channel?.postMessage({ type: 'expired' })
}

export async function protectedRequest<T>(path: string, options: RequestInit = {}): Promise<T> {
  const original = state.session ?? await restoreSession()
  if (!original) throw new ApiError('Please sign in to continue.', 401)
  const send = (session: Session) => {
    const headers = new Headers(options.headers)
    headers.set('Authorization', `Bearer ${session.accessToken}`)
    return request<T>(path, { ...options, headers })
  }
  try { return await send(original) } catch (error) {
    if (!(error instanceof ApiError) || error.status !== 401) throw error
    const refreshed = await restoreSession(original.accessToken)
    if (!refreshed) throw new ApiError('Your session has expired. Please sign in again.', 401)
    if (refreshed.sessionId !== original.sessionId) throw new ApiError('Your session changed. Please try again.', 409)
    try { return await send(refreshed) } catch (retryError) {
      if (retryError instanceof ApiError && retryError.status === 401 && state.session?.sessionId === refreshed.sessionId) {
        generation++
        update({ phase: 'guest', session: null, notice: 'Your session has expired. Please sign in again.' })
      }
      throw retryError
    }
  }
}

channel?.addEventListener('message', event => {
  if (!event.data || !['changed', 'signed-out', 'expired'].includes(event.data.type)) return
  generation++
  const changed = event.data.type === 'changed'
  update({ phase: changed ? 'checking' : 'guest', session: null, notice: changed ? '' : 'Your session ended in another tab.' })
  if (changed) void (refreshPromise ?? Promise.resolve()).catch(() => undefined).then(() => restoreSession()).catch(() => undefined)
})
