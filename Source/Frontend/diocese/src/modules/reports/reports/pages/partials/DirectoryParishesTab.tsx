import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useDirectoryParishes } from '../../hooks/useReports'
import type { DirectoryParish } from '../../types/Report.types'
import { REPORT_TITLES, toReportQuery } from '../../utils/reportUtils'

/** The Parishes tab of the Directory: every parish with its city, state, contacts, vicariate and pastors, paged, sorted and searched on the server. */
export function DirectoryParishesTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query = toReportQuery(state)
  const { list, loadAll } = useDirectoryParishes(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DirectoryParish>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorFn: (parish) => parish.code ?? '-' },
    { id: 'city', header: 'City', accessorFn: (parish) => parish.city ?? '-' },
    { id: 'stateName', header: 'State', accessorFn: (parish) => parish.stateName ?? '-', enableSorting: false },
    { id: 'phone', header: 'Phone', accessorFn: (parish) => formatPhoneDisplay(parish.phone) || '-', enableSorting: false },
    { id: 'email', header: 'Email', accessorFn: (parish) => parish.email ?? '-', enableSorting: false },
    { id: 'vicariate', header: 'Deanery', accessorFn: (parish) => parish.vicariateName ?? '-' },
    { id: 'pastors', header: 'Pastors', accessorFn: (parish) => parish.pastors ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <ReportTable
      id="tblDirectoryParishes"
      pageTitle={REPORT_TITLES.directory}
      columns={columns}
      page={list.data}
      loading={list.isLoading || list.isFetching}
      error={list.error}
      state={state}
      onStateChange={setState}
      loadAll={loadAll}
      exportFileName="directory-parishes"
      getRowId={(row) => String(row.id)}
      printSubtitle={['Parishes']}
      onPrintChange={onPrintChange}
      emptyTitle="No Parishes Found"
      emptyDescription="Try a different search."
    />
  )
  //#endregion
}
