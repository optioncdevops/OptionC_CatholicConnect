import { useCallback, useState, type ReactNode } from 'react'
import { Repeat, Wallet } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { RadioGroup, Select, toFlatOptions } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { MyGivingFilterValues, RecurringGiving } from '../types/Giving.types'
import {
  DEFAULT_MY_GIVING_FILTER, DONOR_TYPE_OPTIONS, GIVING_PATHS, ONLINE_FILTER_OPTIONS, STATUS_GROUP_OPTIONS, donationTypeOptions,
} from '../utils/givingUtils'
import { allowedDonationTypes, statusFilterApplies } from '../validators/Giving.validator'
import { RecurringGivingTable } from './partials/RecurringGivingTable'
import { SingleGivingTable } from './partials/SingleGivingTable'
import { StopRecurringModal } from './partials/StopRecurringModal'

const PAGE_TITLE = 'My Giving'

type GivingTab = 'single' | 'recurring'

const TABS: { key: GivingTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'single', id: 'tabSingleTransaction', label: 'Single Transaction', icon: <Icon as={Wallet} /> },
  { key: 'recurring', id: 'tabRecurringTransaction', label: 'Recurring Transaction', icon: <Icon as={Repeat} /> },
]

/**
 * My Giving (`/my-giving`, Donor; legacy `my-giving`): tabs Single Transaction (online one-time and in-hand donations, with the filters Is
 * Online Donation, Donation Type and Payment Status of the legacy page and the total) and Recurring Transaction (the active and the inactive
 * schedules, each expanding to its instalments; an active one has Edit, which opens Make Donation in edit mode, and Stop, which opens the Stop
 * Recurring dialog). Donor Type (Individual or Group) applies to both tabs. Every list is paged, sorted and searched on the server; a filter
 * change starts the tables again on page one.
 */
export default function MyGivingPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(GIVING_PATHS.myGiving)
  //#endregion

  //#region States
  const [tab, setTab] = useState<GivingTab>('single')
  const [filter, setFilter] = useState<MyGivingFilterValues>(DEFAULT_MY_GIVING_FILTER)
  const [toStop, setToStop] = useState<RecurringGiving | null>(null)
  /** A new filter remounts the tables, so they start on page one with their default sort. */
  const tableKey = `${filter.donorTypeId}-${filter.isOnline}-${filter.donationTypeId}-${filter.statusGroupId}`
  const statusEnabled = statusFilterApplies(filter.donationTypeId)
  //#endregion

  //#region Handlers
  const handleOnline = (isOnline: string) => {
    setFilter((current) => ({ ...current, isOnline, donationTypeId: allowedDonationTypes(isOnline).includes(current.donationTypeId) ? current.donationTypeId : '' }))
  }

  const handleDonationType = (donationTypeId: string) => {
    setFilter((current) => ({ ...current, donationTypeId, statusGroupId: statusFilterApplies(donationTypeId) ? current.statusGroupId : '' }))
  }

  const handleEdit = useCallback((row: RecurringGiving) => { void navigate(GIVING_PATHS.donation, { state: { scheduleId: row.scheduleId } }) }, [navigate])

  const handleStop = useCallback((row: RecurringGiving) => { setToStop(row) }, [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <ButtonNavbar id="navMyGiving" ariaLabel="Choose Transaction Type" items={TABS} value={tab} onChange={setTab} />
      <FilterBar>
        <RadioGroup
          name="rdoDonorType"
          label="Donor Type"
          direction="horizontal"
          options={toFlatOptions(DONOR_TYPE_OPTIONS)}
          value={filter.donorTypeId}
          onValueChange={(donorTypeId) => { setFilter((current) => ({ ...current, donorTypeId })) }}
        />
        <Show when={tab === 'single'}>
          <Select
            id="filterIsOnlineDonation"
            label="Is Online Donation"
            placeholder="All"
            options={ONLINE_FILTER_OPTIONS}
            searchable={false}
            value={filter.isOnline}
            onChange={(value) => { handleOnline(value ?? '') }}
          />
          <Select
            id="filterDonationType"
            label="Donation Type"
            placeholder="All"
            options={donationTypeOptions(filter.isOnline)}
            searchable={false}
            value={filter.donationTypeId}
            onChange={(value) => { handleDonationType(value ?? '') }}
          />
          <Select
            id="filterPaymentStatus"
            label="Payment Status"
            placeholder="All"
            options={STATUS_GROUP_OPTIONS}
            searchable={false}
            disabled={!statusEnabled}
            value={filter.statusGroupId}
            onChange={(value) => { setFilter((current) => ({ ...current, statusGroupId: value ?? '' })) }}
          />
        </Show>
      </FilterBar>
      <Show when={tab === 'single'}>
        <SingleGivingTable key={tableKey} filter={filter} pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={tab === 'recurring'}>
        <RecurringGivingTable key={`active-${filter.donorTypeId}`} donorTypeId={filter.donorTypeId} isActive pageTitle={PAGE_TITLE} canWrite={access.canWrite} onEdit={handleEdit} onStop={handleStop} />
        <RecurringGivingTable key={`inactive-${filter.donorTypeId}`} donorTypeId={filter.donorTypeId} isActive={false} pageTitle={PAGE_TITLE} canWrite={access.canWrite} onEdit={handleEdit} onStop={handleStop} />
      </Show>
      <StopRecurringModal schedule={toStop} pageTitle={PAGE_TITLE} onClose={() => { setToStop(null) }} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
