import type { ReactNode } from 'react'
import { useSession } from '@app/stores/sessionStore'

/** Greeting for the time of day, in the visitor's own clock. */
const greeting = (hour: number) => (hour < 12 ? 'Good Morning' : hour < 18 ? 'Good Afternoon' : 'Good Evening')

/** Lavender banner on top of a dashboard: a greeting for the signed-in user and a line about the page. */
export function WelcomeBanner({ description, children }: { description: string; children?: ReactNode }) {
  const user = useSession((state) => state.user)
  const firstName = user?.name.split(' ')[0]
  return (
    <section className="relative overflow-hidden rounded-2xl border border-line bg-gradient-to-r from-primary-100 via-primary-50 to-white px-6 py-5 dark:from-primary-950 dark:via-surface dark:to-surface">
      <svg className="pointer-events-none absolute inset-y-0 right-0 h-full w-60 text-primary-300 opacity-60" viewBox="0 0 288 120" preserveAspectRatio="xMaxYMax slice" aria-hidden>
        <path d="M0 120C40 70 90 60 140 80s100 10 148-30v70z" fill="currentColor" opacity="0.5" />
        <path d="M60 120C110 90 170 95 230 70s58-20 58-20v70z" fill="currentColor" />
        <path d="M232 12h8v14h14v8h-14v30h-8V34h-14v-8h14z" className="fill-primary-600/70 dark:fill-white/55" />
      </svg>
      <div className="relative space-y-1">
        <h2 className="font-heading text-2xl font-extrabold tracking-tight text-fg">{greeting(new Date().getHours())}{firstName ? `, ${firstName}` : ''}</h2>
        <p className="text-sm text-fg-muted">{description}</p>
        {children}
      </div>
    </section>
  )
}
