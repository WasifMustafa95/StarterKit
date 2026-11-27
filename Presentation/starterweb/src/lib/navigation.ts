import { useSyncExternalStore } from 'react'

export function navigate(path: string) { window.location.hash = path }
export function usePath(): string {
  return useSyncExternalStore(listener => {
    window.addEventListener('hashchange', listener)
    return () => window.removeEventListener('hashchange', listener)
  }, () => window.location.hash.replace(/^#/, '').split('?')[0] || '/')
}
