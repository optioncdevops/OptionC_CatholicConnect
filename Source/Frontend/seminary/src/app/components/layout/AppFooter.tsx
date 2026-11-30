import { appConfig } from '@app/config/app.config'
import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'

/** Footer of every page: the copyright, and the support links (Privacy, Terms, Accessibility, Help) of `appConfig.supportLinks` when there are any. */
export function AppFooter({ className }: { className?: string }) {
  return (
    <footer className={cn('flex flex-col items-center gap-2 px-3 py-2.5 text-sm text-fg-muted sm:flex-row sm:justify-between sm:px-4 lg:px-4', className)}>
      <p>&copy; {new Date().getFullYear()} {appConfig.appName}. All rights reserved.</p>
      {appConfig.supportLinks.length > 0 && (
        <nav aria-label="Support" className="flex flex-wrap justify-center gap-x-6 gap-y-1">
          {appConfig.supportLinks.map((link) => (
            <a key={link.label} id={`lnkFooter${toPascalCase(link.label)}`} href={link.href} className="rounded-sm font-medium underline-offset-4 hover:text-fg hover:underline">{link.label}</a>
          ))}
        </nav>
      )}
    </footer>
  )
}
