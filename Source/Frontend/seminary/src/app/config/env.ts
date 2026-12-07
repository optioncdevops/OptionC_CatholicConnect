import { z } from 'zod'
import { withoutTrailingSlash } from '@app/utilities/valueConvert'

/**
 * Typed, validated runtime environment. The only place that reads `import.meta.env`.
 * The environment is the Vite mode (`vite --mode pilot`, `.env.pilot`). Env values are public (compiled into the bundle): no secrets.
 */
export const APP_ENVIRONMENTS = ['Development', 'Staging', 'Pilot', 'Live'] as const
export type AppEnvironment = (typeof APP_ENVIRONMENTS)[number]

const schema = z.object({
  VITE_API_BASE_URL: z.string().trim().min(1).default('http://localhost:5080'),
  /** Where linked documents are opened: the gateway prefix of the Seminary API plus its `/files` path (`{gateway}/seminary/files`). A link is `{this}/{relativePath}?token=...`, answered only while its signed token is valid. */
  VITE_DOC_BASE_URL: z.string().trim().min(1).default('http://localhost:5080/seminary/files'),
  /** Origin of the public participant portal, for the Preview button of a page that has one (`appConfig.pagePreview`); empty = no Preview button. */
  VITE_PUBLIC_PORTAL_URL: z.string().trim().default(''),
  /** CFR App Switcher widget script (served by CFR). Empty = no switch-app icon: only an app that is launched from the CFR app hub sets it. */
  VITE_CFR_APP_SWITCHER_SCRIPT_URL: z.string().trim().default(''),
  /** CFR login page a person returns to on sign-out; empty = `/login` on the origin of the widget script. */
  VITE_CFR_LOGIN_URL: z.string().trim().default(''),
  /** Catholic Content daily widget script (Saint of the Day, readings, prayer), served by Catholic Content for one environment. Empty = no widget. */
  VITE_CATHOLIC_CONTENT_WIDGET_SCRIPT_URL: z.string().trim().default(''),
  /** The widget key (`ccw_` + 24 letters and digits) made at Manage > Embeddable Widget in Catholic Content; public by design. Empty = no widget. */
  VITE_CATHOLIC_CONTENT_WIDGET_KEY: z.string().trim().default(''),
})

const parsed = schema.safeParse(import.meta.env)
if (!parsed.success) throw new Error(`Invalid environment configuration: ${z.prettifyError(parsed.error)}`)

/** The CFR login page: the explicit value, else `/login` on the origin of the widget script, else `undefined` (the app's own sign-in is used). */
const resolveCfrLoginUrl = (explicit: string, scriptUrl: string): string | undefined => {
  if (explicit) return explicit
  if (!scriptUrl) return undefined
  try {
    return new URL('/login', new URL(scriptUrl).origin).toString()
  } catch {
    return undefined
  }
}

const environment = APP_ENVIRONMENTS.find((name) => name.toLowerCase() === import.meta.env.MODE.toLowerCase()) ?? 'Development'

export const env = Object.freeze({
  environment,
  apiBaseUrl: parsed.data.VITE_API_BASE_URL,
  docBaseUrl: withoutTrailingSlash(parsed.data.VITE_DOC_BASE_URL),
  publicPortalUrl: withoutTrailingSlash(parsed.data.VITE_PUBLIC_PORTAL_URL),
  isDev: import.meta.env.DEV,
  cfrSwitcherScriptUrl: parsed.data.VITE_CFR_APP_SWITCHER_SCRIPT_URL,
  cfrLoginUrl: resolveCfrLoginUrl(parsed.data.VITE_CFR_LOGIN_URL, parsed.data.VITE_CFR_APP_SWITCHER_SCRIPT_URL),
  catholicContentWidgetScriptUrl: parsed.data.VITE_CATHOLIC_CONTENT_WIDGET_SCRIPT_URL,
  catholicContentWidgetKey: parsed.data.VITE_CATHOLIC_CONTENT_WIDGET_KEY,
})
