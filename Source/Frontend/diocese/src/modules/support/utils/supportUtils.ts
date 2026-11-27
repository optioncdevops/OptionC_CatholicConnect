import type { SupportMessageFormValues, SupportMessageInput } from '../types/Support.types'

/** The page title of the Support page (the title of its toasts). */
export const SUPPORT_TITLE = 'Support'

/** The route of the Support page (menu feature 57) and the page Cancel returns to. */
export const SUPPORT_PATHS = Object.freeze({ support: '/support', home: '/' } as const)

/** An empty support form. */
export const emptySupportMessage = (): SupportMessageFormValues => ({ subject: '', message: '' })

/** The body of the legacy send from the form, the texts trimmed. */
export const toSupportMessageInput = (values: SupportMessageFormValues): SupportMessageInput => ({ subject: values.subject.trim(), message: values.message.trim() })
