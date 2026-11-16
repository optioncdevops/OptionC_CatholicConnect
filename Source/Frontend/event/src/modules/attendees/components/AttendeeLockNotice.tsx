import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface AttendeeLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
}

/** Why the attendees of the event are read only: the event is Completed. Nothing otherwise. */
export function AttendeeLockNotice({ pageTitle, isCompleted }: AttendeeLockNoticeProps) {
  //#region Render
  return (
    <Show when={isCompleted}>
      <Alert tone="warning" title={pageTitle}>This event is completed: its attendees can be viewed but not changed.</Alert>
    </Show>
  )
  //#endregion
}
