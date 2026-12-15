import { useCallback, useMemo, useState } from 'react'
import { Eye, ListChecks, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, RowActionsMenu, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteReadingPlan, useReadingPlans } from '../../hooks/usePrayerContent'
import type { ReadingPlanRow } from '../../types/PrayerContent.types'
import { isAccessDenied, toPrayerContentQuery } from '../../utils/prayerContentUtils'
import { ReadingPlanModal } from './ReadingPlanModal'
import { ReadingPlanViewModal } from './ReadingPlanViewModal'

interface ReadingPlansSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Reading Plans: Title, Start Date, End Date, Passages count, Status badge, and Edit / Delete. The member sees the plan of today on the Bible Readings tab. */
export function ReadingPlansSection({ pageTitle, canWrite }: ReadingPlansSectionProps) {
  //#region Hooks
  const remove = useDeleteReadingPlan()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [viewing, setViewing] = useState<ReadingPlanRow | null>(null)
  const [editing, setEditing] = useState<ReadingPlanRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<ReadingPlanRow | null>(null)
  const { data, isLoading, isFetching, error } = useReadingPlans(toPrayerContentQuery(state))
  //#endregion

  //#region Functions
  const rowActions = useCallback((row: ReadingPlanRow): RowActionItem[] => [
    { key: 'view', id: 'menuItemViewReadingPlan', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
    ...(canWrite
    ? [
        { key: 'edit', id: 'menuItemEditReadingPlan', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
        { key: 'delete', id: 'menuItemDeleteReadingPlan', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
      ]
    : []),
  ], [canWrite])
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ReadingPlanRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'endDate', header: 'End Date', accessorFn: (row) => formatDate(row.endDate), enableSorting: false },
    { id: 'itemCount', header: 'Passages', accessorFn: (row) => intToText(row.itemCount), enableSorting: false },
    { id: 'readerCount', header: 'Members Reading', accessorFn: (row) => intToText(row.readerCount), enableSorting: false },
    {
      id: 'isActive',
      header: 'Status',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      enableSorting: false,
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    actionsColumn<ReadingPlanRow>(rowActions, (row) => row.title),
  ], [rowActions])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <Card
          id="cardReadingPlans"
          title="Reading Plans"
          description="Create the reading plans members follow on the Bible Readings tab: one passage for each day."
          icon={<Icon as={ListChecks} />}
          header="band"
          actions={canWrite ? <Button id="btnAddReadingPlan" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add</Button> : undefined}
        >
          <DataTable
            id="tblReadingPlans"
            embedded
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            onRowClick={(row) => { setViewing(row) }}
            loading={isLoading || isFetching}
            exportFileName="reading-plans"
            emptyTitle="No Reading Plans"
            emptyDescription="Add a plan with one passage for each day."
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            mobileCard={(row) => (
              <Stack gap={2}>
                <Row justify="between" align="start" gap={2}>
                  <Text weight="semibold">{row.title}</Text>
                  <Badge tone={row.isActive ? 'success' : 'neutral'}>{row.isActive ? 'Active' : 'Inactive'}</Badge>
                </Row>
                <Row justify="between" align="center" gap={2}>
                  <Text size="xs" tone="muted">{`${formatDate(row.startDate)} - ${formatDate(row.endDate)} · ${intToText(row.itemCount)} passages · ${intToText(row.readerCount)} reading`}</Text>
                    <RowActionsMenu rowDomId={`tblReadingPlansRow${intToText(row.id)}`} suffix={intToText(row.id)} rowLabel={row.title} items={rowActions(row)} />
  
                </Row>
              </Stack>
            )}
          />
        </Card>
      </Show>
      {viewing ? <ReadingPlanViewModal pageTitle={pageTitle} row={viewing} onClose={() => { setViewing(null) }} /> : null}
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
