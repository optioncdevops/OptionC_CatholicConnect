import { useMemo } from 'react'
import { CalendarDays, Church, Clock, Eye, Pencil, Plus } from '@app/components/icons/fontAwesome'
import { useQueries } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { MetricBar, PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { SectionHeading } from '@app/components/portal'
import { Alert, Button, EmptyState, Icon, Skeleton } from '@app/components/ui'
import { KpiCard } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { massScheduleKeys, useMassChurches } from '../hooks/useMassSchedule'
import { massScheduleService } from '../services/massScheduleService'
import type { MassChurch, MassScheduleRow } from '../types/MassSchedule.types'
import { parishOwnChurches } from '../utils/massScheduleUtils'
import { MASS_TYPE } from '../validators/MassSchedule.validator'
import { MassScheduleTable } from './partials/MassScheduleTable'

const PAGE_TITLE = 'Mass Schedule'

/** Special masses are the dated types (a feast celebration or a special service); every other type repeats weekly or monthly. */
const isSpecial = (row: MassScheduleRow): boolean => String(row.typeId) === MASS_TYPE.feast || String(row.typeId) === MASS_TYPE.special

/**
 * Mass Schedule (legacy `mass-schedule`): the figures of the parish's own church, then its mass times as one table under its name (the mission parishes the API also
 * answers are not shown in the Parish app, owner decision). View Schedules opens the read-only schedule, Edit its management when the role may write.
 */
export default function MassChurchListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/mass-schedule')
  const { data, isLoading, error } = useMassChurches()
  const churches = useMemo(() => parishOwnChurches(data ?? []), [data])
  const schedules = useQueries({
    queries: churches.map((church) => ({
      queryKey: massScheduleKeys.schedule(church.id),
      queryFn: () => massScheduleService.schedule(church.id),
      select: (result: Awaited<ReturnType<typeof massScheduleService.schedule>>) => result.data,
    })),
  })
  //#endregion

  //#region Derived
  const rowsOf = (index: number): MassScheduleRow[] => schedules[index]?.data ?? []
  const allRows = churches.flatMap((_, index) => rowsOf(index))
  const loadingRows = schedules.some((query) => query.isLoading)
  const scheduleIds = (rows: MassScheduleRow[]) => new Set(rows.map((row) => row.scheduleId))
  const specialRows = allRows.filter(isSpecial)
  const totalSchedules = churches.reduce((sum, church) => sum + church.scheduleCount, 0)
  const specialCount = scheduleIds(specialRows).size
  const weeklyCount = scheduleIds(allRows).size - specialCount
  const error2 = error ?? schedules.find((query) => query.error)?.error
  //#endregion

  //#region Render
  const view = (church: MassChurch) => { void navigate('/view-mass-schedule', { state: { churchId: church.id } }) }
  const manage = (church: MassChurch) => { void navigate('/edit-mass-schedule', { state: { churchId: church.id } }) }
  const first = churches[0]

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite && first
          ? <Button id="btnAddMassSchedule" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-mass-schedule-entry', { state: { churchId: first.id } }) }}>Add Mass Schedule</Button>
          : undefined}
      />
      <PagePanel>
        <Stack gap={5}>
          <Show when={error2}>
            <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error2)}</Alert>
          </Show>
          <MetricBar>
            <KpiCard id="kpiMassChurches" label="Churches" value={intToText(churches.length)} zero={churches.length === 0} icon={<Icon as={Church} />} tone="primary" />
            <KpiCard id="kpiMassSchedules" label="Total Schedules" value={intToText(totalSchedules)} zero={totalSchedules === 0} icon={<Icon as={CalendarDays} />} tone="info" />
            <KpiCard id="kpiMassWeekly" label="Weekly Masses" value={intToText(weeklyCount)} zero={weeklyCount === 0} icon={<Icon as={Clock} />} tone="success" />
            <KpiCard id="kpiMassSpecial" label="Special Masses" value={intToText(specialCount)} zero={specialCount === 0} icon={<Icon as={Church} />} tone="warning" />
          </MetricBar>
          <Show when={isLoading}>
            <Skeleton />
          </Show>
          <Show when={!isLoading && churches.length === 0}>
            <EmptyState title="No Churches Found" description="The parish's church appears here." />
          </Show>
          {churches.map((church, index) => (
            <Stack key={church.id} gap={3}>
              <SectionHeading
                id={`hdgMassChurch${String(church.id)}`}
                title={church.name}
                description={church.city ?? undefined}
                actions={
                  <Row gap={2}>
                    <Button id={`btnViewMassSchedule${String(church.id)}`} variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { view(church) }}>View Schedules</Button>
                    <Show when={access.canWrite}>
                      <Button id={`btnEditMassSchedule${String(church.id)}`} variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { manage(church) }}>Edit</Button>
                    </Show>
                  </Row>
                }
              />
              <MassScheduleTable id={`tblMassSchedule${String(church.id)}`} rows={rowsOf(index)} loading={loadingRows} emptyDescription="No mass schedule is recorded for this church." />
            </Stack>
          ))}
        </Stack>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
