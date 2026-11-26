import { FileSpreadsheet, Play, Printer } from '@app/components/icons/fontAwesome'
import { Row, Show } from '@app/components/layout'
import { Button, Icon, Tooltip } from '@app/components/ui'

interface ReportActionsProps {
  /** Applies the filters; omitted on a report that applies them on change. */
  onRun?: () => void
  /** Downloads the whole filtered report built by the server. */
  onExport: () => void
  /** True while the export runs (the button shows the shared loader). */
  exporting: boolean
  /** Export To Excel and Print as icon buttons (their names in a tooltip and the accessible name), so the toolbar fits one filter cell (`FilterBar` `actions`). */
  compact?: boolean
}

/** The toolbar of a report: Run Report, Export To Excel (server XLSX) and Print (the browser prints the report as shown). */
export function ReportActions({ onRun, onExport, exporting, compact }: ReportActionsProps) {
  //#region Handlers
  const handlePrint = () => { window.print() }
  //#endregion

  //#region Render
  return (
    <Row gap={2} justify={compact ? undefined : 'end'} wrap>
      <Show when={onRun}>
        <Button id="btnRunReport" startIcon={<Icon as={Play} />} onClick={onRun}>Run Report</Button>
      </Show>
      <Show
        when={compact}
        fallback={(
          <>
            <Button id="btnExportReport" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} loading={exporting} onClick={onExport}>Export To Excel</Button>
            <Button id="btnPrintReport" variant="outline" startIcon={<Icon as={Printer} />} onClick={handlePrint}>Print</Button>
          </>
        )}
      >
        <Tooltip text="Export To Excel">
          <Button id="btnExportReport" variant="outline" aria-label="Export To Excel" startIcon={<Icon as={FileSpreadsheet} />} loading={exporting} onClick={onExport} />
        </Tooltip>
        <Tooltip text="Print">
          <Button id="btnPrintReport" variant="outline" aria-label="Print" startIcon={<Icon as={Printer} />} onClick={handlePrint} />
        </Tooltip>
      </Show>
    </Row>
  )
  //#endregion
}
