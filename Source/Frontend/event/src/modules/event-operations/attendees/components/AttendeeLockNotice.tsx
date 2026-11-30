import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface AttendeeLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The signed-in role has Read Only access to the page (the buttons that change data are hidden). */
  isReadOnly?: boolean
}

/** Why the attendees of the event are read only: the event is Completed, or the role may only read. Nothing otherwise. */
export function AttendeeLockNotice({ pageTitle, isCompleted, isReadOnly = false }: AttendeeLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its attendees can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && isReadOnly}>
        <Alert tone="info" title={pageTitle}>Your role has read-only access, so the buttons that add, import, edit or delete attendees are hidden.</Alert>
      </Show>
    </>
  )
  //#endregion
}
