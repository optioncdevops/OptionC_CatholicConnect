import { DatePicker, Select } from '@app/components/formControls'
import { FilterBar } from '@app/components/layout'
import type { HealthPeriod } from '../../types/HealthDashboard.types'
import { COMPARE_OPTIONS, toCompareMode } from '../../utils/healthDashboardUtils'
import { periodError } from '../../validators/HealthDashboard.validator'

export interface HealthPeriodFilterProps {
  period: HealthPeriod
  onChange: (period: HealthPeriod) => void
}

/**
 * The global historical date filter of the dashboard: start date, end date and the comparison (none, previous period, year over year). Every tab reads with this period, so a change refetches whatever tab is open.
 * An end before the start is shown on the field and is not applied.
 */
export function HealthPeriodFilter({ period, onChange }: HealthPeriodFilterProps) {
  //#region Functions
  const error = periodError(period)
  const change = (patch: Partial<HealthPeriod>) => { onChange({ ...period, ...patch }) }
  //#endregion

  //#region Render
  return (
    <FilterBar tight even>
      <DatePicker name="dtpHealthFromDate" label="Start Date" placeholder="Select start date" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" clearable={false} value={period.fromDate} onChange={(value) => { change({ fromDate: value }) }} />
      <DatePicker name="dtpHealthToDate" label="End Date" placeholder="Select end date" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" clearable={false} value={period.toDate} onChange={(value) => { change({ toDate: value }) }} error={error} />
      <Select id="ddlHealthCompare" label="Compare With" placeholder="Select comparison" clearable={false} searchable={false} options={[...COMPARE_OPTIONS]} value={String(period.compareMode)} onChange={(value) => { change({ compareMode: toCompareMode(value) }) }} />
    </FilterBar>
  )
  //#endregion
}
