import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, TextLink } from '@app/components/ui'
import { useDeleteResource, useResources } from '../../hooks/usePrayerContent'
import type { ResourceRow } from '../../types/PrayerContent.types'
import { isAccessDenied, resourceKindLabel } from '../../utils/prayerContentUtils'
import { intToText } from '@app/utilities/valueConvert'
import { ResourceModal } from './ResourceModal'

interface ResourcesSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The most resources one list call returns (the API page limit). */
const RESOURCE_LIST_SIZE = 100

const SOURCE_OPTIONS = [
  { value: 'churchWide', label: 'Church-Wide' },
  { value: 'parish', label: 'Parish' },
]

/** The Resource Library in one table with a Source filter; a church-wide resource is read only. */
export function ResourcesSection({ pageTitle, canWrite }: ResourcesSectionProps) {
  //#region Hooks
  const remove = useDeleteResource()
  //#endregion

  //#region States
  const [editing, setEditing] = useState<ResourceRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<ResourceRow | null>(null)
  const [filter, setFilter] = useState('')
  const { data, isLoading, isFetching, error } = useResources({ pageNumber: 1, pageSize: RESOURCE_LIST_SIZE, sortBy: 'title' })
  //#endregion

  //#region Functions
  const rows = useMemo(() => (data?.items ?? []).filter((row) => filter === '' || row.isChurchWide === (filter === 'churchWide')), [data, filter])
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
  const columns = useMemo<ColumnDef<ResourceRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    { id: 'kind', header: 'Type', accessorFn: (row) => resourceKindLabel(row.kind), enableSorting: false },
    { id: 'source', header: 'Source', accessorFn: (row) => row.isChurchWide ? 'Church-Wide' : 'Parish', enableSorting: false },
    { id: 'url', header: 'Resource', accessorFn: (row) => row.url ?? (row.hasFile ? 'File Attached' : '-'), enableSorting: false, cell: ({ row }) => (row.original.url ? <TextLink id={`lnkResourceOpen${intToText(row.original.id)}`} href={row.original.url}>Open Resource</TextLink> : row.original.hasFile ? 'File Attached' : '-') },
    actionsColumn<ResourceRow>((row) => [
      ...(canWrite && !row.isChurchWide
        ? [
          { key: 'edit', id: 'menuItemEditResource', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteResource', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} actions={canWrite && !isAccessDenied(error) ? <Button id="btnAddResource" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Resource</Button> : undefined} />
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <DataTable
          id="tblResources"
          columns={columns}
          data={rows}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="resources"
          emptyTitle="No Resources"
          emptyDescription="Add the external links and parish items members see."
          filters={<Select id="filterResourceSource" label="Source" placeholder="All" value={filter} onChange={(value) => { setFilter(value ?? '') }} options={SOURCE_OPTIONS} />}
        />
      </Show>
      {adding ? <ResourceModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <ResourceModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteResource"
        open={toDelete !== null}
        title="Delete Resource"
        message="Are you sure to delete this resource?"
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
