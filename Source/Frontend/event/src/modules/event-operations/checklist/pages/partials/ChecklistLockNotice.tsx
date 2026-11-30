import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface ChecklistLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The Checklist module is on in the Event Settings of the event (off: the API refuses every write). */
  isModuleEnabled: boolean
}

/** Why the checklist of the event is read only: the event is Completed, or the Checklist module is switched off for it. Nothing when neither. */
export function ChecklistLockNotice({ pageTitle, isCompleted, isModuleEnabled }: ChecklistLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its checklist can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && !isModuleEnabled}>
        <Alert tone="warning" title={pageTitle}>The Checklist module is switched off for this event in Event Settings: its checklist can be viewed but not changed.</Alert>
      </Show>
    </>
  )
  //#endregion
}
