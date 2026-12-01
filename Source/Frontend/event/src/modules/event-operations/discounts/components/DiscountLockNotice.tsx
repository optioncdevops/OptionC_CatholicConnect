import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface DiscountLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The Discounts module is on in the Event Settings of the event (off: the API refuses every write). */
  isModuleEnabled: boolean
}

/** Why the discounts of the event are read only: the event is Completed, or the Discounts module is switched off for it. Nothing when neither. */
export function DiscountLockNotice({ pageTitle, isCompleted, isModuleEnabled }: DiscountLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its discounts can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && !isModuleEnabled}>
        <Alert tone="warning" title={pageTitle}>The Discounts module is switched off for this event in Event Settings: its discounts can be viewed but not changed.</Alert>
      </Show>
    </>
  )
  //#endregion
}
