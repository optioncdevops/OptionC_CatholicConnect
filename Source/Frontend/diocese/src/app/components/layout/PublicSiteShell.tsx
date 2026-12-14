import type { ReactNode } from 'react'
import { Cross, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { AppFooter } from './AppFooter'
import { BrandLogo } from './BrandLogo'

/** One fact under the headline of the hero (an address, a name), with its icon. */
export interface PublicSiteFact {
  /** Id of the fact's text (`txtParishAddress`). */
  id?: string
  icon: AppIconComponent
  text: string
}

export interface PublicSiteShellProps {
  /** The browser tab title. */
  title: string
  /** A short line above the headline ("Online Registration"). */
  eyebrow?: string
  /** The big headline of the hero. */
  heading: string
  /** The welcome text under the headline. */
  intro?: ReactNode
  /** Facts shown as chips under the welcome text. */
  facts?: readonly PublicSiteFact[]
  /** Controls on the right of the top bar (a Sign In button). */
  headerActions?: ReactNode
  /** The sections of the page, below the hero. */
  children?: ReactNode
}

/**
 * The frame of a public page that should read like a website rather than a sign-in card: a sticky top bar with the brand and the header actions, a wide
 * hero in the deep brand colour (eyebrow, headline, welcome text, fact chips; white text, the same in the light and the dark theme), the page's sections in
 * a centred column and the shared footer. No sidebar and no session: the page decides what the visitor can do.
 */
export function PublicSiteShell({ title, eyebrow, heading, intro, facts, headerActions, children }: PublicSiteShellProps) {
  usePageTitle(title)
  return (
    <div className="flex min-h-dvh flex-col bg-page">
      <header className="sticky top-0 z-20 border-b border-line bg-surface/90 backdrop-blur print:hidden dark:bg-surface-raised/90">
        <div className="mx-auto flex h-16 w-full max-w-6xl items-center justify-between gap-3 px-4 sm:px-6">
          <BrandLogo />
          {headerActions && <div className="flex items-center gap-2">{headerActions}</div>}
        </div>
      </header>
      <section aria-label={heading} className="relative isolate overflow-hidden bg-primary-800 text-white">
        <div className="absolute inset-0 -z-10 bg-gradient-to-br from-primary-900 via-primary-800 to-primary-600" aria-hidden />
        <span className="absolute top-1/2 right-[6%] -z-10 hidden -translate-y-1/2 text-[14rem] leading-none text-white/[0.07] lg:block" aria-hidden><Cross /></span>
        <svg className="absolute inset-x-0 bottom-0 -z-10 w-full text-white/[0.06]" viewBox="0 0 1440 120" preserveAspectRatio="none" aria-hidden>
          <path d="M0 80C240 30 480 30 720 65s480 45 720-10v65H0z" fill="currentColor" />
        </svg>
        <div className="mx-auto flex w-full max-w-6xl flex-col gap-4 px-4 py-14 sm:px-6 sm:py-20">
          {eyebrow && (
            <p className="flex items-center gap-3 text-sm font-semibold tracking-[0.2em] text-white/85 uppercase">
              <span className="h-0.5 w-8 rounded-full bg-gold-400" aria-hidden />
              {eyebrow}
            </p>
          )}
          <h1 className="max-w-3xl font-heading text-4xl leading-tight font-bold tracking-tight text-balance sm:text-5xl">{heading}</h1>
          {intro && <p className="max-w-2xl text-base text-white/90 sm:text-lg">{intro}</p>}
          {facts && facts.length > 0 && (
            <ul className="mt-2 flex flex-wrap gap-2.5">
              {facts.map(({ id, icon: Glyph, text }) => (
                <li key={text} className="flex items-center gap-2 rounded-full bg-white/10 px-3.5 py-1.5 text-sm ring-1 ring-white/20 backdrop-blur-sm">
                  <span className="flex shrink-0 text-base text-white/80" aria-hidden><Glyph /></span>
                  <span id={id}>{text}</span>
                </li>
              ))}
            </ul>
          )}
        </div>
      </section>
      <main className="mx-auto flex w-full max-w-6xl flex-1 flex-col gap-12 px-4 py-10 sm:px-6 sm:py-14">{children}</main>
      <div className="border-t border-line bg-surface dark:bg-surface-raised">
        <AppFooter className="mx-auto w-full max-w-6xl px-4 py-4 sm:px-6 lg:px-6" />
      </div>
    </div>
  )
}

/** One section of a public page: a heading, an optional line under it, and its content. */
export function PublicSiteSection({ id, heading, description, children }: { id?: string; heading: string; description?: ReactNode; children?: ReactNode }) {
  return (
    <section id={id} aria-label={heading} className="flex flex-col gap-6">
      <div className="flex flex-col gap-1.5">
        <h2 className="font-heading text-2xl font-bold tracking-tight text-fg sm:text-3xl">{heading}</h2>
        {description && <p className="max-w-2xl text-base text-fg-muted">{description}</p>}
      </div>
      {children}
    </section>
  )
}
