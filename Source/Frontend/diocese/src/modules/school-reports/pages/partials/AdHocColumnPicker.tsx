import { CheckboxGroup, toDropdownOptions } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { EmptyState } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { AdHocColumnGroup } from '../../types/AdHocReport.types'
import { applyCategorySelection, selectedColumnsText } from '../../utils/adHocReportUtils'

export interface AdHocColumnPickerProps {
  /** The columns of the type by category, in the legacy order (`Diocese.getAdHocColumns`). */
  groups: AdHocColumnGroup[]
  /** The chosen database names in the order they were chosen (the order of the report's columns). */
  selected: string[]
  onChange: (selected: string[]) => void
  /** The field error of the column choice. */
  error?: string
}

/** The column picker of the ad hoc builder (legacy "Report Columns"): one checkbox group per category; a ticked column goes to the end of the report. */
export function AdHocColumnPicker({ groups, selected, onChange, error }: AdHocColumnPickerProps) {
  //#region Render
  if (groups.length === 0) return <EmptyState title="No Columns" description="The school system lists no column for this report type." />
  return (
    <Stack gap={5}>
      <Text id="txtSelectedColumns" tone="muted">{selectedColumnsText(selected.length)}</Text>
      {groups.map((group) => {
        const names = group.columns.map((column) => column.value)
        return (
          <CheckboxGroup
            key={group.category}
            name={`chkColumns${toPascalCase(group.category)}`}
            label={group.category}
            direction="horizontal"
            options={toDropdownOptions(group.columns)}
            value={selected.filter((name) => names.includes(name))}
            onValueChange={(next) => { onChange(applyCategorySelection(selected, names, next)) }}
          />
        )
      })}
      <Show when={error}>
        <Text id="txtColumnsError" tone="danger">{error}</Text>
      </Show>
    </Stack>
  )
  //#endregion
}
