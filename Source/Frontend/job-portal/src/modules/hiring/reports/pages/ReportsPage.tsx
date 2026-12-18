import type { ReactNode } from 'react'
import { Briefcase, Users, Video } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Icon, Tabs } from '@app/components/ui'
import type { ReportTab, ReportsRouteState } from '../types/Report.types'
import { REPORT_PATHS, REPORT_TABS, tabFromState } from '../utils/reportUtils'
import { REPORT_HINTS } from '../validators/Report.validator'
import { ApplicantReportTab } from './partials/ApplicantReportTab'
import { InterviewReportTab } from './partials/InterviewReportTab'
import { JobReportTab } from './partials/JobReportTab'

const PAGE_TITLE = 'Reports'

/** The icon of each tab button, by tab key. */
const TAB_ICONS: Record<ReportTab, ReactNode> = { job: <Icon as={Briefcase} />, applicant: <Icon as={Users} />, interview: <Icon as={Video} /> }

/**
 * Reports (`/reports`, posters only; PHASE.md JP9 B3 to B5, D9-18): the tabs Job Report, Applicant Report and Interview Report (the open tab kept in
 * `location.state`), each with its filters, a server-bound table and Export To Excel of the same filter. Every row is the unit's (the API reads it from the
 * token); a refused export (422 too many rows, 429 too many exports) shows the API's message in a toast titled Reports.
 */
export default function ReportsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  //#endregion

  //#region States
  const tab = tabFromState(routeState)
  //#endregion

  //#region Handlers
  const changeTab = (key: ReportTab) => {
    const next: ReportsRouteState = { tab: key }
    void navigate(REPORT_PATHS.reports, { replace: true, state: next })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <Alert tone="info">{`${REPORT_HINTS.times} ${REPORT_HINTS.underAge}`}</Alert>
        <Tabs id="navReports" items={REPORT_TABS.map((item) => ({ ...item, icon: TAB_ICONS[item.key] }))} value={tab} onChange={changeTab} />
        <Show when={tab === 'job'}>
          <JobReportTab pageTitle={PAGE_TITLE} />
        </Show>
        <Show when={tab === 'applicant'}>
          <ApplicantReportTab pageTitle={PAGE_TITLE} />
        </Show>
        <Show when={tab === 'interview'}>
          <InterviewReportTab pageTitle={PAGE_TITLE} />
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
