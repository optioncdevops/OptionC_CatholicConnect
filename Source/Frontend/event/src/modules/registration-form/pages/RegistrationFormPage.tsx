import { ArrowLeftRight, Ticket } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, PageSpinner, Tabs, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand } from '@modules/event-context'
import { useRegistrationForm, useRegistrationSettings } from '../hooks/useRegistration'
import type { RegistrationTab } from '../types/Registration.types'
import { REGISTRATION_TABS, eventIdFromQuery, ticketsLink } from '../utils/registrationUtils'
import { RegistrationEventPicker } from './partials/RegistrationEventPicker'
import { RegistrationFormEditor } from './partials/RegistrationFormEditor'
import { RegistrationLockNotice } from './partials/RegistrationLockNotice'
import { RegistrationSettingsForm } from './partials/RegistrationSettingsForm'

const PAGE_TITLE = 'Registration Form'

/**
 * Registration Form (feature 5, menu path `/registration-form`): the registration form (custom questions) and the registration settings of one
 * event, as two tabs. The event comes from the address (`/registration-form?eventId=12`); without it the page shows the event picker. Save and the
 * question controls show only with Write, for an event that is not Completed; the form also needs the Registration Form module of the event on.
 * Both tabs are loaded and mounted together (the inactive one is only hidden), so a question typed on one tab survives a visit to the other.
 */
export default function RegistrationFormPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const navigate = useNavigate()
  const access = useFeatureAccess('/registration-form')
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const tab: RegistrationTab = params.get('section') === 'settings' ? 'settings' : 'form'
  const form = useRegistrationForm(eventId)
  const settings = useRegistrationSettings(eventId)
  //#endregion

  //#region Functions
  const active = tab === 'form' ? form : settings
  const canChangeForm = access.canWrite && form.data !== undefined && !form.data.isCompleted && form.data.isModuleEnabled
  const canChangeSettings = access.canWrite && settings.data !== undefined && !settings.data.isCompleted
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setParams({ eventId: String(id) })
  }

  /** The section is in the address (`?eventId=12&section=settings`), so a refresh and the back button keep the place. */
  const changeTab = (next: RegistrationTab) => {
    if (eventId !== undefined) setParams(next === 'form' ? { eventId: String(eventId) } : { eventId: String(eventId), section: next })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <>
              <Button id="btnOpenEventTickets" variant="outline" startIcon={<Icon as={Ticket} />} onClick={() => { if (eventId !== undefined) void navigate(ticketsLink(eventId)) }}>Tickets</Button>
              <Button id="btnChooseAnotherEvent" variant="outline" startIcon={<Icon as={ArrowLeftRight} />} onClick={() => { setParams({}) }}>Choose Another Event</Button>
            </>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <RegistrationEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={form.data ?? settings.data}>
          <EventBand id="txtRegistrationEventName" eventId={eventId} name={form.data?.eventName ?? settings.data?.eventName} />
        </Show>
        <Tabs id="tabsRegistration" items={[...REGISTRATION_TABS]} value={tab} onChange={changeTab} />
        <Show when={settings.data?.isRegistrationEnabled === false}>
          <Alert tone="warning" title={PAGE_TITLE}>
            <Stack gap={2}>
              <Text>Registration is turned off, so the public event page cannot take bookings yet.</Text>
              <Row><Button id="btnOpenRegistrationSettings" variant="outline" size="sm" onClick={() => { changeTab('settings') }}>Open Registration Settings</Button></Row>
            </Stack>
          </Alert>
        </Show>
        <Show when={active.isLoading}>
          <PageSpinner />
        </Show>
        <Show when={active.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(active.error)}</Alert>
        </Show>
        {eventId !== undefined && form.data && (
          <Stack gap={6} hidden={tab !== 'form'}>
            <RegistrationLockNotice pageTitle={PAGE_TITLE} isCompleted={form.data.isCompleted} isModuleEnabled={form.data.isModuleEnabled} hasRegistrations={form.data.hasRegistrations} />
            <RegistrationFormEditor key={`${String(eventId)}-${String(form.dataUpdatedAt)}`} eventId={eventId} form={form.data} canChange={canChangeForm} pageTitle={PAGE_TITLE} active={tab === 'form'} />
          </Stack>
        )}
        {eventId !== undefined && settings.data && (
          <Stack gap={6} hidden={tab !== 'settings'}>
            <RegistrationLockNotice pageTitle={PAGE_TITLE} isCompleted={settings.data.isCompleted} isModuleEnabled />
            <RegistrationSettingsForm key={`${String(eventId)}-${String(settings.dataUpdatedAt)}`} eventId={eventId} settings={settings.data} canChange={canChangeSettings} pageTitle={PAGE_TITLE} active={tab === 'settings'} />
          </Stack>
        )}
      </Show>
    </Stack>
  )
  //#endregion
}
