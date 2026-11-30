import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface InKindLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The In-Kind Gifts module is on in the Event Settings of the event (off: the API refuses every write). */
  isModuleEnabled: boolean
}

/** Why the in-kind items of the event are read only: the event is Completed, or the In-Kind Gifts module is switched off for it. Nothing when neither. */
export function InKindLockNotice({ pageTitle, isCompleted, isModuleEnabled }: InKindLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its in-kind items and gifts can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && !isModuleEnabled}>
        <Alert tone="warning" title={pageTitle}>The In-Kind Gifts module is switched off for this event in Event Settings: its items and gifts can be viewed but not changed.</Alert>
      </Show>
    </>
  )
  //#endregion
}
