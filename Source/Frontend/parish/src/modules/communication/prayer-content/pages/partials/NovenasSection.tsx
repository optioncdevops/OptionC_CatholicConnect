import { useCallback, useMemo, useState } from 'react'
import { Eye, Flame, Pencil, Plus, Trash2, CalendarClock, CircleCheck } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { RowActionsMenu, type RowActionItem } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, IconBadge, Skeleton, Tabs } from '@app/components/ui'
import { Card, MetricGrid, RowList, type MetricItem, type RowListItem } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteNovena, useNovenas } from '../../hooks/usePrayerContent'
import type { NovenaRow } from '../../types/PrayerContent.types'
import { NOVENA_STAGES, isAccessDenied, novenaStage, type NovenaStage } from '../../utils/prayerContentUtils'
import { ContentDetailModal } from './ContentDetailModal'
import { NovenaModal } from './NovenaModal'

interface NovenasSectionProps {
  pageTitle: string
  canWrite: boolean
}

type NovenaFilter = 'all' | NovenaStage

/** The most novenas one list call returns (the API page limit). */
const NOVENA_LIST_SIZE = 100

/** Novenas as summary tiles (Ongoing, Upcoming, Completed), filter tabs and the novenas grouped by stage; each row has the dates, the member count, a stage badge and a View / Edit / Delete menu. */
export function NovenasSection({ pageTitle, canWrite }: NovenasSectionProps) {
  //#region Hooks
  const remove = useDeleteNovena()
  //#endregion

  //#region States
  const [filter, setFilter] = useState<NovenaFilter>('all')
  const [viewing, setViewing] = useState<NovenaRow | null>(null)
  const [editing, setEditing] = useState<NovenaRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<NovenaRow | null>(null)
  const { data, isLoading, error } = useNovenas({ pageNumber: 1, pageSize: NOVENA_LIST_SIZE, sortBy: 'startDate', sortDescending: true })
  //#endregion

  //#region Functions
  const rowActions = useCallback((row: NovenaRow): RowActionItem[] => [
    { key: 'view', id: 'menuItemViewNovena', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
    ...(canWrite
      ? [
          { key: 'edit', id: 'menuItemEditNovena', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteNovena', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : []),
  ], [canWrite])

  const groups = useMemo(() => {
    const items = data?.items ?? []
    return NOVENA_STAGES.map((stage) => ({ ...stage, rows: items.filter((row) => novenaStage(row) === stage.key) }))
  }, [data])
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
  const count = (key: NovenaStage) => groups.find((group) => group.key === key)?.rows.length ?? 0
  const tiles: MetricItem[] = [
    { id: 'Ongoing', label: 'Ongoing', value: intToText(count('ongoing')), zero: count('ongoing') === 0, icon: <Icon as={Flame} /> },
    { id: 'Upcoming', label: 'Upcoming', value: intToText(count('upcoming')), zero: count('upcoming') === 0, icon: <Icon as={CalendarClock} /> },
    { id: 'Completed', label: 'Completed', value: intToText(count('completed')), zero: count('completed') === 0, icon: <Icon as={CircleCheck} /> },
  ]
  const visible = groups.filter((group) => (filter === 'all' || filter === group.key) && group.rows.length > 0)
  const toItem = (row: NovenaRow, stage: (typeof NOVENA_STAGES)[number]): RowListItem => ({
    id: intToText(row.id),
    primary: row.title,
    secondary: `${formatDate(row.startDate)} – ${formatDate(row.endDate)} · ${intToText(row.memberCount)} ${row.memberCount === 1 ? 'Member' : 'Members'}`,
    leading: <IconBadge icon={<Icon as={stage.key === 'completed' ? CircleCheck : stage.key === 'upcoming' ? CalendarClock : Flame} />} tone={stage.key === 'completed' ? 'info' : 'primary'} size="md" />,
    action: (
      <>
        <Show when={!row.isActive}><Badge tone="warning">Inactive</Badge></Show>
        <Badge tone={stage.tone}>{stage.label}</Badge>
        <RowActionsMenu rowDomId={`lstNovenasRow${intToText(row.id)}`} suffix={intToText(row.id)} rowLabel={row.title} items={rowActions(row)} />
      </>
    ),
  })

  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <Card
          id="cardNovenas"
          title="Novenas"
          description="Create and manage parish novenas shown to members alongside church-wide novenas."
          header="band"
          actions={canWrite ? <Button id="btnAddNovena" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Novena</Button> : undefined}
        >
          <Stack gap={4}>
            <MetricGrid id="mtrNovenas" items={tiles} />
            <Tabs
              id="tabsNovenas"
              value={filter}
              onChange={setFilter}
              items={[
                { key: 'all', label: 'All Novenas' },
                ...NOVENA_STAGES.map((stage) => ({ key: stage.key, label: stage.label })),
              ]}
            />
            <Show when={isLoading}><Skeleton height="lg" /></Show>
            <Show when={!isLoading && !error && visible.length === 0}>
              <EmptyState title="No Novenas" description="Add the novenas your parish prays together." icon={<Icon as={Flame} />} />
            </Show>
            {visible.map((group) => (
              <Stack key={group.key} gap={2}>
                <Text id={`txtNovenaGroup${group.label}`} weight="semibold">{group.heading}</Text>
                <RowList id={`lstNovenas${group.label}`} items={group.rows.map((row) => toItem(row, group))} />
              </Stack>
            ))}
          </Stack>
        </Card>
      </Show>      {viewing ? (
        <ContentDetailModal
          id="dlgViewNovena"
          title={viewing.title}
          description={`${formatDate(viewing.startDate)} – ${formatDate(viewing.endDate)}`}
          icon={<Icon as={Flame} />}
          onClose={() => { setViewing(null) }}
          facts={[
            { id: 'txtNovenaDetailStart', label: 'Start Date', value: formatDate(viewing.startDate) },
            { id: 'txtNovenaDetailEnd', label: 'End Date', value: formatDate(viewing.endDate) },
            { id: 'txtNovenaDetailStatus', label: 'Status', value: viewing.isActive ? 'Active' : 'Inactive' },
            { id: 'txtNovenaDetailMembers', label: 'Members', value: intToText(viewing.memberCount) },
            { id: 'txtNovenaDetailNote', label: 'Note', value: viewing.note },
            { id: 'txtNovenaDetailFeastNote', label: 'Feast Note', value: viewing.feastNote },
          ]}
          blocks={[{ id: 'txtNovenaDetailPrayer', label: 'Novena Prayer', value: viewing.prayer }]}
        />
      ) : null}
      {adding ? <NovenaModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <NovenaModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteNovena"
        open={toDelete !== null}
        title="Delete Novena"
        message="Are you sure to delete this novena?"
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


