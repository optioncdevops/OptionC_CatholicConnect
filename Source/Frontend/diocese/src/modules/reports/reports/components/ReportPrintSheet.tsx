import type { ColumnDef } from '@tanstack/react-table'
import { PrintableTable } from '@app/components/ui'
import { useBrandingLogo } from '@app/hooks/useBranding'
import { useSession } from '@app/stores/sessionStore'
import { formatNowDateTime } from '@app/utilities/dateFormat'
import { toPrintColumns } from '../utils/reportUtils'

export interface ReportPrintSheetProps<T> {
  /** Id of the sheet (`docTblDirectoryParishes`). */
  id: string
  /** The report title printed at the top. */
  title: string
  /** The filter lines under the title (`Parish: X`, `Search: Y`); empty lines are skipped. */
  subtitle: readonly (string | undefined)[]
  /** The columns of the on-screen table, printed as they are (header and cell text). */
  columns: ColumnDef<T>[]
  /** Every row of the report; nothing is drawn until the rows are read. */
  rows: readonly T[] | undefined
  getRowKey: (row: T, index: number) => string
}

/**
 * The print-only sheet of a report: the letterhead (the diocese logo from General Settings when there is one, then the signed-in diocese or parish name), the title, the
 * filter lines, ALL the rows with the header row repeated on every printed page, and the print date and user. It is hidden on screen and is the only thing the browser prints.
 */
export function ReportPrintSheet<T>({ id, title, subtitle, columns, rows, getRowKey }: ReportPrintSheetProps<T>) {
  //#region Hooks
  const user = useSession((state) => state.user)
  const logo = useBrandingLogo()
  //#endregion

  //#region Render
  if (rows === undefined) return null
  return (
    <PrintableTable
      id={id}
      printOnly
      title={title}
      letterhead={[user?.parishName ?? user?.dioceseName]}
      logoSrc={logo}
      logoAlt={user?.dioceseName}
      subtitle={subtitle}
      columns={toPrintColumns(columns)}
      rows={rows}
      getRowKey={getRowKey}
      footer={`Printed On ${formatNowDateTime()}${user?.name ? ` By ${user.name}` : ''}`}
    />
  )
  //#endregion
}
