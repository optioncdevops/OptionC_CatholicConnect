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
 * The + joined to the right edge of a select: it opens a quick add dialog (`QuickAddModal` or a page's own dialog) for an option that is missing from the list. The select squares off its right corners and this button squares off its left
 * ones, so the two read as one control (an input group): the same height as the field (it stretches with a multi-select), the field's own border (the shared edge is drawn once), a subtle theme-tinted fill, a deeper tint on hover and the focus
 * ring on top. Pass it to the `actionButton` of `FormSelect` or `FormMultiSelect`, which hide it while the form is read only; render it only for a person who may add to that list.
 */
export function QuickAddButton({ id, label, onClick, disabled }: QuickAddButtonProps) {
  return (
    <IconButton
      id={id}
      label={label}
      icon={<Icon as={Plus} />}
      size="lg"
      tone="primary"
      className="-ml-px h-auto! min-h-10 self-stretch rounded-l-none border border-field-border bg-primary-50 hover:border-primary-300 hover:bg-primary-100 focus-visible:z-10 dark:bg-primary-500/10 dark:hover:bg-primary-500/20"
      onClick={onClick}
      disabled={disabled}
    />
  )
}
