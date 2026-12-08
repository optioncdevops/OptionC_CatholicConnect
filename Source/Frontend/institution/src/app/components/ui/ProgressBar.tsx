import { cn } from '@app/utilities/cn'

export interface ProgressBarProps {
  value: number
  max?: number
  label?: string
  tone?: 'primary' | 'success' | 'warning' | 'danger'
  showValue?: boolean
}

const TONE = { primary: 'bg-primary-600', success: 'bg-success-600', warning: 'bg-warning-500', danger: 'bg-danger-600' }

export function ProgressBar({ value, max = 100, label, tone = 'primary', showValue }: ProgressBarProps) {
  const pct = Math.min(100, Math.max(0, (value / max) * 100))
  return (
    <div className="space-y-1">
      {(label || showValue) && (
        <div className="flex justify-between text-xs text-fg-muted">
          <span>{label}</span>
          {showValue && <span>{Math.round(pct)}%</span>}
        </div>
      )}
      <div role="progressbar" aria-valuenow={Math.round(pct)} aria-valuemin={0} aria-valuemax={100} aria-label={label} className="h-2 overflow-hidden rounded-full bg-surface-muted">
        <div className={cn('h-full rounded-full transition-[width] duration-500', TONE[tone])} style={{ width: `${pct}%` }} />
      </div>
    </div>
  )
}
