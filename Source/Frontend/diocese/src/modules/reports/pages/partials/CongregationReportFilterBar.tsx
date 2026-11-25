import type { Option } from '@app/components/formControls'
import { Select } from '@app/components/formControls'
import { FilterBar, Show } from '@app/components/layout'
import { CONGREGATION_TYPE_OPTIONS, type CongregationReportFilter } from '../../utils/congregationReportUtils'

/** One optional select of the filter row: its id, label, placeholder (the "no filter" text), options and whether it may be cleared. */
export interface CongregationReportSelect {
  id: string
  label: string
  placeholder: string
  options: Option[]
  clearable?: boolean
}

export interface CongregationReportFilterBarProps {
  /** The tab's name in the control ids (`Summary` gives `filterSummaryType`). */
  idPart: string
  filter: CongregationReportFilter
  /** Called with the new filter; the tab returns its table to the first page. */
  onChange: (filter: CongregationReportFilter) => void
  /** The Status select of the tab, if it has one. */
  status?: CongregationReportSelect
  /** The third select of the tab (Abroad, Within or Active), if it has one. */
  extra?: CongregationReportSelect
}

/**
 * The filter row of a Congregation Report tab: the Type select (Men, Women; cleared = both) and the tab's Status and third select. Every change returns the table to the first page
 * (the tab does it in `onChange`).
 */
export function CongregationReportFilterBar({ idPart, filter, onChange, status, extra }: CongregationReportFilterBarProps) {
  //#region Render
  return (
    <FilterBar>
      <Select
        id={`filter${idPart}Type`}
        label="Type"
        placeholder="All Types"
        clearable
        searchable={false}
        options={CONGREGATION_TYPE_OPTIONS}
        value={filter.type}
        onChange={(value) => { onChange({ ...filter, type: value ?? '' }) }}
      />
      <Show when={status !== undefined}>
        <Select
          id={status?.id}
          label={status?.label ?? ''}
          placeholder={status?.placeholder}
          clearable={status?.clearable ?? true}
          searchable={false}
          options={status?.options ?? []}
          value={filter.status}
          onChange={(value) => { onChange({ ...filter, status: value ?? '' }) }}
        />
      </Show>
      <Show when={extra !== undefined}>
        <Select
          id={extra?.id}
          label={extra?.label ?? ''}
          placeholder={extra?.placeholder}
          clearable={extra?.clearable ?? true}
          searchable={false}
          options={extra?.options ?? []}
          value={filter.extra}
          onChange={(value) => { onChange({ ...filter, extra: value ?? '' }) }}
        />
      </Show>
    </FilterBar>
  )
  //#endregion
}
