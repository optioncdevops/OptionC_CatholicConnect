import { useState, type ReactNode } from 'react'
import { SlidersHorizontal } from '@app/components/icons/fontAwesome'
import { Button } from '../ui/Button'
import { Modal } from '../ui/Modal'
import { FilterAction, Stack } from './primitives'

export interface MoreFiltersProps {
  /** Id of the button (`btnMoreNewsFilters`); the drawer gets `dlg` and the purpose (`dlgMoreNewsFilters`), its buttons `btnClear...` and `btnClose...`. */
  id: string
  /** How many of the filters in the drawer differ from their defaults; shown on the button ("More Filters (2)"). */
  activeCount: number
  /** Puts the filters of the drawer back to their defaults (the filters at the top of the list are left as they are). */
  onClear: () => void
  /** The filter controls of the drawer, one under the other; each applies as soon as it changes. */
  children?: ReactNode
}

/**
 * The secondary filters of a list: a "More Filters" button in a `FilterBar` cell that opens a drawer on the right holding the filters people use less often, so the
 * top of the list keeps only its few main filters. The button shows how many drawer filters are set; the drawer has Clear Filters and Close, and no Apply button
 * (a change filters the list at once, like the filters at the top).
 */
export function MoreFilters({ id, activeCount, onClear, children }: MoreFiltersProps) {
  const [open, setOpen] = useState(false)
  const purpose = id.replace(/^btn/, '')

  return (
    <FilterAction>
      <Button id={id} variant="outline" startIcon={<SlidersHorizontal className="size-4" />} aria-expanded={open} aria-haspopup="dialog" onClick={() => { setOpen(true) }}>
        {activeCount > 0 ? `More Filters (${String(activeCount)})` : 'More Filters'}
      </Button>
      <Modal
        id={`dlg${purpose}`}
        open={open}
        onClose={() => { setOpen(false) }}
        title="More Filters"
        size="sm"
        placement="right"
        footer={
          <>
            <Button id={`btnClose${purpose}`} onClick={() => { setOpen(false) }}>Close</Button>
            <Button id={`btnClear${purpose}`} variant="outline" disabled={activeCount === 0} onClick={onClear}>Clear Filters</Button>
          </>
        }
      >
        <Stack gap={1}>{children}</Stack>
      </Modal>
    </FilterAction>
  )
}
