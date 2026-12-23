import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FileSpreadsheet, FileText } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { DataTable } from '@app/components/dataTable'
import { Grid, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, SecondaryCard, SegmentedControl } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useExportHealthReport, useHealthGovernance } from '../../hooks/useHealthDashboard'
import type { ExportFormat, GovernanceBody, GovernanceOffice, HealthPeriod } from '../../types/HealthDashboard.types'
import { HealthMissing } from './HealthMissing'

type GovernanceView = 'bodies' | 'offices' | 'records' | 'reports'

const VIEWS = [
  { key: 'bodies', id: 'segGovernanceBodies', label: 'Councils And Commissions' },
  { key: 'offices', id: 'segGovernanceOffices', label: 'Diocesan Offices' },
  { key: 'records', id: 'segGovernanceRecords', label: 'Records And Approvals' },
  { key: 'reports', id: 'segGovernanceReports', label: 'Reports And Exports' },
] as const

const PAGE_SIZE = 6

export interface GovernanceTabProps {
  period: HealthPeriod
  pageTitle: string
}

/**
 * Governance & Reports: the councils and commissions (the Finance, Presbyteral and Pastoral councils are ministry records of the council kind, so each diocese configures its own), the diocesan offices,
 * the records that have no source yet (policies, decrees, annual reports, document expiry, approvals, audit log) and the reports the role may export as Excel or PDF. The server checks the right on the
 * data of every export again.
 */
export function GovernanceTab({ period, pageTitle }: GovernanceTabProps) {
  //#region States
  const [view, setView] = useState<GovernanceView>('bodies')
  const [busy, setBusy] = useState<string>()
  //#endregion

  //#region Hooks
  const result = useHealthGovernance(period, true)
  const exporter = useExportHealthReport()
  //#endregion

  //#region Handlers
  const runExport = async (report: string, format: ExportFormat) => {
    setBusy(`${report}-${format}`)
    try {
      notify.result(pageTitle, await exporter.mutateAsync({ report, format, period }))
    } catch (error) {
      notify.failure(pageTitle, error)
    } finally {
      setBusy(undefined)
    }
  }
  //#endregion

  //#region Columns
  const bodyColumns = useMemo<ColumnDef<GovernanceBody>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'kind', header: 'Kind', accessorKey: 'kind' },
    { id: 'members', header: 'Members', accessorKey: 'members' },
    { id: 'lastMeeting', header: 'Last Meeting', accessorFn: (row) => (row.lastMeeting ? formatDate(row.lastMeeting) : 'None Recorded') },
    { id: 'status', header: 'Status', cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
  ], [])
  const officeColumns = useMemo<ColumnDef<GovernanceOffice>[]>(() => [
    { id: 'name', header: 'Office', accessorKey: 'name' },
    { id: 'holders', header: 'Holders', accessorKey: 'holders' },
  ], [])
  //#endregion

  //#region Render
  const data = result.data
  return (
    <Stack gap={3}>
      <SegmentedControl id="segGovernanceView" label="Governance View" items={[...VIEWS]} value={view} onChange={setView} />
      {result.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(result.error)}</Alert> : null}
      {result.isLoading ? <PageSpinner /> : null}
      {data && view === 'bodies' ? (
        <SecondaryCard title="Councils And Commissions">
          <DataTable id="tblGovernanceBodies" level="secondary" embedded columns={bodyColumns} data={data.bodies} getRowId={(row) => String(row.id)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="No Councils Or Commissions" emptyDescription="Add them under Ministries." />
        </SecondaryCard>
      ) : null}
      {data && view === 'offices' ? (
        <SecondaryCard title="Diocesan Offices">
          <DataTable id="tblGovernanceOffices" level="secondary" embedded columns={officeColumns} data={data.offices} getRowId={(row) => row.name} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="No Offices" />
        </SecondaryCard>
      ) : null}
      {data && view === 'records' ? (
        <Grid cols={3} gap={3}>
          <SecondaryCard title="Policies, Decrees And Documents">{data.documents.available ? <Text>Documents are available.</Text> : <HealthMissing source={data.documents.missingSource} />}</SecondaryCard>
          <SecondaryCard title="Approval Records">{data.approvals.available ? <Text>Approval records are available.</Text> : <HealthMissing source={data.approvals.missingSource} />}</SecondaryCard>
          <SecondaryCard title="Audit Log">{data.auditLog.available ? <Text>The audit log is available.</Text> : <HealthMissing source={data.auditLog.missingSource} />}</SecondaryCard>
        </Grid>
      ) : null}
      {data && view === 'reports' ? (
        <SecondaryCard title="Reports And Exports">
          {data.reports.length === 0 ? <HealthMissing title="No Reports Available" source="Your role has no right on the data of any export." /> : (
            <Stack gap={2}>
              {data.reports.map((report) => (
                <Row key={report.key} gap={3} justify="between">
                  <Text weight="medium">{report.label}</Text>
                  <Row gap={2}>
                    <Button id={`btnExport${report.key}Xlsx`} variant="outline" startIcon={<Icon as={FileSpreadsheet} />} loading={busy === `${report.key}-xlsx`} onClick={() => { void runExport(report.key, 'xlsx') }}>Excel</Button>
                    <Button id={`btnExport${report.key}Pdf`} variant="outline" startIcon={<Icon as={FileText} />} loading={busy === `${report.key}-pdf`} onClick={() => { void runExport(report.key, 'pdf') }}>PDF</Button>
                  </Row>
                </Row>
              ))}
            </Stack>
          )}
        </SecondaryCard>
      ) : null}
    </Stack>
  )
  //#endregion
}
