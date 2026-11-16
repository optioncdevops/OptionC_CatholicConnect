import type { ReactNode } from 'react'
import { appConfig } from '@app/config/app.config'
import { usePageTitle } from '@app/hooks/usePageTitle'

/** Centred card on a brand background for sign-in and similar pages that sit outside the app shell. */
export function AuthShell({ title, subtitle, children }: { title: string; subtitle?: string; children: ReactNode }) {
  usePageTitle(title)
  return (
    <div className="flex min-h-dvh items-center justify-center bg-gradient-to-br from-primary-950 via-primary-900 to-primary-700 p-4">
      <div className="w-full max-w-md space-y-6 rounded-2xl border border-line bg-surface p-8 shadow-pop">
        <div className="space-y-1 text-center">
          <span className="mx-auto flex size-12 items-center justify-center rounded-xl bg-primary-700 text-white">
            <svg viewBox="0 0 32 32" className="size-7" aria-hidden><path d="M14 5h4v7h7v4h-7v11h-4V16H7v-4h7z" fill="currentColor" /></svg>
          </span>
          <p className="pt-2 text-xs font-semibold tracking-widest text-primary-600 uppercase dark:text-primary-300">{appConfig.appName}</p>
          <h1 className="text-2xl font-bold text-fg">{title}</h1>
          {subtitle && <p className="text-sm text-fg-muted">{subtitle}</p>}
        </div>
        {children}
      </div>
    </div>
  )
}
