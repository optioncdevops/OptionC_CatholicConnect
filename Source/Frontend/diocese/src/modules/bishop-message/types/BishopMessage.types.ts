/** The current Bishop's Message of the diocese (`BishopMessageResult`): plain text, empty when none has been saved yet. */
export interface BishopMessage {
  message: string
}

/** What the Bishop's Message form sends (`BishopMessageDTO`). */
export interface BishopMessageInput {
  message: string
}

/** The values of the Bishop's Message form. */
export interface BishopMessageFormValues {
  message: string
}
