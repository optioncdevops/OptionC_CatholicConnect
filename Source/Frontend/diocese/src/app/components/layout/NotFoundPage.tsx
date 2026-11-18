import { Link } from 'react-router-dom'
import { buttonClass } from '@app/components/ui'
import { usePageTitle } from '@app/hooks/usePageTitle'

export function NotFoundPage() {
  usePageTitle('Page Not Found')
  return (
    <div className="flex min-h-[60dvh] flex-col items-center justify-center gap-3 text-center">
      <p className="text-6xl font-bold text-primary-600 dark:text-primary-300" aria-hidden>404</p>
      <h1 className="font-heading text-lg font-semibold text-fg">This page could not be found</h1>
      <p className="max-w-sm text-sm text-fg-muted">The address may be mistyped, or the page may have moved.</p>
      <Link id="lnkGoToDashboard" to="/" className={buttonClass('primary', 'md')}>Go To Dashboard</Link>
    </div>
  )
}
