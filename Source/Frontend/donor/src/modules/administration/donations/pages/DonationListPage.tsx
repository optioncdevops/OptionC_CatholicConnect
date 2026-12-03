import { useCallback, useState, type ReactNode } from 'react'
import { ClipboardCheck, CreditCard, Filter, HandCoins } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { DatePicker, Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, Button, ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { useDonationEvents, useInHandFormData } from '../hooks/useDonations'
import type { DonationFilterValues, DonationListFilter } from '../types/Donation.types'
import {
  DONATION_PATHS, DONOR_TYPE_OPTIONS, EVENT_STATUS_OPTIONS, defaultFilterValues, donorOptions, eventFilterOptions, groupOptions, toListFilter,
} from '../utils/donationUtils'
import { DONATION_MESSAGES, DONOR_TYPE_IDS, isValidDateRange } from '../validators/Donation.validator'
import { ChequesTable } from './partials/ChequesTable'
import { InHandDonationsTable } from './partials/InHandDonationsTable'
import { OnlineDonationsTable } from './partials/OnlineDonationsTable'

const PAGE_TITLE = 'Donation Details'

type DonationTab = 'online' | 'inHand' | 'cheques'

const TABS: { key: DonationTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'online', id: 'tabOnlineCash', label: 'Online Cash', icon: <Icon as={CreditCard} /> },
  { key: 'inHand', id: 'tabInHandCashGifts', label: 'In-Hand Cash/Gifts', icon: <Icon as={HandCoins} /> },
  { key: 'cheques', id: 'tabChecksCleared', label: 'Checks Cleared', icon: <Icon as={ClipboardCheck} /> },
]

/**
 * Donation Details (`/donations`, Admin; legacy `donation-list`): the organisation's donations in three tabs (Online Cash, In-Hand Cash/Gifts,
 * Checks Cleared), each paged and sorted on the server with the total of the whole filter. The filters (event status, donor type, the donor or
 * the group, the event or "Organization", the date range; legacy defaults: individual donors, today) apply when Filter is pressed and stay
 * across the tabs. A donor name opens the single donor view.
 */
export default function DonationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(DONATION_PATHS.list)
  const formData = useInHandFormData()
  const events = useDonationEvents()
  //#endregion

  //#region States
  const today = todayIsoDate()
  const [tab, setTab] = useState<DonationTab>('online')
  const [values, setValues] = useState<DonationFilterValues>(() => defaultFilterValues(today))
  const [applied, setApplied] = useState<DonationListFilter>(() => toListFilter(defaultFilterValues(today)))
  const [version, setVersion] = useState(0)
  const datesValid = isValidDateRange(values.dateFrom, values.dateTo)
  const isGroup = values.donorTypeId === DONOR_TYPE_IDS.group
  const pickerError = formData.error ?? events.error
  /** A new tab or a new Filter press remounts the table, so it starts on page one with its default sort. */
  const tableKey = `${tab}${String(version)}`
  //#endregion

  //#region Handlers
  const change = (patch: Partial<DonationFilterValues>) => { setValues((current) => ({ ...current, ...patch })) }

  const handleDonorType = (donorTypeId: string) => { change({ donorTypeId, donorId: '', groupId: '' }) }

  const handleFilter = () => {
    if (!datesValid) {
      notify.error(PAGE_TITLE, DONATION_MESSAGES.endDateBeforeStart)
      return
    }
    setApplied(toListFilter(values))
    setVersion((current) => current + 1)
  }

  const handleOpenDonor = useCallback((donorId: number) => { void navigate(DONATION_PATHS.donor, { state: { donorId } }) }, [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <Show when={pickerError}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(pickerError)}</Alert>
      </Show>
      <FilterBar actions={<Button id="btnFilterDonations" startIcon={<Icon as={Filter} />} onClick={handleFilter}>Filter</Button>}>
        <Select
          id="filterEventStatus"
          label="Event Status"
          placeholder="All"
          options={EVENT_STATUS_OPTIONS}
          searchable={false}
          value={values.eventStatusId}
          onChange={(value) => { change({ eventStatusId: value ?? '' }) }}
        />
        <Select
          id="filterDonorType"
          label="Donor Type"
          options={DONOR_TYPE_OPTIONS}
          searchable={false}
          clearable={false}
          value={values.donorTypeId}
          onChange={(value) => { handleDonorType(value ?? '') }}
        />
        <Show
          when={isGroup}
          fallback={(
            <Select
              id="filterIndividualDonor"
              label="Individual Donor"
              placeholder="All"
              options={donorOptions(formData.data?.donors ?? [])}
              loading={formData.isLoading}
              value={values.donorId}
              onChange={(value) => { change({ donorId: value ?? '' }) }}
            />
          )}
        >
          <Select
            id="filterGroupName"
            label="Group Name"
            placeholder="All"
            options={groupOptions(formData.data?.groups ?? [])}
            value={values.groupId}
            onChange={(value) => { change({ groupId: value ?? '' }) }}
          />
        </Show>
        <Select
          id="filterEventOrganization"
          label="Events/Organization"
          placeholder="All Events/Organization"
          options={eventFilterOptions(events.data ?? [])}
          value={values.eventId}
          onChange={(value) => { change({ eventId: value ?? '' }) }}
        />
        <DatePicker
          name="dtpStartDate"
          label="Start Date"
          placeholder="Select start date"
          format="MM/dd/yyyy"
          outputFormat="yyyy-MM-dd"
          maxDate={values.dateTo || undefined}
          value={values.dateFrom}
          onChange={(value) => { change({ dateFrom: value ?? '' }) }}
        />
        <DatePicker
          name="dtpEndDate"
          label="End Date"
          placeholder="Select end date"
          format="MM/dd/yyyy"
          outputFormat="yyyy-MM-dd"
          minDate={values.dateFrom || undefined}
          value={values.dateTo}
          error={datesValid ? undefined : DONATION_MESSAGES.endDateBeforeStart}
          onChange={(value) => { change({ dateTo: value ?? '' }) }}
        />
      </FilterBar>
      <ButtonNavbar id="navDonations" ariaLabel="Choose Donation Type" items={TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'online'}>
        <OnlineDonationsTable key={tableKey} filter={applied} pageTitle={PAGE_TITLE} canWrite={access.canWrite} onOpenDonor={handleOpenDonor} />
      </Show>
      <Show when={tab === 'inHand'}>
        <InHandDonationsTable key={tableKey} filter={applied} pageTitle={PAGE_TITLE} onOpenDonor={handleOpenDonor} />
      </Show>
      <Show when={tab === 'cheques'}>
        <ChequesTable key={tableKey} filter={applied} pageTitle={PAGE_TITLE} canWrite={access.canWrite} onOpenDonor={handleOpenDonor} />
      </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
