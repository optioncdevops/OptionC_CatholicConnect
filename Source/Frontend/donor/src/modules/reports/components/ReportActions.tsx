import { FileSpreadsheet, Play, Printer } from 'lucide-react'
import { Row, Show } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'

interface ReportActionsProps {
  /** Applies the filters; omitted on a report that applies them on change. */
  onRun?: () => void
  /** Downloads the whole filtered report built by the server. */
  onExport: () => void
  /** True while the export runs (the button shows the shared loader). */
  exporting: boolean
}

/** The toolbar of a report: Run Report, Export To Excel (server XLSX) and Print (the browser prints the report as shown). */
export function ReportActions({ onRun, onExport, exporting }: ReportActionsProps) {
  //#region Handlers
  const handlePrint = () => { window.print() }
  //#endregion

  //#region Render
  return (
    <Row gap={2} justify="end" wrap>
      <Show when={onRun}>
        <Button id="btnRunReport" startIcon={<Icon as={Play} />} onClick={onRun}>Run Report</Button>
      </Show>
      <Button id="btnExportReport" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} loading={exporting} onClick={onExport}>Export To Excel</Button>
      <Button id="btnPrintReport" variant="outline" startIcon={<Icon as={Printer} />} onClick={handlePrint}>Print</Button>
    </Row>
  )
  //#endregion
}
