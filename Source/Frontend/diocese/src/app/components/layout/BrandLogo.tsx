import { appConfig } from '@app/config/app.config'
import logoFull from '@assets/brand/logo-full.png'
import logoIcon from '@assets/brand/logo-icon.png'
import { cn } from '@app/utilities/cn'

const SIZE = {
  md: { icon: 'h-11', name: 'text-lg' },
  lg: { icon: 'h-20', name: 'text-4xl' },
} as const

/** The Diocese System logo. Size `lg` is the full logo image (emblem, name and tagline on a transparent background, for the sign-in page; a white tile in dark mode); size `md` is the emblem with the name as live text, so it follows the theme in light and dark and the heading font. */
export function BrandLogo({ size = 'md', className, iconOnly = false }: { size?: keyof typeof SIZE; className?: string; iconOnly?: boolean }) {
  if (size === 'lg') return <img src={logoFull} alt={appConfig.appName} className={cn('h-auto w-full max-w-72 dark:rounded-lg dark:bg-white dark:p-3', className)} />
  const [first, ...rest] = appConfig.appName.split(' ')
  return (
    <span className={cn('inline-flex items-center gap-3', className)}>
      <img src={logoIcon} alt="" className={cn('w-auto shrink-0', SIZE[size].icon)} />
      {!iconOnly && <span className="flex flex-col leading-none whitespace-nowrap">
        <span className={cn('font-heading font-bold tracking-tight text-fg', SIZE[size].name)}>
          {first} <span className="text-primary-700 dark:text-primary-300">{rest.join(' ')}</span>
        </span>
      </span>}
    </span>
  )
}
