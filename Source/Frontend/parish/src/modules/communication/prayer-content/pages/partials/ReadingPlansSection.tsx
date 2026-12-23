import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteReadingPlan, useReadingPlans } from '../../hooks/usePrayerContent'
import type { ReadingPlanRow } from '../../types/PrayerContent.types'
import { NOVENA_STAGES, isAccessDenied, novenaStage, stageInfo } from '../../utils/prayerContentUtils'
import { ReadingPlanModal } from './ReadingPlanModal'
import { ReadingPlanViewModal } from './ReadingPlanViewModal'

interface ReadingPlansSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The most plans one list call returns (the API page limit). */
const PLAN_LIST_SIZE = 100

/** Reading Plans in one table with a Status filter; View Details shows the passages. The member sees the plan of today on the Bible Readings tab. */
export function ReadingPlansSection({ pageTitle, canWrite }: ReadingPlansSectionProps) {
  //#region Hooks
  const remove = useDeleteReadingPlan()
  //#endregion

  //#region States
  const [editing, setEditing] = useState<ReadingPlanRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<ReadingPlanRow | null>(null)
  const [viewing, setViewing] = useState<ReadingPlanRow | null>(null)
  const [filter, setFilter] = useState('')
  const { data, isLoading, isFetching, error } = useReadingPlans({ pageNumber: 1, pageSize: PLAN_LIST_SIZE, sortBy: 'startDate', sortDescending: true })
  //#endregion

  //#region Functions
  const rows = useMemo(() => (data?.items ?? []).filter((row) => filter === '' || novenaStage(row) === filter), [data, filter])
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ReadingPlanRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate), enableSorting: false },
    { id: 'endDate', header: 'End Date', accessorFn: (row) => formatDate(row.endDate), enableSorting: false },
    { id: 'itemCount', header: 'Passages', accessorFn: (row) => intToText(row.itemCount), enableSorting: false },
    { id: 'readerCount', header: 'Members Reading', accessorFn: (row) => intToText(row.readerCount), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => stageInfo(row).label, enableSorting: false, cell: ({ row }) => <Badge tone={stageInfo(row.original).tone}>{stageInfo(row.original).label}</Badge> },
    actionsColumn<ReadingPlanRow>((row) => [
      { key: 'view', id: 'menuItemViewReadingPlan', label: 'View Details', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
      ...(canWrite
        ? [
          { key: 'edit', id: 'menuItemEditReadingPlan', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteReadingPlan', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} actions={canWrite && !isAccessDenied(error) ? <Button id="btnAddReadingPlan" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Reading Plan</Button> : undefined} />
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <DataTable
          id="tblReadingPlans"
          columns={columns}
          data={rows}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="reading-plans"
          emptyTitle="No Reading Plans"
          emptyDescription="Add a plan with one passage for each day."
          filters={<Select id="filterReadingPlanStage" label="Status" placeholder="All" value={filter} onChange={(value) => { setFilter(value ?? '') }} options={NOVENA_STAGES.map((stage) => ({ value: stage.key, label: stage.label }))} />}
        />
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
