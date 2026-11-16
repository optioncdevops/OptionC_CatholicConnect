import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface TicketLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The Registration Form module is on in the Event Settings of the event (off: the API refuses every write to its tickets). */
  isModuleEnabled: boolean
}

/** Why the tickets of the event are read only: the event is Completed, or the Registration Form module is switched off for it. Nothing when neither. */
export function TicketLockNotice({ pageTitle, isCompleted, isModuleEnabled }: TicketLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its tickets can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && !isModuleEnabled}>
        <Alert tone="warning" title={pageTitle}>The Registration Form module is switched off for this event in Event Settings: its tickets can be viewed but not changed.</Alert>
      </Show>
    </>
  )
  //#endregion
}
