import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface LiveStreamLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The event is online; an event that is not online cannot have live streams (the API refuses every write). */
  isOnline: boolean
}

/** Why the live streams of the event are read only: the event is Completed, or it is not an online event. Nothing when neither. */
export function LiveStreamLockNotice({ pageTitle, isCompleted, isOnline }: LiveStreamLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its live streams can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && !isOnline}>
        <Alert tone="warning" title={pageTitle}>Live streaming is only available for online events: this event is not an online event.</Alert>
      </Show>
    </>
  )
  //#endregion
}
