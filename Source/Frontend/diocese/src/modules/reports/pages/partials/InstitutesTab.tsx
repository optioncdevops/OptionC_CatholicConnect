import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useInstituteReport } from '../../hooks/useReports'
import type { InstituteReportRow } from '../../types/Report.types'
import { REPORT_TITLES, activeText, toReportQuery } from '../../utils/reportUtils'

/** The Institutes tab of the Institute Report: the institutes of the diocese with who manages them, their status and their member count, paged, sorted and searched on the server. */
export function InstitutesTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query = toReportQuery(state)
  const { list, loadAll } = useInstituteReport(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstituteReportRow>[]>(() => [
    { id: 'name', header: 'Institute Name', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorFn: (institute) => institute.code ?? '-' },
    { id: 'manageBy', header: 'Managed By', accessorFn: (institute) => institute.manageByName ?? '-' },
    { id: 'isActive', header: 'Status', accessorFn: (institute) => activeText(institute.isActive) },
    { id: 'memberCount', header: 'Members', accessorKey: 'memberCount', enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <ReportTable
      id="tblReportInstitutes"
      pageTitle={REPORT_TITLES.institutes}
      columns={columns}
      page={list.data}
      loading={list.isLoading || list.isFetching}
      error={list.error}
      state={state}
      onStateChange={setState}
      loadAll={loadAll}
      exportFileName="institutes"
      getRowId={(row) => String(row.id)}
      searchPlaceholder="Search by name or code..."
      printSubtitle={['Institutes']}
      onPrintChange={onPrintChange}
      emptyTitle="No Institutes Found"
      emptyDescription="Try a different search."
    />
  )
  //#endregion
}
