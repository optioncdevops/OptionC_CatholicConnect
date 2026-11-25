import type { ReactNode } from 'react'
import { appConfig } from '@app/config/app.config'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { AppFooter } from './AppFooter'
import { BrandLogo } from './BrandLogo'

/** Ambient light, a faint dot texture and three layered translucent arch forms, all in the brand tints; decorative only. */
function PanelDecoration() {
  return (
    <div className="pointer-events-none absolute inset-0 overflow-hidden" aria-hidden>
      <div className="absolute -top-24 -right-28 size-96 rounded-full bg-primary-300/40 blur-3xl dark:bg-primary-600/25" />
      <div className="absolute -bottom-16 -left-24 size-72 rounded-full bg-gold-500/15 blur-3xl" />
      <div className="absolute inset-0 text-primary-700/10 [background-image:radial-gradient(currentColor_1px,transparent_1.2px)] [background-size:18px_18px] [mask-image:linear-gradient(135deg,#000,transparent_70%)] dark:text-primary-300/10" />
      <div className="absolute top-[34%] right-10 h-80 w-56 rounded-t-[7.5rem] rounded-b-2xl border border-white/70 bg-gradient-to-b from-white/55 to-white/10 shadow-sm dark:border-white/10 dark:from-white/10 dark:to-white/0" />
      <div className="absolute top-[46%] right-36 h-60 w-40 rounded-t-[5.5rem] rounded-b-xl border border-white/70 bg-gradient-to-b from-primary-300/30 to-primary-300/5 dark:border-white/10 dark:from-primary-400/15 dark:to-transparent" />
      <div className="absolute top-[58%] right-56 h-44 w-28 rounded-t-[4.5rem] rounded-b-lg border border-white/70 bg-white/35 dark:border-white/10 dark:bg-white/5" />
    </div>
  )
}

/**
 * Sign-in layout of the admin portal: an inset brand panel (large screens) beside an open form workspace with no card around the form, and the
 * app footer inside the workspace. Below 1024 px the panel is dropped and the logo sits above the form. Colours come from the theme tokens.
 */
export function InsetPanelAuthShell({ title, subtitle, children }: { title: string; subtitle?: string; children: ReactNode }) {
  usePageTitle(title)
  return (
    <div className="min-h-dvh overflow-x-hidden bg-page lg:grid lg:grid-cols-[minmax(22rem,38fr)_62fr] lg:gap-0 lg:p-5">
      <aside className="relative hidden flex-col justify-between overflow-hidden rounded-2xl border border-primary-100 bg-gradient-to-br from-primary-100/80 via-surface-muted to-page p-10 lg:flex xl:p-12 dark:border-line dark:from-primary-900/40">
        <PanelDecoration />
        <div className="relative"><BrandLogo className="xl:hidden" /><BrandLogo size="lg" className="hidden xl:inline-flex" /></div>
        <div className="relative space-y-1">
          <p className="font-heading text-2xl leading-tight font-semibold tracking-tight text-fg">{appConfig.moduleTitle}</p>
          <p className="pb-8 text-[15px] text-fg-muted">Parish Administration Portal</p>
          <h2 className="max-w-md font-heading text-[2.125rem] leading-tight font-bold tracking-tight text-fg">Empowering parish administration.</h2>
          <p className="max-w-sm pt-2 text-base text-fg-muted">Simplify everyday operations and strengthen your parish community.</p>
        </div>
      </aside>
      <div className="flex min-h-dvh min-w-0 flex-col lg:min-h-0">
        <main className="mx-auto flex w-full max-w-[25rem] flex-1 flex-col justify-center gap-7 px-5 py-8 sm:px-0">
          <div className="lg:hidden"><BrandLogo /></div>
          <div className="space-y-2">
            <h1 className="font-heading text-3xl leading-tight font-bold tracking-tight text-fg">{title}</h1>
            {subtitle && <p className="text-base text-fg-muted">{subtitle}</p>}
          </div>
          {children}
        </main>
        <AppFooter className="w-full justify-center sm:justify-center" />
      </div>
    </div>
  )
}
