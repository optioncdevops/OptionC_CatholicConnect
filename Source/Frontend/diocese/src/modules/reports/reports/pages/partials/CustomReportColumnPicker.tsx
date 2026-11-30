import { CheckboxGroup, toDropdownOptions } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { EmptyState, Skeleton } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { CustomReportColumnGroup } from '../../types/CustomReport.types'
import { applyCategorySelection, selectedColumnsText, toColumnOptions } from '../../utils/customReportUtils'

export interface CustomReportColumnPickerProps {
  /** The active columns of the chosen type, grouped by category in catalogue order; `undefined` until they are loaded. */
  groups: CustomReportColumnGroup[] | undefined
  loading: boolean
  /** A report type is chosen (the catalogue is that of the type). */
  hasType: boolean
  /** The selected column ids as text, in the order they were chosen (the order of the report's columns). */
  selected: string[]
  onChange: (selected: string[]) => void
  /** The field error of the column selection, shown under the picker. */
  error?: string
}

/**
 * The grouped column picker of the custom report builder: one checkbox group per category of the type's catalogue. A ticked column is added at the end of the selection, so the
 * report shows its columns in the order they were chosen. The server decides which columns are valid for the type.
 */
export function CustomReportColumnPicker({ groups, loading, hasType, selected, onChange, error }: CustomReportColumnPickerProps) {
  //#region Render
  if (!hasType) return <EmptyState title="Choose A Report Type" description="The columns you can show depend on the report type." />
  if (loading) return <Skeleton height="lg" />

  return (
    <Stack gap={5}>
      <Text id="txtSelectedColumns" tone="muted">{selectedColumnsText(selected.length)}</Text>
      {(groups ?? []).map((group) => {
        const categoryIds = group.columns.map((column) => String(column.id))
        return (
          <CheckboxGroup
            key={group.category}
            name={`chkColumns${toPascalCase(group.category)}`}
            label={group.category}
            direction="horizontal"
            options={toDropdownOptions(toColumnOptions(group.columns))}
            value={selected.filter((id) => categoryIds.includes(id))}
            onValueChange={(next) => { onChange(applyCategorySelection(selected, categoryIds, next)) }}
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
