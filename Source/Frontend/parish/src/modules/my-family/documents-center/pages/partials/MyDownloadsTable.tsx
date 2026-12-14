import { useMemo, useState } from 'react'
import { Download } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useMyDownloads } from '../../hooks/useDocumentCenter'
import type { MyDownloadRow } from '../../types/DocumentCenter.types'
import { toMyDownloadQuery } from '../../utils/documentCenterUtils'

export interface MyDownloadsTableProps {
  pageTitle: string
  /** The document being downloaded, whose Download Again waits. */
  downloadingId: number | undefined
  onDownloadAgain: (row: MyDownloadRow) => void
}

/**
 * My Downloads of the Documents Center: the person's own downloads (title, category, language, when), newest first, paged, sorted and searched (on the title) on the
 * server; Download Again only while the document can still be downloaded.
 */
export function MyDownloadsTable({ pageTitle, downloadingId, onDownloadAgain }: MyDownloadsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useMyDownloads(toMyDownloadQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyDownloadRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'language', header: 'Language', accessorFn: (row) => (row.languageName === '' ? '-' : row.languageName), enableSorting: false },
    { id: 'newest', header: 'Downloaded At', accessorFn: (row) => formatUtcDateTime(row.downloadedAt) },
    actionsColumn<MyDownloadRow>((row) => (row.canDownloadAgain
      ? [{ key: 'downloadAgain', id: 'menuItemDownloadAgain', label: 'Download Again', icon: <Icon as={Download} />, disabled: downloadingId === row.id, onSelect: () => { onDownloadAgain(row) } }]
      : [])),
  ], [downloadingId, onDownloadAgain])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMyDownloads"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.activityId)}
        loading={isLoading || isFetching}
        columnMenu={false}
        hidePrint
        emptyTitle="No Downloads Yet"
        emptyDescription={data?.statusMessage}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
