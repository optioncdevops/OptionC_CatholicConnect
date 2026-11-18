import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useDirectoryCommunities } from '../../hooks/useReports'
import type { DirectoryCommunity } from '../../types/Report.types'
import { REPORT_TITLES, toReportQuery } from '../../utils/reportUtils'

/** The Communities tab of the Directory: the active communities with their president and active member count, paged, sorted and searched on the server. */
export function DirectoryCommunitiesTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query = toReportQuery(state)
  const { list, loadAll } = useDirectoryCommunities(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DirectoryCommunity>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'president', header: 'President', accessorFn: (community) => community.president ?? '-', enableSorting: false },
    { id: 'memberCount', header: 'Active Members', accessorKey: 'memberCount', enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <ReportTable
      id="tblDirectoryCommunities"
      pageTitle={REPORT_TITLES.directory}
      columns={columns}
      page={list.data}
      loading={list.isLoading || list.isFetching}
      error={list.error}
      state={state}
      onStateChange={setState}
      loadAll={loadAll}
      exportFileName="directory-communities"
      getRowId={(row) => String(row.id)}
      searchPlaceholder="Search by community name..."
      printSubtitle={['Communities']}
      onPrintChange={onPrintChange}
      emptyTitle="No Communities Found"
      emptyDescription="Try a different search."
    />
  )
  //#endregion
}
