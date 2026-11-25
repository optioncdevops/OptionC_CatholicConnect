import type { ReactNode } from 'react'
import { CalendarDays, HandHeart, Ticket, TrendingUp } from '@app/components/icons/fontAwesome'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { AppFooter } from './AppFooter'
import { BrandLogo } from './BrandLogo'

/** Sample content of the product preview (illustrative only: the public sign-in page never shows real data). Every total and percentage is derived from the rows, so the bars and the figures always agree. */
const PREVIEW_EVENTS = [
  { title: 'Community Gathering', date: 'Dec 14', registered: 212, capacity: 260 },
  { title: 'Annual Fundraiser Gala', date: 'Jan 18', registered: 148, capacity: 200 },
  { title: 'Leadership Conference', date: 'Feb 06', registered: 96, capacity: 180 },
]
const CAMPAIGN = { raised: 86400, goal: 120000 }
const money = (amount: number) => `$${amount.toLocaleString('en-US')}`
const CAMPAIGN_PERCENT = Math.round((CAMPAIGN.raised / CAMPAIGN.goal) * 100)
const PREVIEW_METRICS = [
  { label: 'Events', value: String(PREVIEW_EVENTS.length), icon: CalendarDays },
  { label: 'Registrations', value: PREVIEW_EVENTS.reduce((sum, e) => sum + e.registered, 0).toLocaleString('en-US'), icon: Ticket },
  { label: 'Donations', value: money(CAMPAIGN.raised), icon: HandHeart },
  { label: 'Campaign Progress', value: `${String(CAMPAIGN_PERCENT)}%`, icon: TrendingUp },
]
const PREVIEW_GIFTS = [
  { label: 'Online gift', when: 'Today', amount: '$250' },
  { label: 'Pledge', when: 'Yesterday', amount: '$1,000' },
  { label: 'Event donation', when: 'Mon', amount: '$75' },
]

/** A faint grid in the line colour: the quiet texture of the brand panel. */
function PanelTexture() {
  return (
    <>
      <div aria-hidden className="pointer-events-none absolute inset-0 bg-[linear-gradient(to_right,var(--line)_1px,transparent_1px),linear-gradient(to_bottom,var(--line)_1px,transparent_1px)] bg-[size:36px_36px] opacity-35 [mask-image:linear-gradient(to_bottom_right,black,transparent_65%)]" />
    </>
  )
}

const sectionLabel = 'text-xs font-semibold tracking-wide text-fg-subtle uppercase'

/** One integrated, miniature product window with equal weight for events, registrations, donations and the campaign. */
function ProductPreview() {
  return (
    <figure aria-label="Sample product overview" className="w-full max-w-[34rem] overflow-hidden rounded-xl border border-line bg-surface shadow-[0_8px_30px_rgb(var(--shadow-color)/0.06)]">
      <div className="flex items-center justify-between border-b border-line px-4 py-2.5">
        <span className="text-sm font-semibold text-fg">Overview</span>
        <span className="rounded-md bg-surface-muted px-2 py-0.5 text-xs font-medium text-fg-subtle">Sample overview</span>
      </div>
      <div className="grid grid-cols-[0.8fr_1.1fr_1fr_1.5fr] divide-x divide-line border-b border-line">
        {PREVIEW_METRICS.map(({ label, value, icon: Glyph }) => (
          <div key={label} className="px-3 py-3">
            <p className="flex items-center gap-1.5 text-xs font-medium text-fg-subtle"><Glyph className="size-3.5 text-primary-700 dark:text-primary-300" aria-hidden />{label}</p>
            <p className="mt-1 text-xl font-semibold tracking-tight text-fg tabular-nums">{value}</p>
          </div>
        ))}
      </div>
      <div className="grid grid-cols-[1.2fr_1fr] divide-x divide-line">
        <div className="px-4 py-3">
          <p className={sectionLabel}>Upcoming Events</p>
          <ul className="mt-2.5 space-y-3">
            {PREVIEW_EVENTS.map((e) => (
              <li key={e.title}>
                <div className="flex items-baseline justify-between gap-2">
                  <span className="truncate text-sm font-medium text-fg">{e.title}</span>
                  <span className="shrink-0 text-xs text-fg-subtle">{e.date}</span>
                </div>
                <div className="mt-1 flex items-center gap-2">
                  <span className="h-1 flex-1 overflow-hidden rounded-full bg-line"><span className="block h-full rounded-full bg-primary-600" style={{ width: `${(e.registered / e.capacity) * 100}%` }} /></span>
                  <span className="text-xs whitespace-nowrap text-fg-subtle tabular-nums">{e.registered} of {e.capacity} registered</span>
                </div>
              </li>
            ))}
          </ul>
        </div>
        <div className="px-4 py-3">
          <p className={sectionLabel}>Annual Giving Campaign</p>
          <p className="mt-2 text-sm text-fg"><span className="font-semibold tabular-nums">{money(CAMPAIGN.raised)}</span> <span className="text-fg-muted">of {money(CAMPAIGN.goal)}</span></p>
          <span className="mt-1.5 block h-1 overflow-hidden rounded-full bg-line"><span className="block h-full rounded-full bg-primary-600" style={{ width: `${String(CAMPAIGN_PERCENT)}%` }} /></span>
          <p className={`${sectionLabel} mt-3`}>Recent Donations</p>
          <ul className="mt-2 space-y-1.5">
            {PREVIEW_GIFTS.map((g) => (
              <li key={g.label} className="flex items-baseline justify-between gap-2 text-sm">
                <span className="truncate text-fg">{g.label} <span className="text-fg-subtle">&middot; {g.when}</span></span>
                <span className="font-semibold text-fg tabular-nums">{g.amount}</span>
              </li>
            ))}
          </ul>
        </div>
      </div>
    </figure>
  )
}

/** Sign-in layout: an inset product panel on the left (large screens, about half the width) and the open, borderless sign-in form on the right with the copyright at the bottom of that column. */
export function AuthShell({ title, subtitle, children }: { title: string; subtitle?: string; children: ReactNode }) {
  usePageTitle(title)
  return (
    <div className="grid min-h-dvh bg-surface font-sans lg:grid-cols-2 lg:gap-4 lg:p-4">
      <section aria-label="About EventGive" className="relative hidden overflow-hidden rounded-2xl bg-brand-panel lg:flex lg:flex-col lg:justify-center lg:gap-8 lg:px-12 xl:px-16">
        <PanelTexture />
        <div className="relative max-w-lg space-y-4">
          <p className="text-xs font-semibold tracking-[0.18em] text-primary-700 uppercase dark:text-primary-300">Event &amp; donor management</p>
          <h2 className="text-4xl leading-[1.1] font-semibold tracking-tight text-fg xl:text-[2.75rem]">
            Meaningful events.<br />Purposeful giving.
          </h2>
          <p className="text-base leading-relaxed text-fg-muted xl:text-lg">One connected platform to manage events, strengthen donor relationships and advance your Catholic mission.</p>
        </div>
        <div className="relative"><ProductPreview /></div>
      </section>
      <div className="flex min-h-dvh flex-col lg:min-h-0">
        <main className="flex flex-1 items-center justify-center px-6 py-8 sm:px-10">
          <div className="w-full max-w-[26rem]">
            <BrandLogo size="lg" className="max-w-72" />
            <div className="mt-6 mb-5 space-y-1">
              <h1 className="text-3xl font-semibold tracking-tight text-fg">{title}</h1>
              {subtitle && <p className="text-base text-fg-muted">{subtitle}</p>}
            </div>
            {children}
          </div>
        </main>
        <div className="px-6 sm:px-10">
          <div className="mx-auto w-full max-w-[26rem]"><AppFooter className="px-0 py-5 sm:px-0 lg:px-0" /></div>
        </div>
      </div>
    </div>
  )
}
