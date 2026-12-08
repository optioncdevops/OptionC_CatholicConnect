import { Filter, RotateCcw } from '@app/components/icons/fontAwesome'
import { Button, Icon } from '../ui'
import { FilterAction } from './primitives'

export interface FilterButtonsProps {
  /** Applies the choices of the filter controls. */
  onFilter: () => void
  /** Resets the filter controls to their starting choices and applies them. */
  onClear: () => void
  /** Prefix of the button ids (`btnFilter`, `btnClearFilter`); give one when a page has two filter rows. */
  idPrefix?: string
}

/** The Filter and Clear buttons of a filter row, as high as the fields beside them. Put them after the filter controls (a `FilterBar` or the `filters` of a `DataTable`). */
export function FilterButtons({ onFilter, onClear, idPrefix = '' }: FilterButtonsProps) {
  return (
    <FilterAction flush>
      <Button id={`${idPrefix}btnFilter`} size="md" startIcon={<Icon as={Filter} />} onClick={onFilter}>Filter</Button>
      <Button id={`${idPrefix}btnClearFilter`} size="md" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={onClear}>Clear</Button>
    </FilterAction>
  )
}