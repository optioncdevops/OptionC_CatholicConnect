import { useMemo, useState } from 'react'
import { CalendarDays, Church, Clock, Eye, MapPin, Pencil, Plus, Search } from '@app/components/icons/fontAwesome'
import { useQueries } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { InputField } from '@app/components/formControls'
import { Divider, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, IconBadge, Skeleton, Tabs } from '@app/components/ui'
import { Card, KpiCard } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatClockTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { massScheduleKeys, useMassChurches } from '../hooks/useMassSchedule'
import { massScheduleService } from '../services/massScheduleService'
import type { MassChurch, MassScheduleRow } from '../types/MassSchedule.types'
import { parishOwnChurches } from '../utils/massScheduleUtils'
import { MASS_TYPE } from '../validators/MassSchedule.validator'
import { MassScheduleTable } from './partials/MassScheduleTable'

const PAGE_TITLE = 'Mass Schedule'
const PREVIEW_ROWS = 4

/** Special masses are the dated types (a feast celebration or a special service); every other type repeats weekly or monthly. */
const isSpecial = (row: MassScheduleRow): boolean => String(row.typeId) === MASS_TYPE.feast || String(row.typeId) === MASS_TYPE.special

/** The line of one time on a church card: the schedule's description or type, with the time. */
const rowLabel = (row: MassScheduleRow): string => row.description ?? row.typeName

/**
 * Mass Schedule (legacy `mass-schedule`): the parish's own church as a card with a preview of its mass times (a bounded list, read whole; the mission parishes the
 * API also answers are not shown in the Parish app, owner decision). View Schedules opens the read-only schedule, Edit its management when the role may write.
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
  const [tab, setTab] = useState('church')
  const [search, setSearch] = useState('')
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
  const needle = search.trim().toLowerCase()
  const visible = churches.map((church, index) => ({ church, rows: rowsOf(index) })).filter((item) => item.church.name.toLowerCase().includes(needle))
  const error2 = error ?? schedules.find((query) => query.error)?.error
  //#endregion

  //#region Render
  const view = (church: MassChurch) => { void navigate('/view-mass-schedule', { state: { churchId: church.id } }) }
  const manage = (church: MassChurch) => { void navigate('/edit-mass-schedule', { state: { churchId: church.id } }) }
  const first = churches[0]

  return (
    <Stack gap={6}>
      <Card
        id="cardMassSchedule"
        header="band"
        title={PAGE_TITLE}
        description="Manage mass schedules for all churches in the parish."
        icon={<Icon as={CalendarDays} />}
        actions={access.canWrite && first
          ? <Button id="btnAddMassSchedule" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-mass-schedule-entry', { state: { churchId: first.id } }) }}>Add Mass Schedule</Button>
          : undefined}
      >
        <Stack gap={5}>
          <Show when={error2}>
            <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error2)}</Alert>
          </Show>
          <Grid cols="kpi">
            <KpiCard id="kpiMassChurches" label="Churches" value={intToText(churches.length)} zero={churches.length === 0} icon={<Icon as={Church} />} tone="primary" />
            <KpiCard id="kpiMassSchedules" label="Total Schedules" value={intToText(totalSchedules)} zero={totalSchedules === 0} icon={<Icon as={CalendarDays} />} tone="info" />
            <KpiCard id="kpiMassWeekly" label="Weekly Masses" value={intToText(weeklyCount)} zero={weeklyCount === 0} icon={<Icon as={Clock} />} tone="success" />
            <KpiCard id="kpiMassSpecial" label="Special Masses" value={intToText(specialCount)} zero={specialCount === 0} icon={<Icon as={Church} />} tone="warning" />
          </Grid>
          <Tabs
            id="tabsMassSchedule"
            value={tab}
            onChange={setTab}
            items={[{ key: 'church', label: 'By Church' }, { key: 'all', label: 'All Schedules' }]}
          />
          <Show when={tab === 'church'}>
            <Stack gap={4}>
              <Grid cols={3}>
                <InputField id="txtSearchMassChurch" type="search" label="Search Church" hideLabel placeholder="Search church by name..." startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value) }} />
              </Grid>
              <Show when={isLoading}>
                <Skeleton />
              </Show>
              <Show when={!isLoading && visible.length === 0}>
                <EmptyState title="No Churches Found" description="The parish's church appears here." />
              </Show>
              <Grid cols="cards-3">
                {visible.map(({ church, rows }) => (
                  <Card
                    key={church.id}
                    id={`cardMassChurch${String(church.id)}`}
                    title={church.name}
                    description={church.city ?? undefined}
                    leading={<IconBadge size="lg" tone="primary" icon={<Icon as={Church} />} />}
                    actions={<Badge tone="info">{`${intToText(church.scheduleCount)} Mass Schedules`}</Badge>}
                    footer={
                      <Row gap={2}>
                        <Button id={`btnViewMassSchedule${String(church.id)}`} variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { view(church) }}>View Schedules</Button>
                        <Show when={access.canWrite}>
                          <Button id={`btnEditMassSchedule${String(church.id)}`} variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { manage(church) }}>Edit</Button>
                        </Show>
                      </Row>
                    }
                  >
                    <Stack gap={2}>
                      <Show when={church.city}>
                        <Row gap={2}>
                          <Icon as={MapPin} size="sm" />
                          <Text>{church.city}</Text>
                        </Row>
                        <Divider />
                      </Show>
                      <Show when={loadingRows}>
                        <Skeleton />
                      </Show>
                      {rows.slice(0, PREVIEW_ROWS).map((row) => (
                        <Row key={`${String(row.scheduleId)}-${String(row.rowNo)}`} gap={2} justify="between">
                          <Text>{rowLabel(row)}</Text>
                          <Text>{formatClockTime(row.startsAt)}</Text>
                        </Row>
                      ))}
                      <Show when={rows.length > PREVIEW_ROWS}>
                        <Text>{`+${intToText(rows.length - PREVIEW_ROWS)} More`}</Text>
                      </Show>
                    </Stack>
                  </Card>
                ))}
              </Grid>
              <Text>{`Showing ${intToText(visible.length)} of ${intToText(churches.length)} churches`}</Text>
            </Stack>
          </Show>
          <Show when={tab === 'all'}>
            <MassScheduleTable id="tblMassScheduleAll" rows={allRows} loading={loadingRows} emptyDescription="No mass schedule is recorded for this church." />
          </Show>
        </Stack>
      </Card>
    </Stack>
  )
  //#endregion
}
