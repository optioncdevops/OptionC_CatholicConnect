import { appConfig } from '@app/config/app.config'
import logoIcon from '@assets/brand/logo-icon.png'
import { cn } from '@app/utilities/cn'

const SIZE = {
  md: { icon: 'h-10', name: 'text-lg' },
  lg: { icon: 'h-20', name: 'text-4xl' },
} as const

/** The Catholic Manager logo: the church mark (transparent image) and the name as live text, so it follows the theme in light and dark and the heading font. */
export function BrandLogo({ size = 'md', tagline = false, className }: { size?: keyof typeof SIZE; tagline?: boolean; className?: string }) {
  const [first, ...rest] = appConfig.appName.split(' ')
  return (
    <span className={cn('inline-flex items-center gap-3', className)}>
      <span className="flex shrink-0 rounded-xl dark:bg-white dark:p-1 dark:shadow-card">
        <img src={logoIcon} alt="" className={cn('w-auto', SIZE[size].icon)} />
      </span>
      <span className="flex flex-col leading-none">
        <span className={cn('font-heading font-bold tracking-tight text-fg', SIZE[size].name)}>
          {first} <span className="text-primary-700 dark:text-primary-300">{rest.join(' ')}</span>
        </span>
        {tagline && <span className="mt-2 text-xs font-semibold tracking-[0.3em] text-fg-muted uppercase">Diocese <span className="text-gold-500">&bull;</span> Parish <span className="text-gold-500">&bull;</span> People</span>}
      </span>
    </span>
  )
}
