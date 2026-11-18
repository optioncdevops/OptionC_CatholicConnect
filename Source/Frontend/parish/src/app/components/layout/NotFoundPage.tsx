import { Link } from 'react-router-dom'
import { buttonClass } from '@app/components/ui'

export function NotFoundPage() {
  return (
    <div className="flex min-h-[60dvh] flex-col items-center justify-center gap-3 text-center">
      <p className="text-6xl font-bold text-primary-600">404</p>
      <p className="text-lg font-semibold text-fg">This Page Could Not Be Found</p>
      <Link id="lnkBackToDashboard" to="/" className={buttonClass('primary', 'md')}>Back To The Dashboard</Link>
    </div>
  )
}
