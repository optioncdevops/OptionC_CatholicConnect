import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Modal } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useFileAccessLog } from '../../hooks/useFileLibrary'
import type { FileAccess, LibraryFile } from '../../types/FileLibrary.types'

export interface FileAccessLogModalProps {
  /** The file whose log is shown; `null` keeps the dialog closed. */
  file: LibraryFile | null
  pageTitle: string
  onClose: () => void
}

/**
 * The access log of one file (legacy "Access history logs" modal): the school staff who opened it, first and last time, by school and name.
 * The legacy API answers the whole log at once (up to a few thousand people), so the table pages and searches in the browser.
 */
export function FileAccessLogModal({ file, pageTitle, onClose }: FileAccessLogModalProps) {
  //#region Hooks
  const log = useFileAccessLog(file?.id)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FileAccess>[]>(() => [
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorKey: 'lastName' },
    { id: 'school', header: 'School', accessorKey: 'school' },
    { id: 'firstAccessed', header: 'First Accessed', accessorKey: 'firstAccessed', cell: ({ row }) => formatDateTime(row.original.firstAccessed) },
    { id: 'lastAccessed', header: 'Last Accessed', accessorKey: 'lastAccessed', cell: ({ row }) => formatDateTime(row.original.lastAccessed) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgFileAccessLog" open={file !== null} onClose={onClose} title={`${file?.title ?? ''} Access Log`} size="xl">
      <Stack gap={4}>
        <Show when={log.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(log.error)}</Alert>
        </Show>
        <DataTable
          level="secondary"
          id="tblFileAccessLog"
          columns={columns}
          data={log.data?.users ?? []}
          getRowId={(row) => row.key}
          loading={log.isLoading || log.isFetching}
          searchPlaceholder="Search by name or school..."
          exportFileName="file-access-log"
          columnMenu={false}
          emptyTitle="No Access Recorded"
          emptyDescription="Nobody has opened this file yet."
        />
      </Stack>
    </Modal>
  )
  //#endregion
}
