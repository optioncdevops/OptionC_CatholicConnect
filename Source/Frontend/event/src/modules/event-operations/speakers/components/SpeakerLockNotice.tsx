import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface SpeakerLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The Speakers module is on in the Event Settings of the event (off: the API refuses every write). */
  isModuleEnabled: boolean
}

/** Why the speakers of the event are read only: the event is Completed, or the Speakers module is switched off for it. Nothing when neither. */
export function SpeakerLockNotice({ pageTitle, isCompleted, isModuleEnabled }: SpeakerLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its speakers can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && !isModuleEnabled}>
        <Alert tone="warning" title={pageTitle}>The Speakers module is switched off for this event in Event Settings: its speakers can be viewed but not changed.</Alert>
      </Show>
    </>
  )
  //#endregion
}
