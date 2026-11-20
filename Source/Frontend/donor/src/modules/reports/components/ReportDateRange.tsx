import { TextField } from '@app/components/form'
import { REPORT_MESSAGES, isValidDateRange } from '../validators/Report.validator'

interface ReportDateRangeProps {
  dateFrom: string
  dateTo: string
  onChange: (patch: { dateFrom?: string; dateTo?: string }) => void
}

/** Start Date and End Date of a report (inclusive days; an empty date is no bound), two cells of the filter bar. */
export function ReportDateRange({ dateFrom, dateTo, onChange }: ReportDateRangeProps) {
  //#region Render
  return (
    <>
      <TextField
        id="dtpStartDate"
        label="Start Date"
        type="date"
        placeholder="Select start date"
        max={dateTo || undefined}
        value={dateFrom}
        onChange={(e) => { onChange({ dateFrom: e.target.value }) }}
      />
      <TextField
        id="dtpEndDate"
        label="End Date"
        type="date"
        placeholder="Select end date"
        min={dateFrom || undefined}
        value={dateTo}
        error={isValidDateRange(dateFrom, dateTo) ? undefined : REPORT_MESSAGES.endDateBeforeStart}
        onChange={(e) => { onChange({ dateTo: e.target.value }) }}
      />
    </>
  )
  //#endregion
}
