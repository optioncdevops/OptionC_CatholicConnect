import { useCallback, useMemo, useState } from 'react'
import { Download, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Heading, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { toPascalCase, valueToText } from '@app/utilities/valueConvert'
import { useDeleteStaffCredential, useDownloadTrackingCopy, useStaffCredentials } from '../../hooks/useStaffTracking'
import type { CredentialKind, StaffCredentialRow } from '../../types/StaffTracking.types'
import { CREDENTIAL_KIND, CREDENTIAL_KIND_NAMES, expiryStatusOf, toCredentialQuery } from '../../utils/staffTrackingUtils'
import { StaffCredentialModal } from './StaffCredentialModal'

export interface StaffCredentialTableProps {
  staffId: number
  kind: CredentialKind
  /** The title above the table ("Licences", "Certifications", "Catechist Certifications"). */
  title: string
  pageTitle: string
  canWrite: boolean
}

/** The credentials of one kind of the person, paged and sorted on the server (soonest expiry first), with Add, Edit, Download Copy and Delete (feature 12). */
export function StaffCredentialTable({ staffId, kind, title, pageTitle, canWrite }: StaffCredentialTableProps) {
  //#region Hooks
  const remove = useDeleteStaffCredential()
  const { mutate: downloadFile, isPending: isDownloading } = useDownloadTrackingCopy()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [target, setTarget] = useState<number>()
  const [toDelete, setToDelete] = useState<StaffCredentialRow | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useStaffCredentials(toCredentialQuery(state, staffId, kind))
  const key = toPascalCase(CREDENTIAL_KIND_NAMES[kind])
  //#endregion

  //#region Handlers
  const handleDownload = useCallback((row: StaffCredentialRow) => {
    downloadFile({ kind: 'credential', id: row.id }, {
      onSuccess: (file) => { downloadBlob(file, row.originalFileName ?? '') },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [downloadFile, pageTitle])

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StaffCredentialRow>[]>(() => [
    { id: 'type', header: 'Type', accessorKey: 'credentialTypeName' },
    { id: 'number', header: 'Number', accessorFn: (row) => row.number ?? '-' },
    { id: 'issuedBy', header: 'Issued By', accessorFn: (row) => row.issuedBy ?? '-', enableSorting: false },
    ...(kind === CREDENTIAL_KIND.catechist
      ? [
          { id: 'level', header: 'Level', accessorFn: (row: StaffCredentialRow) => row.level ?? '-', enableSorting: false },
          { id: 'hours', header: 'Hours', accessorFn: (row: StaffCredentialRow) => valueToText(row.hours), enableSorting: false, meta: { align: 'right' as const } },
        ]
      : []),
    { id: 'issuedOn', header: 'Issued On', accessorFn: (row) => formatDate(row.issuedOn) },
    { id: 'expiresOn', header: 'Expires On', accessorFn: (row) => (row.expiresOn ? formatDate(row.expiresOn) : 'Does Not Expire') },
    { id: 'status', header: 'Status', enableSorting: false, cell: ({ row }) => <Badge tone={expiryStatusOf(row.original.expiryStatus).tone}>{expiryStatusOf(row.original.expiryStatus).label}</Badge> },
    actionsColumn<StaffCredentialRow>((row) => [
      ...(row.originalFileName ? [{ key: 'download', id: 'menuItemDownloadCredential', label: 'Download Copy', icon: <Icon as={Download} />, onSelect: () => { handleDownload(row) } }] : []),
      ...(canWrite
        ? [
            { key: 'edit', id: 'menuItemEditCredential', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setTarget(row.id) } },
            { key: 'delete', id: 'menuItemDeleteCredential', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [canWrite, handleDownload, kind])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Row gap={2} justify="between">
        <Heading level={3}>{title}</Heading>
        <Show when={canWrite}>
          <Button id={`btnAdd${key}`} startIcon={<Icon as={Plus} />} onClick={() => { setTarget(0) }}>{`Add ${CREDENTIAL_KIND_NAMES[kind]}`}</Button>
        </Show>
      </Row>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id={`tbl${key}`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching || isDownloading}
        columnMenu={false}
        emptyTitle={`No ${title}`}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <StaffCredentialModal target={target} staffId={staffId} kind={kind} pageTitle={pageTitle} onClose={() => { setTarget(undefined) }} />
      <ConfirmDialog
        id={`dlgDelete${key}`}
        open={toDelete !== null}
        title={`Delete ${CREDENTIAL_KIND_NAMES[kind]}`}
        message="Are you sure to delete this record and its copy? This cannot be undone."
        recordName={toDelete?.credentialTypeName}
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
