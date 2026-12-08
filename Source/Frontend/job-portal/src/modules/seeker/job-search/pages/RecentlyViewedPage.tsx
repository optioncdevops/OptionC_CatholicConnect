import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Stack } from '@app/components/layout'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { JobCardTable, type JobCardDateColumn } from '../components/JobCardTable'
import { useRecentlyViewed } from '../hooks/useJobSearch'
import type { ViewedJobCard } from '../types/JobSearch.types'
import { toPageQuery } from '../utils/jobSearchUtils'

const PAGE_TITLE = 'Recently Viewed'

/** The Viewed column of the list. */
const VIEWED_COLUMN: JobCardDateColumn<ViewedJobCard> = { id: 'viewedAt', header: 'Viewed', value: (row) => formatUtcDateTime(row.viewedAt) }

/**
 * Recently Viewed (`/recently-viewed`, Job Seekers only): the last jobs the seeker opened (the server keeps the newest 50) that are visible now, newest first,
 * paged on the server. Save toggles the mark; a click opens the job page.
 */
export default function RecentlyViewedPage() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error, refetch } = useRecentlyViewed(toPageQuery(state))
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <JobCardTable
        id="tblRecentlyViewed"
        pageTitle={PAGE_TITLE}
        rows={data?.items ?? []}
        total={data?.totalCount ?? 0}
        state={state}
        onStateChange={setState}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : null}
        onRetry={() => { void refetch() }}
        dateColumn={VIEWED_COLUMN}
        emptyTitle="No Jobs Viewed Yet"
        emptyDescription="The jobs you open show here."
      />
    </Stack>
  )
  //#endregion
}
