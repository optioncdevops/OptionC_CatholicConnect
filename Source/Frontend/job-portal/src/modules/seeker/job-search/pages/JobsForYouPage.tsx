import { useState } from 'react'
import { IdCard, MapPin } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, PagePanel, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { JobCardTable, type JobCardInfoColumn } from '../components/JobCardTable'
import { useJobsForYou } from '../hooks/useJobSearch'
import type { JobForYouCard } from '../types/JobSearch.types'
import { JOB_ALERT_PATHS } from '../utils/jobAlertUtils'
import { jobReasonChips, toPageQuery } from '../utils/jobSearchUtils'
import { JOBS_FOR_YOU_HINTS } from '../validators/JobSearch.validator'

const PAGE_TITLE = 'Jobs For You'

/** The Why You See This column: one chip per reason the API gave. */
const REASON_COLUMN: JobCardInfoColumn<JobForYouCard> = {
  id: 'reasons',
  header: 'Why You See This',
  render: (row) => (
    <Row gap={2} wrap>
      {jobReasonChips(row).map((chip) => <Badge key={chip.key} tone={chip.key === 'new' ? 'success' : 'info'}>{chip.label}</Badge>)}
    </Row>
  ),
}

/**
 * Jobs for You (`/jobs-for-you`, Job Seekers only; PHASE.md JP6 A4, D6-11): the open jobs the seeker may see, posted in the last 60 days, ranked on the
 * server by the seeker's skills, employment and workplace types and places (no search or sort: the order is the ranking), paged on the server, each with
 * its Why You See This chips. A seeker with no skills and no preferences (`hasSignals` false) is invited to My Profile and Job Preferences.
 */
export default function JobsForYouPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error, refetch } = useJobsForYou(toPageQuery(state))
  const noSignals = data?.hasSignals === false
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={noSignals ? (
          <Row gap={2} wrap>
            <Button id="btnGoToMyProfile" variant="outline" startIcon={<Icon as={IdCard} />} onClick={() => { void navigate(JOB_ALERT_PATHS.profile) }}>Go To My Profile</Button>
            <Button id="btnGoToJobPreferences" variant="outline" startIcon={<Icon as={MapPin} />} onClick={() => { void navigate(JOB_ALERT_PATHS.preferences) }}>Go To Job Preferences</Button>
          </Row>
        ) : undefined}
      />
      <PagePanel>
        {noSignals ? (
          <Alert tone="info" title="Tell Us What You Are Looking For">{JOBS_FOR_YOU_HINTS.noSignals}</Alert>
        ) : (
          <Text id="txtJobsForYouHint" tone="muted">{JOBS_FOR_YOU_HINTS.intro}</Text>
        )}
        <JobCardTable
          level="secondary"
          id="tblJobsForYou"
          pageTitle={PAGE_TITLE}
          rows={data?.page.items ?? []}
          total={data?.page.totalCount ?? 0}
          state={state}
          onStateChange={setState}
          loading={isLoading || isFetching}
          error={error ? errorMessage(error) : null}
          onRetry={() => { void refetch() }}
          infoColumn={REASON_COLUMN}
          emptyTitle="No Jobs For You Yet"
          emptyDescription="No recent job matches your skills, preferences or places. Find Jobs lists every job you can see."
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
