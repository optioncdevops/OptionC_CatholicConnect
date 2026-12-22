import { useMemo, useState } from 'react'
import { CalendarDays, Church, Clock, Download, MapPin, Pencil, Plus, RefreshCw, Search, Trash2, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { downloadCsv } from '@app/components/dataTable'
import { InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Divider, Grid, Grow, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, IconBadge, Skeleton } from '@app/components/ui'
import { Card, KpiCard } from '@app/components/workspace'
import { useDebounce } from '@app/hooks/useDebounce'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useAdorationHours, useDeleteAdorationHour } from '../../hooks/usePrayerContent'
import type { AdorationHourRow } from '../../types/PrayerContent.types'
import { adorationDateParts, adorationHoursCsv, isAccessDenied, hourLabel } from '../../utils/prayerContentUtils'
import { AdorationHourModal } from './AdorationHourModal'

interface AdorationHoursSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The location shown for an hour that has none. */
const DEFAULT_LOCATION = 'Parish Chapel'

/** The most hours one list call returns (the API page limit). */
const HOUR_LIST_SIZE = 100

/** The search wait in milliseconds before the list is asked again. */
const SEARCH_DELAY_MS = 300

interface HourGroup {
  key: string
  day: string
  location: string
  rows: AdorationHourRow[]
}

const dayOf = (row: AdorationHourRow): string => row.dayDate.slice(0, 10)
const locationOf = (row: AdorationHourRow): string => row.location?.trim() || DEFAULT_LOCATION

/**
 * Adoration Hours: summary tiles (Dates, Scheduled Hours, Total Adorers, Locations), a search box with Export and Refresh, then one block per date and location:
 * the date on a tile at the left, and a card with the location, its hour count and every hour (time, number of adorers, Edit and Delete).
 */
export function AdorationHoursSection({ pageTitle, canWrite }: AdorationHoursSectionProps) {
  //#region Hooks
  const remove = useDeleteAdorationHour()
  //#endregion

  //#region States
  const [search, setSearch] = useState('')
  const [editing, setEditing] = useState<AdorationHourRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<AdorationHourRow | null>(null)
  const term = useDebounce(search.trim(), SEARCH_DELAY_MS)
  const { data, isLoading, isFetching, error, refetch } = useAdorationHours({ pageNumber: 1, pageSize: HOUR_LIST_SIZE, search: term === '' ? undefined : term })
  //#endregion

  //#region Functions
  const items = useMemo(() => data?.items ?? [], [data])
  const dates = useMemo(() => new Set(items.map(dayOf)), [items])
  const locations = useMemo(() => new Set(items.map(locationOf)), [items])

  const groups = useMemo<HourGroup[]>(() => {
    const rows = [...items].sort((a, b) => dayOf(b).localeCompare(dayOf(a)) || locationOf(a).localeCompare(locationOf(b)) || a.startHour - b.startHour)
    const map = new Map<string, HourGroup>()
    for (const row of rows) {
      const key = `${dayOf(row)}|${locationOf(row)}`
      const existing = map.get(key)
      if (existing) existing.rows.push(row)
      else map.set(key, { key, day: dayOf(row), location: locationOf(row), rows: [row] })
    }
    return [...map.values()]
  }, [items])
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  const adorers = items.reduce((sum, row) => sum + row.adorers, 0)

  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <Card
          id="cardAdorationHours"
          title="Adoration Hours"
          description="Schedule and manage Eucharistic Adoration hours by date and location."
          icon={<Icon as={Clock} />}
          header="band"
          actions={canWrite ? <Button id="btnAddAdorationHour" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Hours</Button> : undefined}
        >
          <Stack gap={4}>
            <Grid cols="kpi">
              <KpiCard id="kpiAdorationDates" label="Dates" value={intToText(dates.size)} zero={dates.size === 0} icon={<Icon as={CalendarDays} />} tone="primary" />
              <KpiCard id="kpiAdorationHours" label="Scheduled Hours" value={intToText(items.length)} zero={items.length === 0} icon={<Icon as={Clock} />} tone="warning" />
              <KpiCard id="kpiAdorationAdorers" label="Total Adorers" value={intToText(adorers)} zero={adorers === 0} icon={<Icon as={Users} />} tone="info" />
              <KpiCard id="kpiAdorationLocations" label="Locations" value={intToText(locations.size)} zero={locations.size === 0} icon={<Icon as={MapPin} />} tone="success" />
            </Grid>
            <Row gap={3} justify="end" wrap>
              <InputField id="txtSearchAdorationHours" type="search" label="Search Hours" hideLabel placeholder="Search hours..." startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value) }} />
              <Button id="btnExportAdorationHours" variant="outline" startIcon={<Icon as={Download} />} disabled={items.length === 0} onClick={() => { downloadCsv(adorationHoursCsv(items), 'adoration-hours') }}>Export</Button>
              <Button id="btnRefreshAdorationHours" variant="outline" aria-label="Refresh" title="Refresh" loading={isFetching && !isLoading} startIcon={<Icon as={RefreshCw} />} onClick={() => { void refetch() }} />
            </Row>
            <Show when={isLoading}><Skeleton height="lg" /></Show>
            <Show when={!isLoading && !error && groups.length === 0}>
              <EmptyState title="No Adoration Hours" description="Add the hours of Eucharistic Adoration members can sign up for." icon={<Icon as={Clock} />} />
            </Show>
            {groups.map((group) => {
              const parts = adorationDateParts(group.day)
              return (
                <Card
                  key={group.key}
                  id={`cardAdorationGroup${group.key.replace(/\W/g, '')}`}
                  title={group.location}
                  header="band"
                  leading={<Icon as={Church} />}
                  actions={(
                    <>
                      <Badge tone="neutral"><Icon as={MapPin} size="xs" /> {group.location}</Badge>
                      <Badge tone="primary">{`${intToText(group.rows.length)} ${group.rows.length === 1 ? 'Hour' : 'Hours'}`}</Badge>
                    </>
                  )}
                >
                  <Row align="center" gap={4}>
                    <IconBadge
                      size="xl"
                      icon={(
                        <Stack gap={0} align="center">
                          <Text size="xs" weight="semibold">{parts.month}</Text>
                          <Text size="lg" weight="bold">{parts.day}</Text>
                          <Text size="xs">{parts.year}</Text>
                        </Stack>
                      )}
                    />
                    <Grow>
                      <Stack gap={3}>
                        {group.rows.map((row, index) => (
                          <Stack key={row.id} gap={3}>
                            {index > 0 ? <Divider /> : null}
                            <Row id={`rowAdorationHour${intToText(row.id)}`} justify="between" gap={3} wrap>
                              <Row gap={4} wrap>
                                <Row gap={2}>
                                  <Icon as={Clock} size="sm" />
                                  <Text weight="semibold">{hourLabel(row.startHour)}</Text>
                                </Row>
                                <Row gap={2}>
                                  <Icon as={Users} size="sm" />
                                  <Text id={`txtAdorersCount${intToText(row.id)}`}>{`${intToText(row.adorers)} ${row.adorers === 1 ? 'Adorer' : 'Adorers'}`}</Text>
                                </Row>
                              </Row>
                              <Show when={canWrite}>
                                <Row gap={2}>
                                  <Button id={`btnEditAdorationHour${intToText(row.id)}`} size="xs" variant="outline" startIcon={<Icon as={Pencil} size="xs" />} onClick={() => { setEditing(row) }}>Edit</Button>
                                  <Button id={`btnDeleteAdorationHour${intToText(row.id)}`} size="xs" variant="danger" startIcon={<Icon as={Trash2} size="xs" />} onClick={() => { setToDelete(row) }}>Delete</Button>
                                </Row>
                              </Show>
                            </Row>
                          </Stack>
                        ))}
                      </Stack>
                    </Grow>
                  </Row>
                </Card>
              )
            })}
            <Show when={!isLoading && items.length > 0}>
              <Text id="txtAdorationShowing" size="sm" tone="muted">{`Showing ${intToText(items.length)} adoration ${items.length === 1 ? 'hour' : 'hours'}`}</Text>
            </Show>
          </Stack>
        </Card>
      </Show>
      {adding ? <AdorationHourModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <AdorationHourModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteAdorationHour"
        open={toDelete !== null}
        title="Delete Adoration Hour"
        message="Are you sure to delete this adoration hour?"
        recordName={toDelete ? `${formatDate(toDelete.dayDate)} ${hourLabel(toDelete.startHour)}` : undefined}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}









