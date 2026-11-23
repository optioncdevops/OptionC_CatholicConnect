import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useDirectoryMissionParishes } from '../../hooks/useReports'
import type { DirectoryMissionParish } from '../../types/Report.types'
import { REPORT_TITLES, toReportQuery } from '../../utils/reportUtils'

/** The Mission Parishes tab of the Directory: every mission parish with its main parish and city, paged, sorted and searched on the server. */
export function DirectoryMissionParishesTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query = toReportQuery(state)
  const { list, loadAll } = useDirectoryMissionParishes(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DirectoryMissionParish>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorFn: (parish) => parish.code ?? '-', enableSorting: false },
    { id: 'parish', header: 'Parish', accessorFn: (parish) => parish.parishName ?? '-' },
    { id: 'city', header: 'City', accessorFn: (parish) => parish.city ?? '-' },
  ], [])
  //#endregion

  //#region Render
  return (
    <ReportTable
      id="tblDirectoryMissionParishes"
      pageTitle={REPORT_TITLES.directory}
      columns={columns}
      page={list.data}
      loading={list.isLoading || list.isFetching}
      error={list.error}
      state={state}
      onStateChange={setState}
      loadAll={loadAll}
      exportFileName="directory-mission-parishes"
      getRowId={(row) => String(row.id)}
      searchPlaceholder="Search by mission parish name..."
      printSubtitle={['Mission Parishes']}
      onPrintChange={onPrintChange}
      emptyTitle="No Mission Parishes Found"
      emptyDescription="Try a different search."
    />
  )
  //#endregion
}
