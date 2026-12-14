import { useState } from 'react'
import { Plus, RefreshCw } from '@app/components/icons/fontAwesome'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarsPanel, DonutPanel, ProgressPanel } from '@app/components/charts'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/form'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { CardCell, CardGrid, PageToolbar } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { useSession } from '@app/stores/sessionStore'
import { useCompleteDashboardTask, useDashboard } from '../hooks/useDashboard'
import type { DashboardTask } from '../types/Dashboard.types'
import { MONTH_OPTIONS, PERIOD, PERIOD_OPTIONS, campaignRows, dashboardDateLine, dashboardPeriodText, financeBars, financeRows, financeTotalText, readinessRows, scheduleCards, statusSlices, toDashboardFilter, toDashboardPeriod, yearOptions } from '../utils/dashboardUtils'
import { DashboardActionCenter } from './partials/DashboardActionCenter'
import { DashboardKpiRow } from './partials/DashboardKpiRow'
import { DashboardSchedule } from './partials/DashboardSchedule'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Event app, built like the Diocese dashboard: a light toolbar (the date and season, the organisation, the period filter and New Event), then a grid of separate
 * cards: the six headline count cards, the event schedule beside the Action Center, and the charts the API's figures can feed (the events by status, the collection breakdown per
 * currency, the readiness of the events and the fundraising progress). Every figure comes from one API call (`Dashboard/GetDashboard`); the period lives in the address
 * (`?period=&year=&month=`), so a refresh or a shared link keeps the same view.
 */
export default function DashboardPage() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const events = useFeatureAccess('/events')
  const user = useSession((state) => state.user)
  const period = toDashboardPeriod(searchParams.get('period'), searchParams.get('year'), searchParams.get('month'))
  const dashboard = useDashboard(toDashboardFilter(period))
  const completeTask = useCompleteDashboardTask()
  //#endregion

  //#region States
  const [taskToComplete, setTaskToComplete] = useState<DashboardTask | null>(null)
  //#endregion

  //#region Functions
  const periodText = dashboardPeriodText(period)
  const filterHint = period.period === PERIOD.custom && (period.year === '') !== (period.month === '') ? 'Select both a month and a year.' : undefined
  const changePeriod = (next: { period?: string; year?: string; month?: string }) => {
    const merged = { period: period.period, year: period.year, month: period.month, ...next }
    setSearchParams(merged.period === PERIOD.allTime ? {} : merged.period === PERIOD.custom ? { period: merged.period, year: merged.year, month: merged.month } : { period: merged.period }, { replace: true })
  }
  //#endregion

  //#region Handlers
  const confirmComplete = () => {
    if (!taskToComplete) return
    completeTask.mutate({ eventId: taskToComplete.eventId, id: taskToComplete.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setTaskToComplete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setTaskToComplete(null) },
    })
  }
  //#endregion

  //#region Render
  const toolbar = (
    <PageToolbar
      id="txtPageTitle"
      caption={dashboardDateLine()}
      title={user?.parishName ?? user?.dioceseName ?? PAGE_TITLE}
      actions={(
        <>
          <Select id="ddlDashboardPeriod" label="Period" hideLabel placeholder="Select period" options={PERIOD_OPTIONS} value={period.period} onChange={(value) => { changePeriod({ period: value ?? PERIOD.allTime }) }} />
          <Show when={period.period === PERIOD.custom}>
            <Select id="ddlDashboardMonth" label="Month" hideLabel placeholder="Select month" options={MONTH_OPTIONS} value={period.month} onChange={(value) => { changePeriod({ month: value ?? '' }) }} />
            <Select id="ddlDashboardYear" label="Year" hideLabel placeholder="Select year" options={yearOptions()} value={period.year} onChange={(value) => { changePeriod({ year: value ?? '' }) }} />
          </Show>
          <Show when={events.canWrite}>
            <Button id="btnDashboardNewEvent" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/events/new') }}>New Event</Button>
          </Show>
        </>
      )}
    />
  )

  if (dashboard.isLoading) return <PageSpinner />
  if (dashboard.error || !dashboard.data) {
    return (
      <Stack gap={4}>
        {toolbar}
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(dashboard.error)}</Alert>
        <Row><Button id="btnRetryDashboard" variant="outline" startIcon={<Icon as={RefreshCw} />} loading={dashboard.isFetching} onClick={() => { void dashboard.refetch() }}>Retry</Button></Row>
      </Stack>
    )
  }

  const data = dashboard.data
  const finance = financeRows(data.revenue, data.income)
  const campaigns = campaignRows(data.cards)

  return (
    <Stack gap={5}>
      {toolbar}
      <Text id="txtDashboardPeriod" tone="muted" size="sm">{filterHint ? `Figures cover: ${periodText} · ${filterHint}` : `Figures cover: ${periodText}`}</Text>
      <CardGrid>
        <DashboardKpiRow data={data} finance={finance} />
        <Show when={data.access.events}>
          <CardCell span="7" stretch><DashboardSchedule cards={scheduleCards(data.cards)} /></CardCell>
        </Show>
        <CardCell span="5" stretch><DashboardActionCenter data={data} completingId={completeTask.isPending ? completeTask.variables.id : undefined} onComplete={setTaskToComplete} /></CardCell>
        <Show when={data.access.events}>
          <CardCell span="5" stretch><DonutPanel id="crdDashboardStatus" title="Event Status" description={`Events by status · ${periodText}`} data={statusSlices(data)} centerLabel="Events" /></CardCell>
        </Show>
        <Show when={data.access.finance}>
        {finance.length === 0
          ? <CardCell span="7" stretch><BarsPanel id="crdDashboardFinance0" title="Financial Collection" description={`Bookings, donations and sponsorships · ${periodText}`} rows={[]} empty={{ title: 'No Income Yet', description: 'Confirmed bookings, donations and cash sponsorships appear here by currency.' }} /></CardCell>
          : finance.map((row) => (
              <CardCell key={row.currencyCode} span="7" stretch>
                <BarsPanel
                  id={`crdDashboardFinance${row.currencyCode}`}
                  title={finance.length > 1 ? `Financial Collection (${row.currencyCode})` : 'Financial Collection'}
                  description={`Bookings, donations and sponsorships · ${periodText}`}
                  headline={<Stack gap={0}><Text tone="muted" size="sm">Total Collected</Text><Text weight="semibold" size="lg">{financeTotalText(row)}</Text></Stack>}
                  rows={financeBars(row)}
                />
              </CardCell>
            ))}
        </Show>
        <Show when={data.access.events}>
          <CardCell span={campaigns.length > 0 ? '6' : '12'} stretch><ProgressPanel id="crdDashboardReadiness" title="Event Readiness" description="Checklist completion of the ongoing and upcoming events" rows={readinessRows(data.cards, data.tasks)} empty={{ title: 'No Events To Show', description: 'Checklist progress appears here for ongoing and upcoming events.' }} /></CardCell>
        </Show>
        <Show when={data.access.events && campaigns.length > 0}>
          <CardCell span="6" stretch><ProgressPanel id="crdDashboardCampaigns" title="Fundraising Progress" description="Amount raised against each target; above 100% the target is exceeded" rows={campaigns} labelWidth={280} empty={{ title: 'No Fundraising Events' }} /></CardCell>
        </Show>
      </CardGrid>
      <ConfirmDialog
        id="dlgCompleteTask"
        open={taskToComplete !== null}
        title="Complete Task"
        message="Are you sure to mark this Task as completed?"
        recordName={taskToComplete?.title}
        confirmLabel="Complete"
        tone="success"
        loading={completeTask.isPending}
        onConfirm={confirmComplete}
        onCancel={() => { setTaskToComplete(null) }}
      />
    </Stack>
  )
  //#endregion
}
