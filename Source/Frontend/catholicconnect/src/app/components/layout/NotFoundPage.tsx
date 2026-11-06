import { Link } from 'react-router-dom'
import { buttonClass } from '@app/components/ui'

export function NotFoundPage() {
  return (
    <div className="flex min-h-[60dvh] flex-col items-center justify-center gap-3 text-center">
      <p className="text-6xl font-bold text-primary-600">404</p>
      <p className="text-lg font-semibold text-fg">This page could not be found</p>
      <Link to="/" className={buttonClass('primary', 'md')}>Back to the dashboard</Link>
    </div>
  )
}
