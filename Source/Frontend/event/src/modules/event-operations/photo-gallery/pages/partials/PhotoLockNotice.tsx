import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface PhotoLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The Photo Gallery module is on in the Event Settings of the event (off: the API refuses every write). */
  isModuleEnabled: boolean
}

/** Why the photos of the event are read only: the event is Completed, or the Photo Gallery module is switched off for it. Nothing when neither. */
export function PhotoLockNotice({ pageTitle, isCompleted, isModuleEnabled }: PhotoLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its photos can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && !isModuleEnabled}>
        <Alert tone="warning" title={pageTitle}>The Photo Gallery module is switched off for this event in Event Settings: its photos can be viewed but not changed.</Alert>
      </Show>
    </>
  )
  //#endregion
}
