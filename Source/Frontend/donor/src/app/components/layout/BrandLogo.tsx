import { appConfig } from '@app/config/app.config'
import logoFull from '@assets/brand/logo-full.webp'
import logoIcon from '@assets/brand/logo-icon.webp'
import { cn } from '@app/utilities/cn'

const SIZE = {
  md: { icon: 'h-10', name: 'text-lg' },
  lg: { icon: 'h-20', name: 'text-4xl' },
} as const

/** The EventGive logo. Size `lg` is the full logo image (mark, name and tagline, for the sign-in page); size `md` is the mark with the name as live text, so it follows the theme in light and dark and the heading font. */
export function BrandLogo({ size = 'md', className, iconOnly = false }: { size?: keyof typeof SIZE; className?: string; iconOnly?: boolean }) {
  if (size === 'lg') return <img src={logoFull} alt={appConfig.appName} className={cn('h-auto w-full rounded-lg bg-white', className)} />
  const [first, ...rest] = appConfig.appName.match(/[A-Z][a-z]*/g) ?? [appConfig.appName]
  return (
    <span className={cn('inline-flex items-center gap-3', className)}>
      <img src={logoIcon} alt="" className={cn('w-auto shrink-0', SIZE[size].icon)} />
      {!iconOnly && <span className="flex flex-col leading-none whitespace-nowrap">
        <span className={cn('font-heading font-bold tracking-tight text-fg', SIZE[size].name)}>
          {first}<span className="text-primary-700 dark:text-primary-300">{rest.join('')}</span>
        </span>
      </span>}
    </span>
  )
}
