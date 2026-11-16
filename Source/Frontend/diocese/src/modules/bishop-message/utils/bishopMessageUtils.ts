import type { BishopMessage, BishopMessageFormValues, BishopMessageInput } from '../types/BishopMessage.types'

/** The page title and toast title of the Bishop's Message screen. */
export const BISHOP_MESSAGE_TITLE = "Bishop's Message"

/** The route of the Bishop's Message screen (also the menu route that carries the feature right). */
export const BISHOP_MESSAGE_PATH = '/bishop-message'

/** Fills the form from the API record. */
export const toBishopMessageFormValues = (message: BishopMessage): BishopMessageFormValues => ({ message: message.message })

/** The body of a save call: the text trimmed. */
export const toBishopMessageInput = (values: BishopMessageFormValues): BishopMessageInput => ({ message: values.message.trim() })
