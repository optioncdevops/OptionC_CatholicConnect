import { useState } from 'react'
import { CalendarDays, Clock, Copy, Download, MapPin, Pencil, Plus, Search, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { downloadCsv } from '@app/components/dataTable'
import { InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Grid, Grow, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, EmptyState, Icon, IconBadge, IconButton, Skeleton } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { ContentPager } from '../../../communication/prayer-content/pages/partials/ContentPager'
import { adorationDateParts } from '../../../communication/prayer-content/utils/prayerContentUtils'
import { useDeleteWorshipService, useWorshipServices } from '../hooks/useWorshipPlanner'
import type { WorshipServiceRow } from '../types/WorshipPlanner.types'
import { timeRange, weekdayName, worshipServicesCsv } from '../utils/worshipPlannerUtils'

const PAGE_TITLE = 'Worship Services'

/** The most services read at once (the API's page maximum); the search and the pages work on them. */
const LOAD_SIZE = 100

/** The services a page of cards can hold (a multiple of three, the cards of a row), and the one a page starts with. */
const SERVICE_PAGE_SIZES: readonly number[] = Object.freeze([6, 12, 18])
const DEFAULT_SERVICE_PAGE_SIZE = 6

/**
 * Worship Services (legacy `planning-setup`): the latest services of the parish as cards, searched by title and paged here (up to 100 read, latest first); Edit opens
 * the service with its Teams, Schedules and Rehearsals tabs, Duplicate starts a new service from it (P53).
 */
export default function WorshipServiceListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/worship-services')
  const remove = useDeleteWorshipService()
  const { data, isLoading, error } = useWorshipServices({ pageNumber: 1, pageSize: LOAD_SIZE, sortBy: 'serviceDate', sortDescending: true })
  //#endregion

  //#region States
  const [search, setSearch] = useState('')
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState(DEFAULT_SERVICE_PAGE_SIZE)
  const [toDelete, setToDelete] = useState<WorshipServiceRow | null>(null)
  //#endregion

  //#region Derived
  const items = data?.items ?? []
  const needle = search.trim().toLowerCase()
  const filtered = items.filter((row) => row.title.toLowerCase().includes(needle))
  const pageRows = filtered.slice(pageIndex * pageSize, (pageIndex + 1) * pageSize)
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (pageRows.length === 1 && pageIndex > 0) setPageIndex(pageIndex - 1)
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Card
        id="cardWorshipServices"
        header="band"
        title={PAGE_TITLE}
        description="Create and manage scheduled worship services for your parish."
        icon={<Icon as={CalendarDays} />}
        actions={access.canWrite
          ? <Button id="btnAddWorshipService" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-worship-service') }}>Add Service</Button>
          : undefined}
      >
        <Stack gap={4}>
          <Row gap={3} wrap justify="between">
            <Grow>
              <Grid cols={3}>
                <InputField id="txtSearchWorshipServices" type="search" label="Search Services" hideLabel placeholder="Search service by title..." startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value); setPageIndex(0) }} />
              </Grid>
            </Grow>
            <Button id="btnExportWorshipServices" variant="outline" startIcon={<Icon as={Download} />} disabled={filtered.length === 0} onClick={() => { downloadCsv(worshipServicesCsv(filtered), 'worship-services') }}>Export</Button>
          </Row>
          <Show when={isLoading}>
            <Skeleton />
          </Show>
          <Show when={!isLoading && items.length === 0}>
            <EmptyState title="No Worship Services Found" description={access.canWrite ? 'Add the first service for your parish.' : 'No service is scheduled yet.'} />
          </Show>
          <Show when={!isLoading && items.length > 0 && filtered.length === 0}>
            <EmptyState title="No Matching Services" description="Try a different title." />
          </Show>
          <Grid cols="cards-3">
            {pageRows.map((row) => {
              const key = intToText(row.id)
              const parts = adorationDateParts(row.serviceDate)
              return (
                <Card
                  key={row.id}
                  id={`cardWorshipService${key}`}
                  compact
                  header="band"
                  title={weekdayName(row.serviceDate)}
                  description={formatDate(row.serviceDate)}
                  leading={(
                    <IconBadge
                      size="lg"
                      tone="primary"
                      icon={(
                        <Stack gap={0} align="center">
                          <Text size="md" weight="bold">{parts.day}</Text>
                          <Text size="xs" weight="medium">{parts.month}</Text>
                        </Stack>
                      )}
                    />
                  )}
                  footer={(
                    <Row gap={2} wrap>
                      <Button id={access.canWrite ? `btnEditWorshipService${key}` : `btnViewWorshipService${key}`} variant="outline" startIcon={<Icon as={Pencil} size="sm" />} onClick={() => { void navigate('/edit-worship-service', { state: { id: row.id } }) }}>{access.canWrite ? 'Edit' : 'View'}</Button>
                      <Show when={access.canWrite}>
                        <Button id={`btnDuplicateWorshipService${key}`} variant="outline" title="Duplicate this service" startIcon={<Icon as={Copy} size="sm" />} onClick={() => { void navigate('/clone-worship-service', { state: { sourceId: row.id } }) }}>Duplicate</Button>
                        <IconButton id={`ibtnDeleteWorshipService${key}`} label={`Delete ${row.title}`} tip="Delete" tone="danger" icon={<Icon as={Trash2} size="sm" />} onClick={() => { setToDelete(row) }} />
                      </Show>
                    </Row>
                  )}
                >
                  <Stack gap={3}>
                    <Text size="lg" weight="semibold" breakWords>{row.title}</Text>
                    <Row gap={2} align="start">
                      <Icon as={Clock} size="sm" />
                      <Stack gap={0}>
                        <Text size="xs" tone="subtle">Service Time</Text>
                        <Text size="sm">{timeRange(row.startsAt, row.endsAt)}</Text>
                      </Stack>
                    </Row>
                    <Row gap={2} align="start">
                      <Icon as={MapPin} size="sm" />
                      <Stack gap={0}>
                        <Text size="xs" tone="subtle">Location</Text>
                        <Text size="sm" breakWords>{row.place === '' ? '-' : row.place}</Text>
                      </Stack>
                    </Row>
                    <Row gap={2} align="start">
                      <Icon as={CalendarDays} size="sm" />
                      <Stack gap={0}>
                        <Text size="xs" tone="subtle">Template</Text>
                        <Text size="sm">{row.isTemplate ? 'Yes' : 'No'}</Text>
                      </Stack>
                    </Row>
                  </Stack>
                </Card>
              )
            })}
          </Grid>
          <ContentPager id="pgWorshipServices" noun="services" singularNoun="service" pageIndex={pageIndex} pageSize={pageSize} total={filtered.length} pageSizes={SERVICE_PAGE_SIZES} onPageChange={setPageIndex} onPageSizeChange={(size) => { setPageSize(size); setPageIndex(0) }} perPageLabel="Services Per Page" />
        </Stack>
      </Card>
      <ConfirmDialog
        id="dlgDeleteWorshipService"
        open={toDelete !== null}
        title="Delete Service"
        message="Are you sure to delete this Service? This cannot be undone."
        recordName={toDelete?.title}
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
