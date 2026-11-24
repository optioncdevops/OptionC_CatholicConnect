import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Stack } from '@app/components/layout'
import { formatDate } from '@app/utilities/dateFormat'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useCongregationHouseReport } from '../../hooks/useReports'
import type { CongregationHouseReportRow } from '../../types/CongregationReport.types'
import { ACTIVE_OPTIONS, EMPTY_REPORT_FILTER, congregationText, toPlaceQuery, type CongregationReportFilter } from '../../utils/congregationReportUtils'
import { REPORT_TITLES, activeText } from '../../utils/reportUtils'
import { CongregationReportFilterBar } from './CongregationReportFilterBar'

/**
 * The Houses tab of the Congregation Report: the houses of every congregation present in the diocese with their type, parish, city, Local Superior and current residents, paged,
 * sorted and searched (house or congregation name) on the server.
 */
export function CongregationHousesTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filter, setFilter] = useState<CongregationReportFilter>(EMPTY_REPORT_FILTER)
  //#endregion

  //#region Functions
  const { list, loadAll } = useCongregationHouseReport(toPlaceQuery(state, filter))
  //#endregion

  //#region Handlers
  const handleFilterChange = (next: CongregationReportFilter) => {
    setFilter(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationHouseReportRow>[]>(() => [
    { id: 'congregation', header: 'Congregation', accessorFn: (row) => congregationText(row) },
    { id: 'name', header: 'House', accessorKey: 'name' },
    { id: 'type', header: 'Type', accessorKey: 'houseTypeName' },
    { id: 'parish', header: 'Parish', accessorFn: (row) => row.parishName ?? '-' },
    { id: 'city', header: 'City', accessorFn: (row) => row.city ?? '-' },
    { id: 'localSuperior', header: 'Local Superior', accessorFn: (row) => row.localSuperiorName ?? '-', enableSorting: false },
    { id: 'residents', header: 'Residents', accessorKey: 'residentCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'establishedOn', header: 'Established On', accessorFn: (row) => (row.establishedOn === null ? '-' : formatDate(row.establishedOn)) },
    { id: 'active', header: 'Status', accessorFn: (row) => activeText(row.isActive) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <CongregationReportFilterBar
        idPart="Houses"
        filter={filter}
        onChange={handleFilterChange}
        extra={{ id: 'filterHousesActive', label: 'Status', placeholder: 'All', options: ACTIVE_OPTIONS }}
      />
      <ReportTable
        id="tblCongregationReportHouses"
        pageTitle={REPORT_TITLES.congregations}
        columns={columns}
        page={list.data}
        loading={list.isLoading || list.isFetching}
        error={list.error}
        state={state}
        onStateChange={setState}
        loadAll={loadAll}
        exportFileName="congregation-houses"
        getRowId={(row) => String(row.id)}
        searchPlaceholder="Search by house or congregation..."
        printSubtitle={['Houses']}
        onPrintChange={onPrintChange}
        emptyTitle="No Houses Found"
        emptyDescription="Try a different search or filter."
      />
    </Stack>
  )
  //#endregion
}
