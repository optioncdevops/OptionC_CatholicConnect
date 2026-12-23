import { useMemo, useState } from 'react'
import { Eye, Flame, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteNovena, useNovenas } from '../../hooks/usePrayerContent'
import type { NovenaRow } from '../../types/PrayerContent.types'
import { NOVENA_STAGES, isAccessDenied, novenaStage, stageInfo } from '../../utils/prayerContentUtils'
import { ContentDetailModal } from './ContentDetailModal'
import { NovenaModal } from './NovenaModal'

interface NovenasSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The most novenas one list call returns (the API page limit). */
const NOVENA_LIST_SIZE = 100

/** Novenas in one table with a Status filter; View shows the prayer and notes. */
export function NovenasSection({ pageTitle, canWrite }: NovenasSectionProps) {
  //#region Hooks
  const remove = useDeleteNovena()
  //#endregion

  //#region States
  const [editing, setEditing] = useState<NovenaRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<NovenaRow | null>(null)
  const [viewing, setViewing] = useState<NovenaRow | null>(null)
  const [filter, setFilter] = useState('')
  const { data, isLoading, isFetching, error } = useNovenas({ pageNumber: 1, pageSize: NOVENA_LIST_SIZE, sortBy: 'startDate', sortDescending: true })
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
  const columns = useMemo<ColumnDef<NovenaRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate), enableSorting: false },
    { id: 'endDate', header: 'End Date', accessorFn: (row) => formatDate(row.endDate), enableSorting: false },
    { id: 'memberCount', header: 'Members', accessorFn: (row) => intToText(row.memberCount), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? stageInfo(row).label : 'Inactive'), enableSorting: false, cell: ({ row }) => <Badge tone={row.original.isActive ? stageInfo(row.original).tone : 'warning'}>{row.original.isActive ? stageInfo(row.original).label : 'Inactive'}</Badge> },
    actionsColumn<NovenaRow>((row) => [
      { key: 'view', id: 'menuItemViewNovena', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
      ...(canWrite
        ? [
          { key: 'edit', id: 'menuItemEditNovena', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteNovena', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} actions={canWrite && !isAccessDenied(error) ? <Button id="btnAddNovena" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Novena</Button> : undefined} />
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <DataTable
          id="tblNovenas"
          columns={columns}
          data={rows}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="novenas"
          emptyTitle="No Novenas"
          emptyDescription="Add the novenas your parish prays together."
          filters={<Select id="filterNovenaStage" label="Status" placeholder="All" value={filter} onChange={(value) => { setFilter(value ?? '') }} options={NOVENA_STAGES.map((stage) => ({ value: stage.key, label: stage.label }))} />}
        />
      </Show>
      {viewing ? (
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
