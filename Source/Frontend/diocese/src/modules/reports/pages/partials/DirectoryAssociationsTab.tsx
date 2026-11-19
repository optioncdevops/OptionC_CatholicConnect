import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useDirectoryAssociations } from '../../hooks/useReports'
import type { DirectoryAssociation } from '../../types/Report.types'
import { REPORT_TITLES, toReportQuery } from '../../utils/reportUtils'

/** The Associations tab of the Directory: the active associations with their office-bearers and active member count, paged, sorted and searched on the server. */
export function DirectoryAssociationsTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query = toReportQuery(state)
  const { list, loadAll } = useDirectoryAssociations(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DirectoryAssociation>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'officeBearers', header: 'Office Bearers', accessorFn: (association) => association.officeBearers ?? '-', enableSorting: false },
    { id: 'memberCount', header: 'Active Members', accessorKey: 'memberCount', enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <ReportTable
      id="tblDirectoryAssociations"
      pageTitle={REPORT_TITLES.directory}
      columns={columns}
      page={list.data}
      loading={list.isLoading || list.isFetching}
      error={list.error}
      state={state}
      onStateChange={setState}
      loadAll={loadAll}
      exportFileName="directory-associations"
      getRowId={(row) => String(row.id)}
      searchPlaceholder="Search by association name..."
      printSubtitle={['Associations']}
      onPrintChange={onPrintChange}
      emptyTitle="No Associations Found"
      emptyDescription="Try a different search."
    />
  )
  //#endregion
}
