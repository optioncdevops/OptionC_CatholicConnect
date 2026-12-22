import { useMemo, useState } from 'react'
import { BookOpen, Eye, FileText, ListChecks, Pencil, Plus, Search, Trash2, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Dropdown, InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Grid, Grow, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, IconBadge, Skeleton } from '@app/components/ui'
import { Card, MetricGrid, type MetricItem } from '@app/components/workspace'
import { useDebounce } from '@app/hooks/useDebounce'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteReadingPlan, useReadingPlans } from '../../hooks/usePrayerContent'
import type { ReadingPlanRow } from '../../types/PrayerContent.types'
import { NOVENA_STAGES, isAccessDenied, novenaStage, stageInfo, type NovenaStage } from '../../utils/prayerContentUtils'
import { ReadingPlanModal } from './ReadingPlanModal'
import { ReadingPlanViewModal } from './ReadingPlanViewModal'

interface ReadingPlansSectionProps {
  pageTitle: string
  canWrite: boolean
}

type StatusFilter = 'all' | NovenaStage

const STATUS_OPTIONS = [
  { id: 'all', value: 'All Status' },
  ...NOVENA_STAGES.map((stage) => ({ id: stage.key, value: stage.label })),
]

/** The most plans one list call returns (the API page limit). */
const PLAN_LIST_SIZE = 100

/** The search wait in milliseconds before the list is asked again. */
const SEARCH_DELAY_MS = 300

/** Reading Plans: summary tiles (Total Plans, Members Reading, Total Passages), a search box, a status filter, then one card per plan with its dates, passages, readers, status badge and View Details / Edit / Delete. The member sees the plan of today on the Bible Readings tab. */
export function ReadingPlansSection({ pageTitle, canWrite }: ReadingPlansSectionProps) {
  //#region Hooks
  const remove = useDeleteReadingPlan()
  //#endregion

  //#region States
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<StatusFilter>('all')
  const [viewing, setViewing] = useState<ReadingPlanRow | null>(null)
  const [editing, setEditing] = useState<ReadingPlanRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<ReadingPlanRow | null>(null)
  const term = useDebounce(search.trim(), SEARCH_DELAY_MS)
  const { data, isLoading, error } = useReadingPlans({ pageNumber: 1, pageSize: PLAN_LIST_SIZE, search: term === '' ? undefined : term, sortBy: 'startDate', sortDescending: true })
  //#endregion

  //#region Functions
  const items = useMemo(() => data?.items ?? [], [data])
  const visible = useMemo(() => items.filter((row) => status === 'all' || novenaStage(row) === status), [items, status])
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
  const readers = items.reduce((sum, row) => sum + row.readerCount, 0)
  const passages = items.reduce((sum, row) => sum + row.itemCount, 0)
  const tiles: MetricItem[] = [
    { id: 'Plans', label: 'Total Plans', value: intToText(items.length), zero: items.length === 0, icon: <Icon as={BookOpen} /> },
    { id: 'Readers', label: 'Members Reading', value: intToText(readers), zero: readers === 0, icon: <Icon as={Users} /> },
    { id: 'Passages', label: 'Total Passages', value: intToText(passages), zero: passages === 0, icon: <Icon as={FileText} /> },
  ]

  const fact = (label: string, value: string) => (
    <Stack gap={0}>
      <Text size="xs" tone="muted">{label}</Text>
      <Text weight="semibold">{value}</Text>
    </Stack>
  )

  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <Card
          id="cardReadingPlans"
          title="Reading Plans"
          description="Create and manage reading plans for parish members based on the Bible Readings."
          icon={<Icon as={ListChecks} />}
          header="band"
          actions={canWrite ? <Button id="btnAddReadingPlan" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Reading Plan</Button> : undefined}
        >
          <Stack gap={4}>
            <MetricGrid id="mtrReadingPlans" items={tiles} />
            <Grid cols={4} align="center">
              <InputField id="txtSearchReadingPlans" type="search" label="Search Reading Plans" hideLabel placeholder="Search reading plans..." startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value) }} />
              <Row gap={2}>
                <Grow>
                  <Dropdown
                    name="ddlReadingPlanStatus"
                    label="Status"
                    hideLabel
                    options={STATUS_OPTIONS}
                    value={status}
                    searchable={false}
                    clearable={false}
                    onValueChange={(next) => { if (next === 'all' || NOVENA_STAGES.some((stage) => stage.key === next)) setStatus(next as StatusFilter) }}
                  />
                </Grow>
              </Row>
            </Grid>
            <Show when={isLoading}><Skeleton height="lg" /></Show>
            <Show when={!isLoading && !error && visible.length === 0}>
              <EmptyState title="No Reading Plans" description="Add a plan with one passage for each day." icon={<Icon as={BookOpen} />} />
            </Show>
            <Grid cols="pair-lg" align="stretch">
            {visible.map((row) => {
              const key = intToText(row.id)
              return (
                <Card
                  key={row.id}
                  id={`cardReadingPlan${key}`}
                  title={row.title}
                  description={row.description ?? undefined}
                  leading={<IconBadge icon={<Icon as={BookOpen} />} size="lg" />}
                  actions={<Badge tone={stageInfo(row).tone}>{stageInfo(row).label}</Badge>}
                  footer={(
                    <Row gap={1} wrap>
                      <Button id={`btnViewReadingPlan${key}`} size="xs" variant="ghost" startIcon={<Icon as={Eye} size="xs" />} onClick={() => { setViewing(row) }}>View Details</Button>
                      <Show when={canWrite}>
                        <Button id={`btnEditReadingPlan${key}`} size="xs" variant="ghost" startIcon={<Icon as={Pencil} size="xs" />} onClick={() => { setEditing(row) }}>Edit</Button>
                        <Button id={`btnDeleteReadingPlan${key}`} size="xs" variant="ghost" startIcon={<Icon as={Trash2} size="xs" />} onClick={() => { setToDelete(row) }}>Delete</Button>
                      </Show>
                    </Row>
                  )}
                >
                  <Grid cols={4} gap={3}>
                    {fact('Start Date', formatDate(row.startDate))}
                    {fact('End Date', formatDate(row.endDate))}
                    {fact('Passages', intToText(row.itemCount))}
                    {fact('Members Reading', intToText(row.readerCount))}
                  </Grid>
                </Card>
              )
            })}
            </Grid>
            <Show when={!isLoading && visible.length > 0}>
              <Text id="txtReadingPlansShowing" size="sm" tone="muted">{`Showing ${intToText(visible.length)} reading ${visible.length === 1 ? 'plan' : 'plans'}`}</Text>
            </Show>
          </Stack>
        </Card>
      </Show>      {viewing ? <ReadingPlanViewModal pageTitle={pageTitle} row={viewing} onClose={() => { setViewing(null) }} /> : null}
      {adding ? <ReadingPlanModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <ReadingPlanModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteReadingPlan"
        open={toDelete !== null}
        title="Delete Reading Plan"
        message="Are you sure to delete this reading plan?"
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












