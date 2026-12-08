import { env } from '@app/config/env'

/**
 * `sessionStorage` keys read by the CFR App Switcher widget (the script CFR serves, loaded by `AppSwitcherSlot`).
 * The widget depends on these EXACT, unprefixed names: do not rename them or add a prefix.
 * `cfrCurrentProductId` holds the product id of this app in CFR, so the widget does not offer the current app.
 */
export const CFR_WIDGET_KEYS = Object.freeze({
  userId: 'cfrUserId',
  email: 'cfrEmail',
  launchToken: 'cfrLaunchToken',
  currentProductId: 'cfrCurrentProductId',
} as const)

/** What a CFR launch gives the widget (the `cfr*` fields of the launch answer of the API). */
export interface CfrSession {
  cfrUserId: string
  cfrEmail: string
  cfrLaunchToken: string
  cfrProductId: string
}

const listeners = new Set<() => void>()

const notify = () => {
  listeners.forEach((listener) => { listener() })
}

const read = (key: string): string | null => {
  try {
    return globalThis.sessionStorage.getItem(key)
  } catch {
    return null
  }
}

/** Stores the four widget values for this tab (storage may be blocked: the icon then simply does not show). */
export const saveCfrSession = (session: CfrSession) => {
  try {
    globalThis.sessionStorage.setItem(CFR_WIDGET_KEYS.userId, session.cfrUserId)
    globalThis.sessionStorage.setItem(CFR_WIDGET_KEYS.email, session.cfrEmail)
    globalThis.sessionStorage.setItem(CFR_WIDGET_KEYS.launchToken, session.cfrLaunchToken)
    globalThis.sessionStorage.setItem(CFR_WIDGET_KEYS.currentProductId, session.cfrProductId)
  } catch {
    /* storage may be blocked */
  }
  notify()
}

/** Removes the four widget values. */
export const clearCfrSession = () => {
  try {
    Object.values(CFR_WIDGET_KEYS).forEach((key) => { globalThis.sessionStorage.removeItem(key) })
  } catch {
    /* storage may be blocked */
  }
  notify()
}

/** True only for a session that came from a CFR launch: the widget needs both the CFR user id and the launch token. */
export const hasCfrSession = (): boolean => Boolean(read(CFR_WIDGET_KEYS.userId)) && Boolean(read(CFR_WIDGET_KEYS.launchToken))

/** Calls `listener` whenever the CFR values are saved or cleared. Returns the unsubscribe function. */
export const subscribeToCfrSession = (listener: () => void): (() => void) => {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

/**
 * The CFR login page a person goes back to when the session ends, or `undefined` for a session that did not start in CFR (they use this
 * app's own sign-in). Call it BEFORE the session is cleared: clearing removes the CFR user id this check reads.
 */
export const getCfrSignOutTarget = (): string | undefined => (read(CFR_WIDGET_KEYS.userId) ? env.cfrLoginUrl : undefined)
