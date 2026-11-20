import type { ReactNode } from 'react'
import { PrintableTable } from '@app/components/ui'
import { toImageDataUrl } from '@app/utilities/imageData'
import type { ReportPrintData } from '../../types/Report.types'
import {
  BAPTISM_PRINT_COLUMNS,
  BIRTHDAY_PRINT_COLUMNS,
  CONFIRMATION_PRINT_COLUMNS,
  EUCHARIST_PRINT_COLUMNS,
  FAMILY_STATISTICS_PRINT_COLUMNS,
  FUNERAL_PRINT_COLUMNS,
  MASS_REQUEST_PRINT_COLUMNS,
  MATRIMONY_PRINT_COLUMNS,
  MEMBER_NOTE_PRINT_COLUMNS,
  MINISTRY_MEMBER_PRINT_COLUMNS,
  MINISTRY_PRINT_COLUMNS,
  directoryPrintColumns,
  memberListPrintColumns,
  printedLine,
  reportLetterhead,
} from '../../utils/reportUtils'

export interface ReportPrintSheetProps {
  /** The print of the report, tagged with its report. */
  data: ReportPrintData
  /** The Back button of the toolbar. */
  actions: ReactNode
}

/** The printable sheet of a report: the parish letterhead with its logo, the title and the filter lines the API wrote, the columns of the report, the footer. */
export function ReportPrintSheet({ data, actions }: ReportPrintSheetProps) {
  //#region Render
  const { header, title, filterLines } = data.print
  const common = {
    id: 'docReport',
    printButtonId: 'btnPrintReport',
    actions,
    title,
    letterhead: reportLetterhead(header),
    logoSrc: toImageDataUrl(header.logo, header.logoContentType),
    logoAlt: header.parishName,
    subtitle: filterLines,
    footer: printedLine(data.print),
  }
  switch (data.kind) {
    case 'birthdays':
      return <PrintableTable {...common} columns={BIRTHDAY_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'registeredMembers':
    case 'parishMembers':
      return <PrintableTable {...common} columns={memberListPrintColumns(data.kind === 'parishMembers')} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'memberNotes':
      return <PrintableTable {...common} columns={MEMBER_NOTE_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.noteId)} />
    case 'directory':
      return <PrintableTable {...common} columns={directoryPrintColumns(data.type)} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'familyStatistics':
      return <PrintableTable {...common} columns={FAMILY_STATISTICS_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.monthNumber)} />
    case 'ministryMembers':
      return <PrintableTable {...common} columns={MINISTRY_MEMBER_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'ministries':
      return <PrintableTable {...common} columns={MINISTRY_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'baptisms':
      return <PrintableTable {...common} columns={BAPTISM_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'eucharists':
      return <PrintableTable {...common} columns={EUCHARIST_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'confirmations':
      return <PrintableTable {...common} columns={CONFIRMATION_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'matrimonies':
      return <PrintableTable {...common} columns={MATRIMONY_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'funerals':
      return <PrintableTable {...common} columns={FUNERAL_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
    case 'massRequests':
      return <PrintableTable {...common} columns={MASS_REQUEST_PRINT_COLUMNS} rows={data.print.rows} getRowKey={(row) => String(row.id)} />
  }
  //#endregion
}
