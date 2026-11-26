import { ArrowLeftRight } from '@app/components/icons/fontAwesome'
import { useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, PageSpinner, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useEventSetting } from '../hooks/useEventSettings'
import { eventIdFromQuery } from '../utils/eventSettingUtils'
import { EventPicker } from './partials/EventPicker'
import { EventSettingForm } from './partials/EventSettingForm'
import { EventMoreMenu } from '@modules/event-context'

const PAGE_TITLE = 'Event Settings'

/**
 * Event Settings: the nine module switches of one event. The event comes from the address (`/event-settings?eventId=12`); without it the page
 * shows the event picker (searched on the server). A Read Only role sees the switches without Save.
 */
export default function EventSettingPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/event-settings')
  const eventId = eventIdFromQuery(params.get('eventId'))
  const setting = useEventSetting(eventId)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuEventSettingMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
          </Show>
        }
      />
      <PagePanel>
      <Show when={eventId === undefined}>
        <EventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      </Show>
      <Show when={eventId !== undefined && setting.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={eventId !== undefined && setting.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(setting.error)}</Alert>
      </Show>
      {eventId !== undefined && setting.data && <EventSettingForm key={eventId} eventId={eventId} detail={setting.data} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
