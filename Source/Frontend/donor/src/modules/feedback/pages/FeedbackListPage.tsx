import { useState } from 'react'
import { Filter, MessageSquare } from 'lucide-react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect, TextField } from '@app/components/form'
import { FilterAction, FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { useFeedbackDonorSummary, useFeedbackDonors, useFeedbackEvents } from '../hooks/useFeedback'
import type { FeedbackFilter, FeedbackFilterValues, FeedbackListQuery } from '../types/Feedback.types'
import { FEEDBACK_PATHS, FEEDBACK_TYPE_OPTIONS, defaultFilterValues, donorOptions, eventOptions, toFilter } from '../utils/feedbackUtils'
import { FEEDBACK_MESSAGES, isValidDateRange } from '../validators/Feedback.validator'
import { DonorFeedbackSection } from './partials/DonorFeedbackSection'

const PAGE_TITLE = 'Feedback'

/**
 * Feedback (`/feedback` for the Admin, menu 211; legacy `feedback-list`): the feedback of the organisation's donors. The filters (donor, event,
 * feedback type, the date range, both today on first load as the legacy pickers) apply when Filter is pressed. One collapsible card per donor
 * with replied / total, paged on the server; opening it pages that donor's feedback in the filter, where a feedback without a reply offers Reply.
 */
export default function FeedbackListPage() {
  //#region Hooks
  const access = useFeatureAccess(FEEDBACK_PATHS.list)
  const donors = useFeedbackDonors()
  const events = useFeedbackEvents(undefined, true)
  //#endregion

  //#region States
  const today = todayIsoDate()
  const [values, setValues] = useState<FeedbackFilterValues>(() => defaultFilterValues(today))
  const [applied, setApplied] = useState<FeedbackFilter>(() => toFilter(defaultFilterValues(today)))
  const [version, setVersion] = useState(0)
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState<number>(appConfig.defaultPageSize)
  const datesValid = isValidDateRange(values.startDate, values.endDate)
  const query: FeedbackListQuery = { ...applied, pageNumber: pageIndex + 1, pageSize, sortBy: 'name' }
  const summary = useFeedbackDonorSummary(query)
  const pickerError = donors.error ?? events.error
  //#endregion

  //#region Handlers
  const change = (patch: Partial<FeedbackFilterValues>) => { setValues((current) => ({ ...current, ...patch })) }

  const handleFilter = () => {
    if (!datesValid) {
      notify.error(PAGE_TITLE, FEEDBACK_MESSAGES.endDateBeforeStart)
      return
    }
    setApplied(toFilter(values))
    setPageIndex(0)
    setVersion((current) => current + 1)
  }

  const handlePageSize = (value: number) => {
    setPageSize(value)
    setPageIndex(0)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={pickerError}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(pickerError)}</Alert>
      </Show>
      <FilterBar>
        <NativeSelect
          id="filterDonor"
          label="Donor List"
          placeholder="All"
          options={donorOptions(donors.data ?? [])}
          value={values.donorId}
          onChange={(e) => { change({ donorId: e.target.value }) }}
        />
        <NativeSelect
          id="filterEvent"
          label="Events"
          placeholder="All"
          options={eventOptions(events.data ?? [])}
          value={values.eventId}
          onChange={(e) => { change({ eventId: e.target.value }) }}
        />
        <NativeSelect
          id="filterFeedbackType"
          label="Feedback Type"
          placeholder="All"
          options={[...FEEDBACK_TYPE_OPTIONS]}
          value={values.feedbackTypeId}
          onChange={(e) => { change({ feedbackTypeId: e.target.value }) }}
        />
        <TextField
          id="dtpStartDate"
          label="Start Date"
          type="date"
          placeholder="Select start date"
          max={values.endDate || undefined}
          value={values.startDate}
          onChange={(e) => { change({ startDate: e.target.value }) }}
        />
        <TextField
          id="dtpEndDate"
          label="End Date"
          type="date"
          placeholder="Select end date"
          min={values.startDate || undefined}
          value={values.endDate}
          error={datesValid ? undefined : FEEDBACK_MESSAGES.endDateBeforeStart}
          onChange={(e) => { change({ endDate: e.target.value }) }}
        />
        <FilterAction>
          <Button id="btnFilterFeedback" startIcon={<Icon as={Filter} />} onClick={handleFilter}>Filter</Button>
        </FilterAction>
      </FilterBar>
      <Show when={summary.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(summary.error)}</Alert>
      </Show>
      <PrimaryCard id="cardDonorFeedback" title="Donor Feedback">
        <Stack gap={3}>
          <Show when={summary.isLoading}>
            <Skeleton height="lg" />
            <Skeleton height="lg" />
          </Show>
          <Show when={!summary.isLoading && !summary.error && (summary.data?.totalCount ?? 0) === 0}>
            <EmptyState icon={<Icon as={MessageSquare} size="lg" />} title="No Feedback Found" description="No donor posted feedback in this filter; try a different date range." />
          </Show>
          {summary.data?.items.map((donor) => (
            <DonorFeedbackSection key={`${String(version)}-${String(donor.donorId)}`} donor={donor} filter={applied} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
          ))}
          <Show when={(summary.data?.totalCount ?? 0) > 0}>
            <DataTablePagination id="tblFeedbackDonors" pageIndex={pageIndex} pageSize={pageSize} total={summary.data?.totalCount ?? 0} onPageChange={setPageIndex} onPageSizeChange={handlePageSize} />
          </Show>
          <Show when={summary.isFetching && !summary.isLoading}>
            <Skeleton height="sm" />
          </Show>
        </Stack>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
