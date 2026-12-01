import { Select } from '@app/components/formControls'
import { Row, Show } from '@app/components/layout'
import { PrimaryCard } from '@app/components/ui'
import type { ReportFilters, ReportLookups } from '../../types/Reports.types'

export interface ReportFilterBarProps {
  lookups: ReportLookups | undefined
  value: ReportFilters
  onChange: (value: ReportFilters) => void
}

/** The filters of a table report: academic year, stage, year level, sponsor and (for an Admin) Formator. */
export function ReportFilterBar({ lookups, value, onChange }: ReportFilterBarProps) {
  //#region Handlers
  const set = (key: keyof ReportFilters) => (next: string | null) => { onChange({ ...value, [key]: next }) }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardReportFilters">
      <Row gap={3} wrap align="end">
        <Select id="filterReportYear" label="Academic Year" placeholder="All years" options={lookups?.years ?? []} value={value.year} onChange={set('year')} searchable={false} />
        <Select id="filterReportStage" label="Stage" placeholder="All stages" options={lookups?.stages ?? []} value={value.stage} onChange={set('stage')} searchable={false} />
        <Select id="filterReportYearLevel" label="Year Level" placeholder="All year levels" options={lookups?.yearLevels ?? []} value={value.yearLevel} onChange={set('yearLevel')} />
        <Select id="filterReportSponsor" label="Sponsor" placeholder="All sponsors" options={lookups?.sponsors ?? []} value={value.sponsorId} onChange={set('sponsorId')} />
        <Show when={lookups?.showFormatorFilter}>
          <Select id="filterReportFormator" label="Formator" placeholder="All formators" options={lookups?.formators ?? []} value={value.formatorId} onChange={set('formatorId')} />
        </Show>
      </Row>
    </PrimaryCard>
  )
  //#endregion
}
