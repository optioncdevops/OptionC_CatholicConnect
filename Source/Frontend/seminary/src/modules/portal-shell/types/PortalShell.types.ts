export type { NotificationEntry, NotificationList, PrototypeAccount, SeminaryChoice, SignInAnswer } from '@prototype'

/** A menu that is built in a later phase of the prototype: the phase that builds it. */
export interface PendingPage {
  path: string
  phase: number
  /** What the page will hold, shown under "Coming In Phase N". */
  summary: string
}
