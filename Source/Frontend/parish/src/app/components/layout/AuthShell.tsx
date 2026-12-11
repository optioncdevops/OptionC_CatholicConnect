import type { ReactNode } from 'react'
import { Building2, Network, UsersRound } from '@app/components/icons/fontAwesome'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { AppFooter } from './AppFooter'
import { BrandLogo } from './BrandLogo'

const VALUES = [
  { label: 'Parish Management', icon: Building2 },
  { label: 'Sacramental Records', icon: Network },
  { label: 'Members & Ministries', icon: UsersRound },
]

/** Split sign-in layout on a light background: the product message on the left (large screens), the form card on the right, optional footer links below. */
export function AuthShell({ title, subtitle, children }: { title: string; subtitle?: string; children: ReactNode }) {
  usePageTitle(title)
  return (
    <div className="relative flex min-h-dvh flex-col overflow-x-hidden bg-gradient-to-b from-primary-50 to-page dark:from-page dark:to-page">
      <svg className="pointer-events-none absolute inset-x-0 bottom-0 w-full text-primary-100 opacity-70 dark:text-primary-900 dark:opacity-35" viewBox="0 0 1440 220" preserveAspectRatio="none" aria-hidden>
        <path d="M0 150C240 80 480 80 720 130s480 70 720-10v100H0z" fill="currentColor" opacity="0.5" />
        <path d="M0 185C260 125 520 135 760 175s460 20 680-35v80H0z" fill="currentColor" />
      </svg>
      <div className="relative mx-auto grid w-full max-w-6xl flex-1 items-center gap-8 px-4 py-8 sm:px-8 lg:grid-cols-[minmax(0,1fr)_28rem] lg:gap-16">
        <div className="hidden space-y-6 lg:block">
          <BrandLogo size="lg" />
          <h2 className="font-heading text-3xl leading-tight font-bold tracking-tight text-fg xl:text-4xl">
            One Connected System For&nbsp;Your <span className="block text-primary-700 dark:text-primary-300">Parish Community</span>
          </h2>
          <p className="max-w-lg text-lg text-fg">Manage members, sacramental records, ministries, and communication through one secure, connected parish system.</p>
          <ul className="flex flex-wrap gap-3">
            {VALUES.map(({ label, icon: Icon }) => (
              <li key={label} className="flex cursor-default items-center gap-2 rounded-lg border border-line bg-surface-muted px-3 py-1.5 text-[15px] font-medium text-fg">
                <Icon className="size-4 text-primary-700 dark:text-primary-300" aria-hidden />
                {label}
              </li>
            ))}
          </ul>
        </div>
        <main className="mx-auto w-full max-w-md space-y-6 rounded-2xl border border-line-strong/50 bg-surface p-8 shadow-[0_1px_2px_rgb(var(--shadow-color)/0.05),0_1px_3px_rgb(var(--shadow-color)/0.05)] lg:max-w-none lg:-translate-y-2 dark:border-line-strong dark:bg-surface-raised">
          <div className="flex flex-col items-center space-y-2 text-center">
            <BrandLogo className="lg:hidden" />
            <h1 className="font-heading text-3xl font-bold tracking-tight text-fg">{title}</h1>
            {subtitle && <p className="text-base text-fg-muted">{subtitle}</p>}
          </div>
          {children}
        </main>
      </div>
      <AppFooter className="relative mx-auto w-full max-w-6xl" />
    </div>
  )
}
