import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useDioceseDirectory } from '../hooks/useCatholicSchools'
import type { UsDiocese } from '../types/CatholicSchool.types'

const PAGE_TITLE = 'Diocese Directory'

/**
 * The contact list of every diocese of the United States from the legacy school system (legacy `/us-diocese-directory`; menu "Diocese" >
 * "Diocese Directory", feature 45). Read only; about two hundred rows, so the table pages and searches in the browser.
 */
export default function DioceseDirectoryPage() {
  //#region Hooks
  const { data, isLoading, isFetching, error } = useDioceseDirectory()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<UsDiocese>[]>(() => [
    { id: 'name', header: 'Diocese', accessorKey: 'name' },
    { id: 'phone', header: 'Phone', accessorKey: 'phone', enableSorting: false },
    { id: 'fax', header: 'Fax', accessorKey: 'fax', enableSorting: false },
    { id: 'website', header: 'Website', accessorKey: 'website', enableSorting: false },
    { id: 'address', header: 'Address', accessorKey: 'address', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDioceseDirectory"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => row.key}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by diocese name..."
        exportFileName="diocese-directory"
        emptyTitle="No Records Found"
        emptyDescription="The school system lists no diocese."
      />
    </Stack>
  )
  //#endregion
}
