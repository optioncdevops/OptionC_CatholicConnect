import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { useNavigate } from 'react-router-dom'
import { ArrowLeft, ShieldCheck } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useInstitutionReport, useInstitutionReportOptions } from '../hooks/useInstitutionReport'
import type { InstitutionReportFilter, InstitutionReportRow } from '../types/InstitutionReport.types'
import { INSTITUTION_COMPLIANCE_PATH } from '../utils/institutionComplianceUtils'
import { INSTITUTION_PATHS } from '../utils/institutionUtils'
import {
  EMPTY_INSTITUTION_REPORT_FILTER,
  INSTITUTION_REPORT_TITLE,
  INSTITUTION_STATUS_OPTIONS,
  institutionHeadText,
  institutionStatusText,
  toInstitutionReportOptions,
  toInstitutionReportQuery,
} from '../utils/institutionReportUtils'

/**
 * Institution Report (Institutions phase IN4; reached with View Report on the Institutions list, feature 8, Provincial only): the institutions the congregation owns through the
 * presences of the signed-in scope, in every diocese, with the diocese, type, located-in parish, head, current staff, staff who can sign in, dates and status, paged, sorted and
 * searched (name or code prefix) on the server. The Type, Located In Parish and Status filters apply at once. Export writes the whole filtered list.
 */
export default function InstitutionReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filter, setFilter] = useState<InstitutionReportFilter>(EMPTY_INSTITUTION_REPORT_FILTER)
  //#endregion

  //#region Functions
  const { list, loadAll } = useInstitutionReport(toInstitutionReportQuery(state, filter))
  const options = useInstitutionReportOptions()
  const typeOptions = useMemo(() => toInstitutionReportOptions(options.data?.types ?? []), [options.data])
  const parishOptions = useMemo(() => toInstitutionReportOptions(options.data?.parishes ?? []), [options.data])
  //#endregion

  //#region Handlers
  const handleFilter = (name: keyof InstitutionReportFilter) => (value: string | null) => {
    setFilter({ ...filter, [name]: value ?? '' })
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionReportRow>[]>(() => [
    { id: 'name', header: 'Institution', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorFn: (row) => row.code ?? '-' },
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'type', header: 'Type', accessorKey: 'institutionTypeName' },
    { id: 'owner', header: 'Owner', accessorKey: 'ownerName' },
    { id: 'parish', header: 'Located In Parish', accessorFn: (row) => row.locatedInParishName ?? '-' },
    { id: 'head', header: 'Head', accessorFn: (row) => institutionHeadText(row.headName, row.headJobRole), enableSorting: false },
    { id: 'staff', header: 'Current Staff', accessorKey: 'staffCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'signIn', header: 'Staff Who Can Sign In', accessorKey: 'signInCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'establishedOn', header: 'Established On', accessorFn: (row) => (row.establishedOn === null ? '-' : formatDate(row.establishedOn)) },
    { id: 'closedOn', header: 'Closed On', accessorFn: (row) => (row.closedOn === null ? '-' : formatDate(row.closedOn)) },
    { id: 'status', header: 'Status', accessorFn: (row) => institutionStatusText(row.isActive) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={INSTITUTION_REPORT_TITLE}
        actions={<Row gap={2}><Button id="btnSafeEnvironmentCompliance" variant="outline" startIcon={<Icon as={ShieldCheck} />} onClick={() => { void navigate(INSTITUTION_COMPLIANCE_PATH) }}>Safe Environment Compliance</Button><Button id="btnBackToInstitutions" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(INSTITUTION_PATHS.list) }}>Back To Institutions</Button></Row>}
      />
      <FilterBar>
        <Select id="ddlInstitutionReportType" label="Type" placeholder="All Types" clearable options={typeOptions} loading={options.isLoading} value={filter.institutionTypeId} onChange={handleFilter('institutionTypeId')} />
        <Select id="ddlInstitutionReportParish" label="Located In Parish" placeholder="All Parishes" clearable options={parishOptions} loading={options.isLoading} value={filter.locatedInParishId} onChange={handleFilter('locatedInParishId')} />
        <Select id="ddlInstitutionReportStatus" label="Status" placeholder="All" clearable searchable={false} options={INSTITUTION_STATUS_OPTIONS} value={filter.status} onChange={handleFilter('status')} />
      </FilterBar>
      <Show when={list.error}>
        <Alert tone="danger" title={INSTITUTION_REPORT_TITLE}>{errorMessage(list.error)}</Alert>
      </Show>
      <DataTable
        id="tblInstitutionReport"
        columns={columns}
        data={list.data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={list.isLoading || list.isFetching}
        exportFileName="institution-report"
        exportAll={{ load: loadAll, onError: (error) => { notify.failure(INSTITUTION_REPORT_TITLE, error) } }}
        emptyTitle="No Institutions Found"
        emptyDescription="Try a different search or filter."
        server={{ total: list.data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
