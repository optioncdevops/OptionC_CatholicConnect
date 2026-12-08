import { useState } from 'react'
import { ArrowLeft, Pencil, Printer } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Fact, Grid, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { CustomReportResultTable } from '../components/CustomReportResultTable'
import { useCustomReport, useCustomReportRun } from '../hooks/useCustomReports'
import type { ReportPrinter } from '../hooks/usePrintRows'
import { CUSTOM_REPORT_PATHS, CUSTOM_REPORT_TITLE, customReportFileName, customReportPrintLines, customReportTargetFromState, customReportTypeName, toSavedRunQuery } from '../utils/customReportUtils'

/**
 * The viewer of one saved custom report (legacy view of a custom report): the report's facts and its result, paged, searched and exported on the server (Export CSV writes the whole
 * report). The id and the type come in `location.state`; without an id the screen returns to the list. Print reads every row of the report (with the search) and prints them as a report sheet.
 */
function CustomReportView({ id, typeId }: { id: number; typeId: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(CUSTOM_REPORT_PATHS.list)
  const report = useCustomReport(id)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [printer, setPrinter] = useState<ReportPrinter | undefined>(undefined)
  //#endregion

  //#region Functions
  const { run, loadAll } = useCustomReportRun(toSavedRunQuery(id, state))
  //#endregion

  //#region Render
  const data = report.data
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={CUSTOM_REPORT_TITLE}
        actions={(
          <>
            <Button id="btnBackCustomReport" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(CUSTOM_REPORT_PATHS.list) }}>Back</Button>
            <Show when={access.canWrite}>
              <Button id="btnEditCustomReport" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(CUSTOM_REPORT_PATHS.edit, { state: { id, typeId } }) }}>Edit</Button>
            </Show>
            <Button id="btnPrintCustomReport" variant="primary" startIcon={<Icon as={Printer} />} loading={printer?.printing} disabled={printer === undefined} onClick={() => { void printer?.print() }}>Print</Button>
          </>
        )}
      />
      <PagePanel>
        <Show when={report.error}>
          <Alert tone="danger" title={CUSTOM_REPORT_TITLE}>{errorMessage(report.error)}</Alert>
        </Show>
        <SecondaryCard title={data?.name ?? CUSTOM_REPORT_TITLE}>
          <Grid cols={2}>
            <Fact id="txtViewCustomReportCode" label="Code" value={data?.code} />
            <Fact id="txtViewCustomReportType" label="Report Type" value={data?.typeName ?? customReportTypeName(typeId)} />
            <Fact id="txtViewCustomReportName" label="Report Name" value={data?.name} />
            <Fact id="txtViewCustomReportDescription" label="Report Description" value={data?.description} multiline />
          </Grid>
        </SecondaryCard>
        <CustomReportResultTable
          id="tblCustomReportResult"
          result={run.data}
          loading={run.isLoading || run.isFetching}
          error={run.error}
          state={state}
          onStateChange={setState}
          loadAll={loadAll}
          exportFileName={customReportFileName(data?.code)}
          printTitle={data?.name}
          printSubtitle={customReportPrintLines(data?.code, data?.typeName ?? customReportTypeName(typeId))}
          onPrintChange={setPrinter}
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}

/** The viewer screen of a custom report (`/view-custom-report`): the id and the type come in `location.state`; without an id the screen returns to the list. */
export default function CustomReportViewPage() {
  const target = customReportTargetFromState(useLocation().state)
  if (target?.id === undefined) return <Navigate to={CUSTOM_REPORT_PATHS.list} replace />
  return <CustomReportView key={target.id} id={target.id} typeId={target.typeId} />
}
