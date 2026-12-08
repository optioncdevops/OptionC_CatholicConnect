import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Stack } from '@app/components/layout'
import { JobCardTable, type JobCardDateColumn } from '../components/JobCardTable'
import { useSavedJobs } from '../hooks/useJobSearch'
import type { SavedJobCard } from '../types/JobSearch.types'
import { dateText, toPageQuery } from '../utils/jobSearchUtils'

const PAGE_TITLE = 'Saved Jobs'

/** The Saved column of the list. */
const SAVED_COLUMN: JobCardDateColumn<SavedJobCard> = { id: 'savedAt', header: 'Saved On', value: (row) => dateText(row.savedAt) }

/**
 * Saved Jobs (`/saved-jobs`, Job Seekers only): the jobs the seeker saved that are visible now, newest saved first, paged on the server. A saved job that is
 * hidden now stays stored by the server and comes back when it is visible again. Save toggles the mark; a click opens the job page.
 */
export default function SavedJobsPage() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error, refetch } = useSavedJobs(toPageQuery(state))
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <JobCardTable
        id="tblSavedJobs"
        pageTitle={PAGE_TITLE}
        rows={data?.items ?? []}
        total={data?.totalCount ?? 0}
        state={state}
        onStateChange={setState}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : null}
        onRetry={() => { void refetch() }}
        dateColumn={SAVED_COLUMN}
        emptyTitle="No Saved Jobs"
        emptyDescription="Save a job from Find Jobs to keep it here."
      />
    </Stack>
  )
  //#endregion
}
