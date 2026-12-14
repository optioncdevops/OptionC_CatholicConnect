import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select, type FieldOption } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useExpiringDocuments } from '../../hooks/useDocumentLibrary'
import type { DocumentLookup, ExpiringDocumentRow } from '../../types/DocumentLibrary.types'
import { isPublishedDocument, lookupName, toExpiringDocumentQuery } from '../../utils/documentLibraryUtils'

export interface ExpiringDocumentsReportProps {
  pageTitle: string
  /** The Category choices (the active categories). */
  categories: readonly FieldOption[]
  /** The statuses, for the Status column. */
  statuses: readonly DocumentLookup[] | undefined
}

/** The Expiring Soon tab of Document Reports: the documents whose expiry day is ahead, soonest first, by category, paged, sorted and searched on the server. */
export function ExpiringDocumentsReport({ pageTitle, categories, statuses }: ExpiringDocumentsReportProps) {
  //#region States
  const [categoryId, setCategoryId] = useState('')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useExpiringDocuments(toExpiringDocumentQuery(categoryId, state))
  //#endregion

  //#region Handlers
  const changeCategory = (value: string | null) => {
    setCategoryId(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ExpiringDocumentRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => lookupName(statuses, row.status),
      enableSorting: false,
      cell: ({ row }) => <Badge tone={isPublishedDocument(row.original.status) ? 'success' : 'neutral'}>{lookupName(statuses, row.original.status)}</Badge>,
    },
    { id: 'featured', header: 'Featured', accessorFn: (row) => (row.isFeatured ? 'Yes' : 'No'), enableSorting: false },
    { id: 'expireOn', header: 'Expire On', accessorFn: (row) => formatDate(row.expireOn) },
    { id: 'daysLeft', header: 'Days Left', accessorFn: (row) => intToText(row.daysLeft), enableSorting: false, meta: { align: 'right' } },
  ], [statuses])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblExpiringDocuments"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="expiring-documents"
        filters={<Select id="filterExpiringCategory" label="Category" placeholder="All" value={categoryId} onChange={changeCategory} options={categories} />}
        emptyTitle="No Documents Found"
        emptyDescription="No document of this category or search has an expiry day ahead."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
