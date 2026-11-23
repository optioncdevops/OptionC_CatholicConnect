import { useEffect, useSyncExternalStore } from 'react'
import { env } from '@app/config/env'
import { hasCfrSession, subscribeToCfrSession } from '@app/utilities/cfrSession'
import { cn } from '@app/utilities/cn'

const SLOT_ID = 'cfr-app-switcher-slot'
const SCRIPT_ID = 'cfr-app-switcher-script'

/** The widget draws its own gray tile inside this slot; it is kept (invisible, full size) so it still receives the click, and the nine dots below are the icon. */
const HIDE_WIDGET_TILE = '[&_.cfrsw-wrap]:absolute! [&_.cfrsw-wrap]:inset-0! [&_.cfrsw-wrap]:m-0! [&_.cfrsw-wrap]:size-full! [&_.cfrsw-wrap]:opacity-0!'

/**
 * The switch-app icon of the header: the mount point of the CFR App Switcher widget.
 * Shown only for a session that came from the CFR app hub (`hasCfrSession`) in an app that has the widget script configured
 * (`VITE_CFR_APP_SWITCHER_SCRIPT_URL`); otherwise it renders nothing. The script is added after the slot is in the page, because the widget looks
 * for the element `cfr-app-switcher-slot` when it loads (without it, it would draw a floating button in a corner).
 */
export function AppSwitcherSlot() {
  const isCfrSession = useSyncExternalStore(subscribeToCfrSession, hasCfrSession)
  const scriptUrl = env.cfrSwitcherScriptUrl
  const visible = isCfrSession && scriptUrl.length > 0

  useEffect(() => {
    if (!visible || document.getElementById(SCRIPT_ID)) return
    const script = document.createElement('script')
    script.id = SCRIPT_ID
    script.src = scriptUrl
    script.async = true
    document.body.appendChild(script)
  }, [visible, scriptUrl])

  if (!visible) return null

  return (
    <div
      id={SLOT_ID}
      className={cn(
        'relative size-9 shrink-0 overflow-hidden rounded-md text-fg-muted hover:bg-surface-muted hover:text-fg',
        'focus-within:outline-none focus-within:ring-2 focus-within:ring-primary-500',
        HIDE_WIDGET_TILE,
      )}
    >
      <span aria-hidden className="pointer-events-none absolute inset-0 z-10 flex items-center justify-center">
        <span className="grid grid-cols-3 gap-0.5">
          {Array.from({ length: 9 }, (_, index) => (
            <span key={index} className="size-1 rounded-full bg-current" />
          ))}
        </span>
      </span>
    </div>
  )
}
