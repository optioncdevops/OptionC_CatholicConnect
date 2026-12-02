import { useCallback, useState, type ReactNode } from 'react'
import { HeartHandshake, ListChecks } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, ButtonNavbar, Icon } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { usePledgeEvents } from '../hooks/usePledges'
import type { Pledge } from '../types/Pledge.types'
import { DONOR_TYPE_OPTIONS, PLEDGE_PATHS, eventOptions, toConfirmRouteState, toListFilter } from '../utils/pledgeUtils'
import { DONOR_TYPE_IDS } from '../validators/Pledge.validator'
import { PledgeStatusTable } from './partials/PledgeStatusTable'
import { PledgesTable } from './partials/PledgesTable'

const PAGE_TITLE = 'Pledges'

type PledgeTab = 'pledges' | 'status'

const TABS: { key: PledgeTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'pledges', id: 'tabPledges', label: 'Pledges', icon: <Icon as={HeartHandshake} /> },
  { key: 'status', id: 'tabPledgeStatus', label: 'Pledge Status', icon: <Icon as={ListChecks} /> },
]

/**
 * Pledges (`/pledges`, Admin; legacy pledge list): two tabs over the organisation's events (deleted ones included). Pledges lists the open item
 * pledges and the money pledges of one donor type (Individual by default), each item pledge opening Confirm Donation; Pledge Status lists per
 * item the committed, received and still expected quantities. The Event filter serves both tabs; a filter or tab change starts on page one.
 */
export default function PledgeListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const events = usePledgeEvents()
  //#endregion

  //#region States
  const [tab, setTab] = useState<PledgeTab>('pledges')
  const [eventId, setEventId] = useState('')
  const [donorTypeId, setDonorTypeId] = useState<string>(DONOR_TYPE_IDS.individual)
  /** A new filter remounts the table, so it starts on page one with its default sort. */
  const tableKey = `${tab}-${eventId}-${donorTypeId}`
  //#endregion

  //#region Handlers
  const handleConfirm = useCallback((row: Pledge) => { void navigate(PLEDGE_PATHS.confirm, { state: toConfirmRouteState(row) }) }, [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <Show when={events.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(events.error)}</Alert>
      </Show>
      <ButtonNavbar id="navPledges" ariaLabel="Choose View" items={TABS} value={tab} onChange={setTab} />
      <FilterBar>
        <Select
          id="filterEvent"
          label="Event"
          placeholder="All"
          options={eventOptions(events.data ?? [])}
          value={eventId}
          onChange={(value) => { setEventId(value ?? '') }}
        />
        <Show when={tab === 'pledges'}>
          <Select
            id="filterDonorType"
            label="Donor Type"
            options={DONOR_TYPE_OPTIONS}
            searchable={false}
            clearable={false}
            value={donorTypeId}
            onChange={(value) => { setDonorTypeId(value ?? '') }}
          />
        </Show>
      </FilterBar>
      <Show when={tab === 'pledges'}>
        <PledgesTable key={tableKey} filter={toListFilter(eventId, donorTypeId)} pageTitle={PAGE_TITLE} onConfirm={handleConfirm} />
      </Show>
      <Show when={tab === 'status'}>
        <PledgeStatusTable key={tableKey} eventId={toPositiveInt(eventId)} pageTitle={PAGE_TITLE} />
      </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
