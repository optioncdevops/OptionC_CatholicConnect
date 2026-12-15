import { Plus } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui/Icon'
import { IconButton } from '@app/components/ui/IconButton'

export interface QuickAddButtonProps {
  /** Stable id of the button (`ibtnAdd{Item}`). */
  id: string
  /** Accessible name and tooltip, Title Case ("Add Occupation"). */
  label: string
  onClick: () => void
  disabled?: boolean
}

/**
 * The + drawn right of a select: it opens a quick add dialog (`QuickAddModal` or a page's own dialog) for an option that is missing from the list. Pass it to the
 * `actionButton` of `FormSelect` or `FormMultiSelect`, which hide it while the form is read only; render it only for a person who may add to that list.
 */
export function QuickAddButton({ id, label, onClick, disabled }: QuickAddButtonProps) {
  return <IconButton id={id} label={label} icon={<Icon as={Plus} />} size="lg" tone="primary" onClick={onClick} disabled={disabled} />
}
