import { Show } from '@app/components/layout'
import { Alert, Button } from '@app/components/ui'

export interface TicketLockNoticeProps {
  /** The title of the page: the title of the notice. */
  pageTitle: string
  /** The event is Completed (the API refuses every write). */
  isCompleted: boolean
  /** The Registration Form module is on in the Event Settings of the event (off: the API refuses every write to its tickets). */
  isModuleEnabled: boolean
  /** False when registration is switched off for the event: tickets can be added but nobody can book them yet. */
  isRegistrationOpen?: boolean | undefined
  /** Opens the registration settings of the event, where the switch is. */
  onOpenRegistration?: () => void
}

/** Why the tickets of the event are read only: the event is Completed, or the Registration Form module is switched off for it. Nothing when neither. */
export function TicketLockNotice({ pageTitle, isCompleted, isModuleEnabled, isRegistrationOpen, onOpenRegistration }: TicketLockNoticeProps) {
  //#region Render
  return (
    <>
      <Show when={isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its tickets can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && !isModuleEnabled}>
        <Alert tone="warning" title={pageTitle}>The Registration Form module is switched off for this event in Event Settings: its tickets can be viewed but not changed.</Alert>
      </Show>
      <Show when={!isCompleted && isModuleEnabled && isRegistrationOpen === false}>
        <Alert tone="warning" title={pageTitle}>
          Registration is turned off for this event, so these tickets cannot be booked yet.
          <Show when={onOpenRegistration}>
            <Button id="btnOpenRegistrationSettings" variant="outline" size="sm" onClick={onOpenRegistration}>Open Registration Settings</Button>
          </Show>
        </Alert>
      </Show>
    </>
  )
  //#endregion
}
