import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface RegistrationLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The Registration Form module is on in the Event Settings of the event (off: the API refuses every write to the form). The settings have no switch: pass true. */
  isModuleEnabled: boolean
}

/** Why the registration form or settings of the event are read only: the event is Completed, or the Registration Form module is switched off. Nothing when neither. */
export function RegistrationLockNotice({ pageTitle, isCompleted, isModuleEnabled }: RegistrationLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its registration can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && !isModuleEnabled}>
        <Alert tone="warning" title={pageTitle}>The Registration Form module is switched off for this event in Event Settings: its form can be viewed but not changed.</Alert>
      </Show>
    </>
  )
  //#endregion
}
