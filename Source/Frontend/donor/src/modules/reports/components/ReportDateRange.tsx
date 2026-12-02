import { DatePicker } from '@app/components/formControls'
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
      <DatePicker
        name="dtpStartDate"
        label="Start Date"
        placeholder="Select start date"
        format="MM/dd/yyyy"
        outputFormat="yyyy-MM-dd"
        maxDate={dateTo || undefined}
        value={dateFrom}
        onChange={(value) => { onChange({ dateFrom: value ?? '' }) }}
      />
      <DatePicker
        name="dtpEndDate"
        label="End Date"
        placeholder="Select end date"
        format="MM/dd/yyyy"
        outputFormat="yyyy-MM-dd"
        minDate={dateFrom || undefined}
        value={dateTo}
        error={isValidDateRange(dateFrom, dateTo) ? undefined : REPORT_MESSAGES.endDateBeforeStart}
        onChange={(value) => { onChange({ dateTo: value ?? '' }) }}
      />
    </>
  )
  //#endregion
}
