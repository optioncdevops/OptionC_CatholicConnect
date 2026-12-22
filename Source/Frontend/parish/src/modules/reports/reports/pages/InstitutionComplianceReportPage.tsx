import { FigureBand } from '@app/components/portal'
import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { useNavigate } from 'react-router-dom'
import { ArrowLeft, Building2, ShieldCheck, TriangleAlert, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Skeleton } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useInstitutionCompliance, useInstitutionComplianceSummary } from '../hooks/useInstitutionCompliance'
import { useInstitutionReportOptions } from '../hooks/useInstitutionReport'
import type { InstitutionComplianceFilter, InstitutionComplianceRow } from '../types/InstitutionCompliance.types'
import {
  EMPTY_INSTITUTION_COMPLIANCE_FILTER,
  INSTITUTION_COMPLIANCE_STATUS_OPTIONS,
  INSTITUTION_COMPLIANCE_TITLE,
  toInstitutionComplianceQuery,
} from '../utils/institutionComplianceUtils'
import { INSTITUTION_OWNER_OPTIONS, INSTITUTION_REPORT_PATH, toInstitutionReportOptions } from '../utils/institutionReportUtils'

/**
 * Safe Environment Compliance (Institutions phase IN5, IN5-10; opened from the Institution Report, feature 128, the right of the Institution Report): The active institutions the parish and its missions own, are located in or support, each with its current staff and how many are
 * Compliant, Due Soon (renewal within 90 days), Expired or Not Cleared, paged, sorted and searched (name or code prefix) on the server, with the totals above. Counts only:
 * no person's name, date or record leaves the institution. Export writes the whole filtered list.
 */
export default function InstitutionComplianceReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const summary = useInstitutionComplianceSummary()
  const options = useInstitutionReportOptions()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filter, setFilter] = useState<InstitutionComplianceFilter>(EMPTY_INSTITUTION_COMPLIANCE_FILTER)
  //#endregion

  //#region Functions
  const { list, loadAll } = useInstitutionCompliance(toInstitutionComplianceQuery(state, filter))
  const typeOptions = useMemo(() => toInstitutionReportOptions(options.data?.types ?? []), [options.data])
  const totals = summary.data
  //#endregion

  //#region Handlers
  const handleFilter = (name: keyof InstitutionComplianceFilter) => (value: string | null) => {
    setFilter({ ...filter, [name]: value ?? '' })
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionComplianceRow>[]>(() => [
    { id: 'name', header: 'Institution', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorFn: (row) => row.code ?? '-' },
    { id: 'type', header: 'Type', accessorKey: 'institutionTypeName' },
    { id: 'owner', header: 'Owner', accessorKey: 'ownerName' },
    { id: 'staff', header: 'Current Staff', accessorKey: 'currentStaff', meta: { align: 'right' } },
    { id: 'compliant', header: 'Compliant', accessorKey: 'compliant', enableSorting: false, meta: { align: 'right' } },
    { id: 'dueSoon', header: 'Due Soon', accessorKey: 'dueSoon', enableSorting: false, meta: { align: 'right' } },
    { id: 'expired', header: 'Expired', accessorKey: 'expired', enableSorting: false, meta: { align: 'right' } },
    { id: 'notCleared', header: 'Not Cleared', accessorKey: 'notCleared', enableSorting: false, meta: { align: 'right' } },
    { id: 'compliance', header: 'Compliant %', accessorFn: (row) => intToText(row.compliantPercent), meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={INSTITUTION_COMPLIANCE_TITLE}
        actions={<Button id="btnBackToInstitutionReport" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(INSTITUTION_REPORT_PATH) }}>Back To Institution Report</Button>}
      />
      <Show when={summary.error}>
        <Alert tone="danger" title={INSTITUTION_COMPLIANCE_TITLE}>{errorMessage(summary.error)}</Alert>
      </Show>
      <Show when={summary.isLoading}>
        <Grid cols="kpi">
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Grid>
      </Show>
      <Show when={totals}>
        <FigureBand
          id="secInstitutionComplianceReportPageFigures"
          items={[
            { id: 'crdInstitutionComplianceReportInstitutions', label: 'Institutions', value: intToText(totals?.institutions ?? 0), icon: <Icon as={Building2} />, hint: `${intToText(totals?.institutionsNeedingAttention ?? 0)} need attention`, zero: !totals?.institutions },
            { id: 'crdInstitutionComplianceReportCurrentStaff', label: 'Current Staff', value: intToText(totals?.currentStaff ?? 0), icon: <Icon as={Users} />, tone: 'info', zero: !totals?.currentStaff },
            { id: 'crdInstitutionComplianceReportCompliant', label: 'Compliant', value: intToText(totals?.compliant ?? 0), icon: <Icon as={ShieldCheck} />, hint: `${intToText(totals?.dueSoon ?? 0)} due soon`, zero: !totals?.compliant },
            { id: 'crdInstitutionComplianceReportExpiredOrNotCleared', label: 'Expired Or Not Cleared', value: intToText((totals?.expired ?? 0) + (totals?.notCleared ?? 0)), icon: <Icon as={TriangleAlert} />, tone: 'danger', zero: !totals?.expired && !totals?.notCleared },
          ]}
        />
      </Show>
      <FilterBar>
        <Select id="ddlInstitutionComplianceOwner" label="Owner" placeholder="All Owners" clearable options={INSTITUTION_OWNER_OPTIONS} value={filter.sponsorKind} onChange={handleFilter('sponsorKind')} />
        <Select id="ddlInstitutionComplianceType" label="Type" placeholder="All Types" clearable options={typeOptions} loading={options.isLoading} value={filter.institutionTypeId} onChange={handleFilter('institutionTypeId')} />
        <Select id="ddlInstitutionComplianceStatus" label="Compliance" placeholder="All" clearable options={INSTITUTION_COMPLIANCE_STATUS_OPTIONS} value={filter.complianceStatus} onChange={handleFilter('complianceStatus')} />
      </FilterBar>
      <Show when={list.error}>
        <Alert tone="danger" title={INSTITUTION_COMPLIANCE_TITLE}>{errorMessage(list.error)}</Alert>
      </Show>
      <DataTable
        id="tblInstitutionCompliance"
        columns={columns}
        data={list.data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={list.isLoading || list.isFetching}
        exportFileName="safe-environment-compliance"
        exportAll={{ load: loadAll, onError: (error) => { notify.failure(INSTITUTION_COMPLIANCE_TITLE, error) } }}
        emptyTitle="No Institutions Found"
        emptyDescription="Try a different search or filter."
        server={{ total: list.data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
