import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useInstitutionReport } from '../../hooks/useReports'
import type { InstitutionReportRow } from '../../types/Report.types'
import { REPORT_TITLES, toReportQuery, yesNoText } from '../../utils/reportUtils'

/** The Institutions tab of the Institute Report: the institutions of the diocese's parishes with their parish, contact and member count, paged, sorted and searched on the server. */
export function InstitutionsTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query = toReportQuery(state)
  const { list, loadAll } = useInstitutionReport(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionReportRow>[]>(() => [
    { id: 'name', header: 'Institution Name', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorFn: (institution) => institution.code ?? '-', enableSorting: false },
    { id: 'parish', header: 'Parish', accessorFn: (institution) => institution.parishName ?? '-' },
    { id: 'city', header: 'City', accessorFn: (institution) => institution.city ?? '-', enableSorting: false },
    { id: 'isManagedByParish', header: 'Managed By Parish', accessorFn: (institution) => yesNoText(institution.isManagedByParish), enableSorting: false },
    { id: 'mobile', header: 'Mobile', accessorFn: (institution) => institution.mobile ?? '-', enableSorting: false },
    { id: 'memberCount', header: 'Members', accessorKey: 'memberCount', enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <ReportTable
      id="tblReportInstitutions"
      pageTitle={REPORT_TITLES.institutes}
      columns={columns}
      page={list.data}
      loading={list.isLoading || list.isFetching}
      error={list.error}
      state={state}
      onStateChange={setState}
      loadAll={loadAll}
      exportFileName="institutions"
      getRowId={(row) => String(row.id)}
      searchPlaceholder="Search by institution name..."
      printSubtitle={['Institutions']}
      onPrintChange={onPrintChange}
      emptyTitle="No Institutions Found"
      emptyDescription="Try a different search."
    />
  )
  //#endregion
}
